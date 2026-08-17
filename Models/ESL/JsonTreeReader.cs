using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace ExlStoryLineEditor.ESL
{
    /// <summary>
    /// JSON文件读取工具类，负责从指定路径加载剧情树数据
    /// </summary>
    public static class JsonTreeReader
    {
        /// <summary>
        /// 默认反序列化设置：camelCase 属性名解析，与 StoryTreeWriter 的写出设置对称
        /// </summary>
        private static readonly JsonSerializerSettings _settings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            NullValueHandling = NullValueHandling.Include
        };

        /// <summary>
        /// 从指定文件路径读取JSON并反序列化为指定类型
        /// </summary>
        /// <typeparam name="T">目标类型</typeparam>
        /// <param name="filePath">JSON文件绝对路径</param>
        /// <returns>反序列化后的对象</returns>
        /// <exception cref="ArgumentNullException">文件路径为空</exception>
        /// <exception cref="FileNotFoundException">文件不存在</exception>
        public static T ReadJsonFile<T>(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
            {
                throw new ArgumentNullException(nameof(filePath));
            }

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("JSON file not found", filePath);
            }

            string jsonContent = File.ReadAllText(filePath);
            var result = JsonConvert.DeserializeObject<T>(jsonContent, _settings);
            NormalizeStoryMetadata(result as StoryTreeRoot);
            return result;
        }

        /// <summary>
        /// 从JSON字符串反序列化为指定类型
        /// </summary>
        /// <typeparam name="T">目标类型</typeparam>
        /// <param name="json">JSON字符串</param>
        /// <returns>反序列化后的对象</returns>
        public static T ReadJsonString<T>(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                throw new ArgumentNullException(nameof(json));
            }
            var result = JsonConvert.DeserializeObject<T>(json, _settings);
            NormalizeStoryMetadata(result as StoryTreeRoot);
            return result;
        }

        /// <summary>
        /// 反序列化后规范化 StoryMetadata：
        /// 1. 保证 Variables 非 null（为 ObservableCollection）
        /// 2. 将 Variables 中 JToken 类型的 Default 值还原为原生 .NET 类型（int/float/bool/string）
        /// 3. 若 Variables 是 List，则转换为 ObservableCollection（保持编辑器绑定兼容）
        /// </summary>
        private static void NormalizeStoryMetadata(StoryTreeRoot? root)
        {
            if (root?.Metadata == null) return;

            var meta = root.Metadata;
            var sourceList = meta.Variables;

            // 若集合为 null 或不是 ObservableCollection，重建为 ObservableCollection
            bool needRebuild = sourceList == null || !(sourceList is ObservableCollection<StoryVariable>);

            var normalized = needRebuild
                ? new ObservableCollection<StoryVariable>()
                : (ObservableCollection<StoryVariable>)sourceList!;

            if (sourceList != null)
            {
                foreach (var v in sourceList)
                {
                    if (v == null) continue;
                    // 修复：当 JSON 中的 default 值由反序列化包装为 JValue 时，转为原生类型
                    if (v.Default is JToken jt)
                    {
                        switch (jt.Type)
                        {
                            case JTokenType.Integer:
                                long lv = jt.ToObject<long>();
                                if (lv >= int.MinValue && lv <= int.MaxValue)
                                    v.Default = (int)lv;
                                else
                                    v.Default = lv;
                                break;
                            case JTokenType.Float:
                                v.Default = jt.ToObject<float>();
                                break;
                            case JTokenType.Boolean:
                                v.Default = jt.ToObject<bool>();
                                break;
                            case JTokenType.Null:
                            case JTokenType.Undefined:
                                v.Default = "";
                                break;
                            default:
                                v.Default = jt.ToString();
                                break;
                        }
                    }
                    if (needRebuild) normalized.Add(v);
                }
            }

            meta.Variables = normalized;
        }

        /// <summary>
        /// 将剧情树节点转换为可读的字符串表示形式
        /// </summary>
        /// <param name="node">要转换的节点</param>
        /// <returns>节点的字符串表示</returns>
        public static string TreeNodeToString(TreeNode node)
        {
            if (node == null)
            {
                return "null";
            }

            StringBuilder sb = new StringBuilder();
            TreeNodeToStringRecursive(node, sb, 0, new HashSet<string>());
            return sb.ToString();
        }

        /// <summary>
        /// 递归将剧情树节点转换为字符串，支持循环检测
        /// </summary>
        /// <param name="node">当前节点</param>
        /// <param name="sb">字符串构建器</param>
        /// <param name="depth">当前递归深度</param>
        /// <param name="visited">已访问节点ID集合（用于循环检测）</param>
        private static void TreeNodeToStringRecursive(TreeNode node, StringBuilder sb, int depth, HashSet<string> visited)
        {
            if (node == null)
            {
                return;
            }

            string indent = new string(' ', depth * 2);

            if (visited.Contains(node.Id))
            {
                sb.AppendLine($"{indent}[{node.Id}] {node.Type} (already visited, cycle detected)");
                return;
            }

            visited.Add(node.Id);

            sb.AppendLine($"{indent}[{node.Id}] {node.Type}");

            if (node.Data != null)
            {
                sb.AppendLine($"{indent}  Data: {DataToString(node.Data)}");
            }

            if (node.Children != null && node.Children.Count > 0)
            {
                sb.AppendLine($"{indent}  Children ({node.Children.Count}):");
                foreach (var child in node.Children)
                {
                    TreeNodeToStringRecursive(child, sb, depth + 1, visited);
                }
            }
        }

        /// <summary>
        /// 将节点数据对象转换为可读字符串
        /// </summary>
        /// <param name="data">数据对象</param>
        /// <returns>数据的字符串表示</returns>
        private static string DataToString(object data)
        {
            if (data == null)
            {
                return "null";
            }

            switch (data)
            {
                case PlayerChoiceData pc:
                    return $"ChoiceText=[{string.Join(", ", pc.ChoiceText)}], Conditions=[{string.Join(", ", pc.ChoiceCondition)}], Targets=[{string.Join(", ", pc.ChoiceTarget)}], TimeoutTime={pc.TimeoutTime}, TimeoutTarget=\"{pc.TimeoutTarget}\"";

                case AliyaMessageData am:
                    return $"Text=\"{am.Text?.Replace("\n", "\\n")}\"";

                case WriteVariableData wv:
                    string ops = wv.Operations != null
                        ? string.Join("; ", wv.Operations.Select(op => $"{op.VariableName} = {op.OperationExpression}"))
                        : "";
                    return $"Operations=[{ops}]";

                case IfData ifd:
                    return $"Conditions=[{string.Join(", ", ifd.Conditions)}], Targets=[{string.Join(", ", ifd.Targets)}]";

                case SetHeartRateData shr:
                    return $"BaseHeartRate={shr.BaseHeartRate}";

                case ChangeBGMData bgm:
                    return $"BgmName=\"{bgm.BgmName}\"";

                case WaitTimeData wt:
                    return $"Time={wt.Time}";

                default:
                    return data.ToString();
            }
        }
    }
}
