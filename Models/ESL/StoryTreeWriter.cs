using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace ExlStoryLineEditor.ESL
{
    /// <summary>
    /// 剧情树JSON写入工具类，负责将剧情树数据序列化为JSON并保存到文件
    /// 该类实现与模组读取逻辑（TreeNodeLoader）的逆过程，确保写出的JSON可被模组正确读取
    /// </summary>
    public static class StoryTreeWriter
    {
        /// <summary>
        /// 默认序列化设置：缩进格式 + camelCase 属性名，与模组示例 JSON 完全兼容
        /// </summary>
        private static readonly JsonSerializerSettings _settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Include,
            ContractResolver = new CamelCasePropertyNamesContractResolver()
        };

        /// <summary>
        /// 将StoryTreeRoot序列化为JSON字符串
        /// </summary>
        /// <param name="root">剧情树根对象</param>
        /// <returns>JSON字符串</returns>
        public static string Serialize(StoryTreeRoot root)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }
            return JsonConvert.SerializeObject(root, _settings);
        }

        /// <summary>
        /// 将TreeNode树序列化为JSON字符串（自动展平为节点+边结构）
        /// </summary>
        /// <param name="tree">剧情树根节点</param>
        /// <returns>JSON字符串</returns>
        public static string Serialize(TreeNode tree)
        {
            if (tree == null)
            {
                throw new ArgumentNullException(nameof(tree));
            }
            var root = TreeToRoot(tree);
            return Serialize(root);
        }

        /// <summary>
        /// 将StoryTreeRoot保存到JSON文件
        /// </summary>
        /// <param name="root">剧情树根对象</param>
        /// <param name="filePath">目标文件路径</param>
        public static void Save(StoryTreeRoot root, string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
            {
                throw new ArgumentNullException(nameof(filePath));
            }

            string json = Serialize(root);
            string dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            File.WriteAllText(filePath, json);
        }

        /// <summary>
        /// 将TreeNode树保存到JSON文件（自动展平为节点+边结构）
        /// </summary>
        /// <param name="tree">剧情树根节点</param>
        /// <param name="filePath">目标文件路径</param>
        public static void Save(TreeNode tree, string filePath)
        {
            if (tree == null)
            {
                throw new ArgumentNullException(nameof(tree));
            }
            var root = TreeToRoot(tree);
            Save(root, filePath);
        }

        /// <summary>
        /// 将TreeNode树展平为StoryTreeRoot（节点列表+边列表）
        /// </summary>
        /// <param name="tree">剧情树根节点</param>
        /// <returns>展平后的StoryTreeRoot</returns>
        public static StoryTreeRoot TreeToRoot(TreeNode tree)
        {
            if (tree == null)
            {
                return CreateDefault();
            }

            var nodes = new List<StoryNodeRaw>();
            var edges = new List<StoryEdge>();
            var visited = new HashSet<string>();

            FlattenRecursive(tree, null, nodes, edges, visited);

            return new StoryTreeRoot
            {
                Metadata = CreateDefaultMetadata(),
                Nodes = nodes,
                Edges = edges
            };
        }

        /// <summary>
        /// 创建默认的空剧情树结构
        /// </summary>
        /// <returns>包含空节点和边列表的StoryTreeRoot</returns>
        public static StoryTreeRoot CreateDefault()
        {
            return new StoryTreeRoot
            {
                Metadata = CreateDefaultMetadata(),
                Nodes = new List<StoryNodeRaw>(),
                Edges = new List<StoryEdge>()
            };
        }

        /// <summary>
        /// 创建默认的剧情元数据
        /// </summary>
        /// <returns>默认元数据</returns>
        public static StoryMetadata CreateDefaultMetadata()
        {
            return new StoryMetadata
            {
                Name = "",
                Author = new AuthorInfo
                {
                    Name = "",
                    Contact = ""
                },
                InsertInfo = new InsertInfo
                {
                    FlowchartName = "",
                    FlowchartNodeId = "",
                    StoryStartNodeId = "1"
                },
                Variables = new ObservableCollection<StoryVariable>()
            };
        }

        /// <summary>
        /// 创建指定类型和ID的空剧情节点（带默认数据对象）
        /// </summary>
        /// <param name="id">节点ID</param>
        /// <param name="type">节点类型</param>
        /// <returns>创建的StoryNodeRaw</returns>
        public static StoryNodeRaw CreateDefaultNode(string id, NodeType type)
        {
            return new StoryNodeRaw
            {
                Id = id,
                Type = type.ToString(),
                Data = CreateDefaultData(type)
            };
        }

        /// <summary>
        /// 根据节点类型创建默认的数据JObject
        /// </summary>
        /// <param name="type">节点类型</param>
        /// <returns>包含默认字段的JObject</returns>
        public static JObject CreateDefaultData(NodeType type)
        {
            switch (type)
            {
                case NodeType.PlayerChoice:
                    return new JObject
                    {
                        ["choiceText"] = new JArray(),
                        ["choiceCondition"] = new JArray(),
                        ["choiceTarget"] = new JArray(),
                        ["timeoutTime"] = 0f,
                        ["timeoutTarget"] = ""
                    };

                case NodeType.AliyaMessage:
                    return new JObject
                    {
                        ["text"] = ""
                    };

                case NodeType.WriteVariable:
                    return new JObject
                    {
                        ["operations"] = new JArray()
                    };

                case NodeType.If:
                    return new JObject
                    {
                        ["conditions"] = new JArray(),
                        ["targets"] = new JArray()
                    };

                case NodeType.SetHeartRate:
                    return new JObject
                    {
                        ["baseHeartRate"] = 60
                    };

                case NodeType.ChangeBGM:
                    return new JObject
                    {
                        ["bgmName"] = ""
                    };

                case NodeType.WaitTime:
                    return new JObject
                    {
                        ["time"] = 0f
                    };

                default:
                    return new JObject();
            }
        }

        /// <summary>
        /// 递归展平树结构，收集所有节点和边
        /// 注意：边必须在 visited 检查之前添加，因为循环/交叉边的目标节点可能已被访问但边仍然需要记录
        /// </summary>
        /// <param name="node">当前节点</param>
        /// <param name="parentId">父节点ID（根节点为null）</param>
        /// <param name="nodes">节点收集列表</param>
        /// <param name="edges">边收集列表</param>
        /// <param name="visited">已访问节点ID集合（用于循环检测，防止重复添加节点和无限递归）</param>
        private static void FlattenRecursive(TreeNode node, string parentId, List<StoryNodeRaw> nodes, List<StoryEdge> edges, HashSet<string> visited)
        {
            if (node == null)
            {
                return;
            }

            bool alreadyVisited = visited.Contains(node.Id);

            // 先添加边（无论目标节点是否已被访问，循环/交叉边仍然需要存在于 edges 列表中）
            if (parentId != null)
            {
                edges.Add(new StoryEdge
                {
                    Source = parentId,
                    Target = node.Id
                });
            }

            // 已访问过的节点：不再重复添加到节点列表，也不再递归其子节点以防止无限循环
            if (alreadyVisited)
            {
                return;
            }

            visited.Add(node.Id);
            nodes.Add(NodeToRaw(node));

            if (node.Children != null)
            {
                foreach (var child in node.Children)
                {
                    FlattenRecursive(child, node.Id, nodes, edges, visited);
                }
            }
        }

        /// <summary>
        /// 将TreeNode转换为StoryNodeRaw（将类型化的Data对象转回JObject）
        /// </summary>
        /// <param name="node">剧情树节点</param>
        /// <returns>原始节点数据</returns>
        public static StoryNodeRaw NodeToRaw(TreeNode node)
        {
            if (node == null)
            {
                throw new ArgumentNullException(nameof(node));
            }

            return new StoryNodeRaw
            {
                Id = node.Id,
                Type = node.Type.ToString(),
                Data = DataToJObject(node.Data, node.Type)
            };
        }

        /// <summary>
        /// 将类型化的数据对象转换为JObject
        /// 键名与模组读取逻辑（TreeNodeLoader.CreateTreeNode）中的键名一一对应
        /// </summary>
        /// <param name="data">类型化数据对象</param>
        /// <param name="type">节点类型</param>
        /// <returns>对应的JObject</returns>
        private static JObject DataToJObject(object data, NodeType type)
        {
            if (data == null)
            {
                return CreateDefaultData(type);
            }

            switch (data)
            {
                case PlayerChoiceData pc:
                    var pcObj = new JObject
                    {
                        ["choiceText"] = ToJArray(pc.ChoiceText),
                        ["choiceCondition"] = ToJArray(pc.ChoiceCondition),
                        ["choiceTarget"] = ToJArray(pc.ChoiceTarget),
                        ["timeoutTime"] = pc.TimeoutTime,
                        ["timeoutTarget"] = pc.TimeoutTarget ?? ""
                    };
                    return pcObj;

                case AliyaMessageData am:
                    return new JObject
                    {
                        ["text"] = am.Text ?? ""
                    };

                case WriteVariableData wv:
                    var opsArray = new JArray();
                    if (wv.Operations != null)
                    {
                        foreach (var op in wv.Operations)
                        {
                            opsArray.Add(new JObject
                            {
                                ["variableName"] = op.VariableName ?? "",
                                ["operationExpression"] = op.OperationExpression ?? ""
                            });
                        }
                    }
                    return new JObject
                    {
                        ["operations"] = opsArray
                    };

                case IfData ifd:
                    return new JObject
                    {
                        ["conditions"] = ToJArray(ifd.Conditions),
                        ["targets"] = ToJArray(ifd.Targets)
                    };

                case SetHeartRateData shr:
                    return new JObject
                    {
                        ["baseHeartRate"] = shr.BaseHeartRate
                    };

                case ChangeBGMData bgm:
                    return new JObject
                    {
                        ["bgmName"] = bgm.BgmName ?? ""
                    };

                case WaitTimeData wt:
                    return new JObject
                    {
                        ["time"] = wt.Time
                    };

                default:
                    if (data is JObject jo)
                    {
                        return jo;
                    }
                    return JObject.FromObject(data);
            }
        }

        /// <summary>
        /// 将字符串列表转换为JArray
        /// </summary>
        /// <param name="list">字符串列表</param>
        /// <returns>JArray，若列表为null则返回空数组</returns>
        private static JArray ToJArray(List<string> list)
        {
            var array = new JArray();
            if (list != null)
            {
                foreach (var item in list)
                {
                    array.Add(item ?? "");
                }
            }
            return array;
        }
    }
}
