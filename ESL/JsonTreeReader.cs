using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;

namespace eXtensiveStoryLine.ESL
{
    /// <summary>
    /// JSON文件读取工具类，负责从指定路径加载剧情树数据
    /// </summary>
    public static class JsonTreeReader
    {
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
            return JsonConvert.DeserializeObject<T>(jsonContent);
        }

        /// <summary>
        /// 从游戏根目录下的TRSMod文件夹读取JSON文件
        /// 扫描所有JSON文件，跳过无法读取的文件，返回第一个可正常读取的文件内容
        /// </summary>
        /// <typeparam name="T">目标类型</typeparam>
        /// <returns>反序列化后的对象</returns>
        /// <exception cref="DirectoryNotFoundException">TRSMod目录不存在</exception>
        /// <exception cref="FileNotFoundException">TRSMod目录下没有JSON文件</exception>
        /// <exception cref="InvalidOperationException">TRSMod目录下所有JSON文件均无法读取</exception>
        public static T ReadFromTRSMod<T>()
        {
            string gameRoot = AppDomain.CurrentDomain.BaseDirectory;
            string trsModPath = Path.Combine(gameRoot, "TRSMod");

            if (!Directory.Exists(trsModPath))
            {
                throw new DirectoryNotFoundException($"TRSMod directory not found: {trsModPath}");
            }

            string[] jsonFiles = Directory.GetFiles(trsModPath, "*.json", SearchOption.TopDirectoryOnly);

            if (jsonFiles.Length == 0)
            {
                throw new FileNotFoundException("No JSON files found in TRSMod directory", trsModPath);
            }

            List<string> failedFiles = new List<string>();
            foreach (string jsonFile in jsonFiles)
            {
                try
                {
                    return ReadJsonFile<T>(jsonFile);
                }
                catch (Exception ex)
                {
                    QLog.Warning($"Failed to read JSON file '{Path.GetFileName(jsonFile)}', skipping: {ex.Message}");
                    failedFiles.Add($"{Path.GetFileName(jsonFile)}: {ex.Message}");
                }
            }

            throw new InvalidOperationException($"No readable JSON files found in TRSMod directory. Failed files: {string.Join("; ", failedFiles)}");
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
                    return $"Text=\"{am.Text.Replace("\n", "\\n")}\"";

                case WriteVariableData wv:
                    string ops = string.Join("; ", wv.Operations.Select(op => $"{op.VariableName} = {op.OperationExpression}"));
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