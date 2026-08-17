using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace eXtensiveStoryLine.ESL
{
    /// <summary>
    /// 节点类型
    /// </summary>
    public enum NodeType
    {
        PlayerChoice,
        AliyaMessage,
        WriteVariable,
        If,
        SetHeartRate,
        ChangeBGM,
        WaitTime
    }

    /// <summary>
    /// 剧情树节点，包含节点ID、类型、数据和子节点列表
    /// </summary>
    public class TreeNode
    {
        /// <summary>
        /// 节点唯一标识符
        /// </summary>
        public string Id;

        /// <summary>
        /// 节点类型
        /// </summary>
        public NodeType Type;

        /// <summary>
        /// 节点关联的数据对象，根据节点类型不同而不同
        /// </summary>
        public object Data;

        /// <summary>
        /// 子节点列表
        /// </summary>
        public List<TreeNode> Children;

        /// <summary>
        /// 初始化新的剧情树节点
        /// </summary>
        public TreeNode()
        {
            Children = new List<TreeNode>();
        }
    }

    /// <summary>
    /// 玩家选择节点数据
    /// </summary>
    public class PlayerChoiceData
    {
        public List<string> ChoiceText;
        public List<string> ChoiceCondition;
        public List<string> ChoiceTarget;
        public float TimeoutTime;
        public string TimeoutTarget;
    }

    /// <summary>
    /// Aliya消息节点数据
    /// </summary>
    public class AliyaMessageData
    {
        /// <summary>
        /// 消息文本内容
        /// </summary>
        public string Text;
    }

    /// <summary>
    /// 变量写入节点数据
    /// </summary>
    public class WriteVariableData
    {
        /// <summary>
        /// 变量操作列表
        /// </summary>
        public List<VariableOperation> Operations;
    }

    /// <summary>
    /// 变量操作定义
    /// </summary>
    public class VariableOperation
    {
        /// <summary>
        /// 变量名称
        /// </summary>
        public string VariableName;

        /// <summary>
        /// 操作表达式
        /// </summary>
        public string OperationExpression;
    }

    /// <summary>
    /// 条件判断节点数据
    /// </summary>
    public class IfData
    {
        /// <summary>
        /// 条件表达式列表
        /// </summary>
        public List<string> Conditions;

        /// <summary>
        /// 条件满足时跳转的目标节点ID列表
        /// </summary>
        public List<string> Targets;
    }

    /// <summary>
    /// 设置心率节点数据
    /// </summary>
    public class SetHeartRateData
    {
        /// <summary>
        /// 基础心率值
        /// </summary>
        public int BaseHeartRate;
    }

    /// <summary>
    /// 切换背景音乐节点数据
    /// </summary>
    public class ChangeBGMData
    {
        public string BgmName;
    }

    public class WaitTimeData
    {
        public float Time;
    }

    /// <summary>
    /// 剧情元数据
    /// </summary>
    public class StoryMetadata
    {
        public string Name;
        public AuthorInfo Author;
        public InsertInfo InsertInfo;
        public List<StoryVariable> Variables;
    }

    public class InsertInfo
    {
        public string FlowchartName;
        public string FlowchartNodeId;
        public string StoryStartNodeId;
    }

    /// <summary>
    /// 作者信息
    /// </summary>
    public class AuthorInfo
    {
        /// <summary>
        /// 作者姓名
        /// </summary>
        public string Name;

        /// <summary>
        /// 作者联系方式
        /// </summary>
        public string Contact;
    }

    /// <summary>
    /// 剧情变量定义
    /// </summary>
    public class StoryVariable
    {
        /// <summary>
        /// 变量名称
        /// </summary>
        public string Name;

        /// <summary>
        /// 变量类型
        /// </summary>
        public string Type;

        /// <summary>
        /// 变量默认值
        /// </summary>
        public object Default;
    }

    /// <summary>
    /// 剧情边定义，用于连接两个节点
    /// </summary>
    public class StoryEdge
    {
        /// <summary>
        /// 源节点ID
        /// </summary>
        public string Source;

        /// <summary>
        /// 目标节点ID
        /// </summary>
        public string Target;
    }

    /// <summary>
    /// 原始剧情节点数据（从JSON直接解析）
    /// </summary>
    public class StoryNodeRaw
    {
        /// <summary>
        /// 节点ID
        /// </summary>
        public string Id;

        /// <summary>
        /// 节点类型字符串
        /// </summary>
        public string Type;

        /// <summary>
        /// 节点原始数据（JSON对象）
        /// </summary>
        public JObject Data;
    }

    /// <summary>
    /// 剧情树根对象，包含元数据、节点列表和边列表
    /// </summary>
    public class StoryTreeRoot
    {
        /// <summary>
        /// 剧情元数据
        /// </summary>
        public StoryMetadata Metadata;

        /// <summary>
        /// 原始节点列表
        /// </summary>
        public List<StoryNodeRaw> Nodes;

        /// <summary>
        /// 边列表（节点连接关系）
        /// </summary>
        public List<StoryEdge> Edges;
    }

    /// <summary>
    /// 剧情树节点加载器，负责将JSON数据转换为树形结构
    /// </summary>
    public static class TreeNodeLoader
    {
        /// <summary>
        /// 从JSON字符串加载并构建剧情树
        /// </summary>
        /// <param name="json">JSON字符串</param>
        /// <returns>构建后的剧情树根节点</returns>
        public static TreeNode LoadFromJson(string json)
        {
            var root = JsonConvert.DeserializeObject<StoryTreeRoot>(json);
            return BuildTree(root);
        }

        /// <summary>
        /// 从文件加载JSON数据并构建剧情树
        /// </summary>
        /// <param name="filePath">JSON文件路径</param>
        /// <returns>构建后的剧情树根节点</returns>
        public static TreeNode LoadFromFile(string filePath)
        {
            var root = JsonTreeReader.ReadJsonFile<StoryTreeRoot>(filePath);
            return BuildTree(root);
        }

        /// <summary>
        /// 根据原始数据构建剧情树
        /// </summary>
        /// <param name="root">原始剧情树数据</param>
        /// <returns>构建后的剧情树根节点（默认从ID为"1"的节点开始）</returns>
        public static TreeNode BuildTree(StoryTreeRoot root)
        {
            var nodeMap = new Dictionary<string, TreeNode>();

            foreach (var rawNode in root.Nodes)
            {
                var node = CreateTreeNode(rawNode);
                nodeMap[node.Id] = node;
            }

            foreach (var edge in root.Edges)
            {
                if (nodeMap.ContainsKey(edge.Source) && nodeMap.ContainsKey(edge.Target))
                {
                    nodeMap[edge.Source].Children.Add(nodeMap[edge.Target]);
                }
            }

            var startNode = root.Nodes.FirstOrDefault(n => n.Id == "1");
            return startNode != null && nodeMap.ContainsKey(startNode.Id) ? nodeMap[startNode.Id] : null;
        }

        /// <summary>
        /// 根据原始节点数据创建剧情树节点
        /// </summary>
        /// <param name="rawNode">原始节点数据</param>
        /// <returns>创建的剧情树节点</returns>
        private static TreeNode CreateTreeNode(StoryNodeRaw rawNode)
        {
            var node = new TreeNode
            {
                Id = rawNode.Id,
                Type = ParseNodeType(rawNode.Type)
            };

            switch (node.Type)
            {
                case NodeType.PlayerChoice:
                    node.Data = new PlayerChoiceData
                    {
                        ChoiceText = GetListValue<string>(rawNode.Data, "choiceText"),
                        ChoiceCondition = GetListValue<string>(rawNode.Data, "choiceCondition"),
                        ChoiceTarget = GetListValue<string>(rawNode.Data, "choiceTarget"),
                        TimeoutTime = GetValue<float>(rawNode.Data, "timeoutTime"),
                        TimeoutTarget = GetValue<string>(rawNode.Data, "timeoutTarget")
                    };
                    break;

                case NodeType.AliyaMessage:
                    node.Data = new AliyaMessageData
                    {
                        Text = GetValue<string>(rawNode.Data, "text")
                    };
                    break;

                case NodeType.WriteVariable:
                    var operationsRaw = GetListValue<JObject>(rawNode.Data, "operations");
                    node.Data = new WriteVariableData
                    {
                        Operations = operationsRaw.Select(op => new VariableOperation
                        {
                            VariableName = GetValue<string>(op, "variableName"),
                            OperationExpression = GetValue<string>(op, "operationExpression")
                        }).ToList()
                    };
                    break;

                case NodeType.If:
                    node.Data = new IfData
                    {
                        Conditions = GetListValue<string>(rawNode.Data, "conditions"),
                        Targets = GetListValue<string>(rawNode.Data, "targets")
                    };
                    break;

                case NodeType.SetHeartRate:
                    node.Data = new SetHeartRateData
                    {
                        BaseHeartRate = GetValue<int>(rawNode.Data, "baseHeartRate")
                    };
                    break;

                case NodeType.ChangeBGM:
                    node.Data = new ChangeBGMData
                    {
                        BgmName = GetValue<string>(rawNode.Data, "bgmName")
                    };
                    break;

                case NodeType.WaitTime:
                    node.Data = new WaitTimeData
                    {
                        Time = GetValue<float>(rawNode.Data, "time")
                    };
                    break;
            }

            return node;
        }

        /// <summary>
        /// 将字符串类型名称转换为枚举类型
        /// </summary>
        /// <param name="typeName">类型名称</param>
        /// <returns>对应的枚举值</returns>
        /// <exception cref="ArgumentException">未知的节点类型</exception>
        private static NodeType ParseNodeType(string typeName)
        {
            if (Enum.TryParse<NodeType>(typeName, out var type))
            {
                return type;
            }
            throw new ArgumentException($"Unknown node type: {typeName}");
        }

        /// <summary>
        /// 从JObject中获取指定键的值
        /// </summary>
        /// <typeparam name="T">目标类型</typeparam>
        /// <param name="obj">JObject对象</param>
        /// <param name="key">键名</param>
        /// <returns>对应的值，若不存在则返回默认值</returns>
        private static T GetValue<T>(JObject obj, string key)
        {
            if (obj == null)
            {
                return default;
            }

            var token = obj[key];
            if (token == null || token.Type == JTokenType.Null)
            {
                return default;
            }

            return token.ToObject<T>();
        }

        /// <summary>
        /// 从JObject中获取指定键的列表值
        /// </summary>
        /// <typeparam name="T">列表元素类型</typeparam>
        /// <param name="obj">JObject对象</param>
        /// <param name="key">键名</param>
        /// <returns>对应的列表，若不存在则返回空列表</returns>
        private static List<T> GetListValue<T>(JObject obj, string key)
        {
            if (obj == null)
            {
                return new List<T>();
            }

            var token = obj[key];
            if (token == null || token.Type == JTokenType.Null)
            {
                return new List<T>();
            }

            var array = token as JArray;
            if (array == null)
            {
                return new List<T>();
            }

            return array.ToObject<List<T>>();
        }
    }
}