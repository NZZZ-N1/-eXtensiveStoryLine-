using System;
using System.Collections.Generic;
using System.Reflection;
using Fungus;
using CustomCommand;
using UnityEngine;

namespace eXtensiveStoryLine
{
    /// <summary>
    /// 流程图构建器，用于创建和配置Fungus流程图
    /// </summary>
    public static class FlowchartBuilder
    {
        #region 标准对象创建
        /// <summary>
        /// 创建新的 Flowchart
        /// </summary>
        /// <param name="name">流程图名称</param>
        /// <returns>创建的Flowchart实例</returns>
        public static Flowchart CreateFlowchart(string name)
        {
            GameObject flowchartObj = new GameObject(name);
            Flowchart flowchart = flowchartObj.AddComponent<Flowchart>();
            flowchart.name = name;
            return flowchart;
        }

        /// <summary>
        /// 在 Flowchart 中创建 Block
        /// </summary>
        /// <param name="flowchart">流程图实例</param>
        /// <param name="blockName">区块名称</param>
        /// <returns>创建的Block实例</returns>
        public static Block CreateBlock(Flowchart flowchart, string blockName)
        {
            Block block = flowchart.CreateBlock(Vector2.zero);
            block.BlockName = blockName;
            return block;
        }
        #endregion

        #region AliyaMessage命令
        /// <summary>
        /// 向 Block 添加 AliyaMessage 命令
        /// </summary>
        /// <param name="block">目标区块</param>
        /// <param name="message">消息内容</param>
        /// <returns>添加的AliyaMessage实例</returns>
        public static AliyaMessage AddAliyaMessage(Block block, string message)
        {
            AliyaMessage aliyaMessage = block.gameObject.AddComponent<AliyaMessage>();
            aliyaMessage.SetStandardText(message);
            SetImageId(aliyaMessage, string.Empty);
            aliyaMessage.ParentBlock = block;
            aliyaMessage.CommandIndex = block.CommandList.Count;
            block.CommandList.Add(aliyaMessage);
            return aliyaMessage;
        }
        #endregion

        #region 反射
        /// <summary>
        /// 使用反射设置对象的字段值
        /// </summary>
        /// <param name="obj">目标对象</param>
        /// <param name="fieldName">字段名</param>
        /// <param name="value">要设置的值</param>
        /// <param name="type">对象类型</param>
        private static void SetFieldValue(object obj, string fieldName, object value, Type type)
        {
            try
            {
                FieldInfo fieldInfo = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (fieldInfo != null)
                {
                    // 检查字段类型兼容性
                    if (fieldInfo.FieldType.IsAssignableFrom(value?.GetType() ?? typeof(object)) || value == null)
                    {
                        fieldInfo.SetValue(obj, value);
                    }
                    else
                    {
                        Debug.LogWarning($"字段类型不兼容: 字段 {fieldName} 类型为 {fieldInfo.FieldType.Name}，尝试设置类型为 {value?.GetType().Name}");
                    }
                }
                else
                {
                    Debug.LogWarning($"未找到字段: {fieldName} 在类型 {type.Name} 中");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"设置字段 {fieldName} 时发生异常: {ex.ToString()}");
            }
        }

        /// <summary>
        /// 使用反射设置 AliyaMessage 的 imageId 字段
        /// </summary>
        /// <param name="aliyaMessage">AliyaMessage实例</param>
        /// <param name="imageId">图片ID</param>
        private static void SetImageId(AliyaMessage aliyaMessage, string imageId)
        {
            SetFieldValue(aliyaMessage, "imageId", imageId, typeof(AliyaMessage));
        }

        /// <summary>
        /// 使用反射设置 PlayerChoice 的 text 字段
        /// </summary>
        /// <param name="playerChoice">PlayerChoice实例</param>
        /// <param name="text">选择文本</param>
        private static void SetPlayerChoiceText(PlayerChoice playerChoice, string text)
        {
            SetFieldValue(playerChoice, "text", text ?? string.Empty, typeof(PlayerChoice));
        }

        /// <summary>
        /// 使用反射设置 PlayerChoice 的 targetBlock 字段
        /// </summary>
        /// <param name="playerChoice">PlayerChoice实例</param>
        /// <param name="targetBlock">目标区块</param>
        private static void SetPlayerChoiceTargetBlock(PlayerChoice playerChoice, Block targetBlock)
        {
            SetFieldValue(playerChoice, "targetBlock", targetBlock, typeof(PlayerChoice));
        }

        /// <summary>
        /// 使用反射设置 PlayerChoice 的 customMsgText 字段
        /// </summary>
        /// <param name="playerChoice">PlayerChoice实例</param>
        /// <param name="customMsgText">自定义消息文本</param>
        private static void SetPlayerChoiceCustomMsgText(PlayerChoice playerChoice, string customMsgText)
        {
            SetFieldValue(playerChoice, "customMsgText", customMsgText, typeof(PlayerChoice));
        }

        /// <summary>
        /// 使用反射设置 PlayerChoice 的 customImgMsg 字段
        /// </summary>
        /// <param name="playerChoice">PlayerChoice实例</param>
        /// <param name="customImgMsg">自定义图片消息</param>
        private static void SetPlayerChoiceCustomImgMsg(PlayerChoice playerChoice, string customImgMsg)
        {
            SetFieldValue(playerChoice, "customImgMsg", customImgMsg, typeof(PlayerChoice));
        }
        
        /// <summary>
        /// 使用反射设置 PlayerChoice 的 additionalEvents 字段
        /// </summary>
        /// <param name="playerChoice">PlayerChoice实例</param>
        /// <param name="additionalEvents">附加事件列表</param>
        private static void SetPlayerChoiceAdditionalEvents(PlayerChoice playerChoice, List<EAdditionalEvent> additionalEvents)
        {
            SetFieldValue(playerChoice, "additionalEvents", additionalEvents ?? new List<EAdditionalEvent>(), typeof(PlayerChoice));
        }
        #endregion

        #region InvokeInEnd
        /// <summary>
        /// 为一个block添加执行完成后的操作
        /// </summary>
        public static void InvokeInEnd(this Block b, Action act)
        {
            AddCustomAction(b, act);
        }
        #endregion

        /// <summary>
        /// 添加多个玩家选择选项
        /// </summary>
        /// <param name="block">所属 Block</param>
        /// <param name="options">选项列表，每个选项包含文本和目标 Block</param>
        public static void AddPlayerChoices(Block block, List<(string text, Block targetBlock)> options)
        {
            if (block == null || options == null || options.Count == 0)
            {
                Debug.LogError("参数无效：block 为 null 或 options 为空");
                return;
            }

            foreach (var option in options)
            {
                if (option.targetBlock == null)
                {
                    Debug.LogError("选项的 targetBlock 为 null");
                    continue;
                }

                PlayerChoice playerChoice = block.gameObject.AddComponent<PlayerChoice>();

                // 使用反射设置 text 字段
                SetPlayerChoiceText(playerChoice, option.text);

                // 使用反射设置 targetBlock 字段
                SetPlayerChoiceTargetBlock(playerChoice, option.targetBlock);

                // 使用反射设置 customMsgText 为空字符串（避免 null）
                SetPlayerChoiceCustomMsgText(playerChoice, string.Empty);

                // 使用反射设置 customImgMsg 为空字符串（避免 null）
                SetPlayerChoiceCustomImgMsg(playerChoice, string.Empty);
                
                // 使用反射设置 additionalEvents 为空列表（避免 null）
                SetPlayerChoiceAdditionalEvents(playerChoice, null);

                // 设置父子关系
                playerChoice.ParentBlock = block;
                playerChoice.CommandIndex = block.CommandList.Count;

                // 添加到 CommandList
                block.CommandList.Add(playerChoice);
            }
        }

        /// <summary>
        /// 添加多个玩家选择选项
        /// </summary>
        /// <param name="block">所属 Block</param>
        /// <param name="optionTexts">选项文本数组</param>
        /// <param name="targetBlocks">目标区块数组</param>
        public static void DoPlayerChoices(this Block block, string[] optionTexts, Block[] targetBlocks)
        {
            if (block == null || optionTexts == null || targetBlocks == null)
            {
                Debug.LogError("参数无效：block、optionTexts 或 targetBlocks 为 null");
                return;
            }

            if (optionTexts.Length != targetBlocks.Length)
            {
                Debug.LogError("选项文本数量和目标 Block 数量不匹配！");
                return;
            }

            var options = new List<(string text, Block targetBlock)>();
            for (int i = 0; i < optionTexts.Length; i++)
            {
                options.Add((optionTexts[i], targetBlocks[i]));
            }
            AddPlayerChoices(block, options);
        }

        public static void DoPlayerChoices(this Block block, string[] optionTexts, Block targetBlocks)
        {
            Block[] arr = new Block[optionTexts.Length];
            for (int i = 0; i < arr.Length; i++)
                arr[i] = targetBlocks;
            DoPlayerChoices(block, optionTexts, arr);
        }

        public static void DoPlayerChoices(this Block block, Block targetBlocks, params string[] strs)
        {
            DoPlayerChoices(block, strs, targetBlocks);
        }

        #region 添加对话 Say
        /// <summary>
        /// 通过一个正在执行的Block来实现Aliya的对话
        /// </summary>
        /// <param name="b">目标区块</param>
        /// <param name="text">对话内容</param>
        public static void Say(this Block b, string text, Sayer sayer = Sayer.Default, bool isTransmitted = false)
        {
            string str;
            if (sayer == Sayer.System)
                str = "[" + text + "]";
            else if (sayer == Sayer.Default)
                str = text;
            else
            {
                string s = sayer == Sayer.Unkown ? "???" : sayer.ToString();
                if (sayer == Sayer.Bitch)
                    s = "恶霸";
                str = "<" + sayer + "> " + text;
            }
            if (isTransmitted)
                str = "(" + str + ")";
            AddAliyaMessage(b, str);
        }

        public static void Say(this Block b, string[] strs, Sayer sayer = Sayer.Default, bool isTransmitted = false)
        {
            foreach (var i in strs)
                Say(b, i, sayer, isTransmitted);
        }
        public static void Say(this Block b, (string, Sayer)[] arr , bool isTransmitted = false)
        {
            foreach (var (str, sayer) in arr)
                Say(b, str, sayer, isTransmitted);
        }

        public static void Say(this Block b, params string[] strs)
        {
            foreach (var i in strs)
                Say(b, i, Sayer.Default, false);
        }
        #endregion

        #region 区块连接
        /// <summary>
        /// 添加一个流程控制命令，在当前区块结束后执行指定的目标区块
        /// </summary>
        /// <param name="block">当前区块</param>
        /// <param name="targetBlock">目标区块</param>
        public static void AddFlowControl(Block block, Block targetBlock)
        {
            if (block == null || targetBlock == null)
            {
                Debug.LogError("参数无效：block 或 targetBlock 为 null");
                return;
            }

            // 创建一个流程控制命令
            // 这里我们使用Fungus内置的Command来实现区块跳转
            // 注意：具体的实现可能需要根据Fungus的版本和API进行调整
            try
            {
                // 尝试使用Fungus的内置命令类型
                System.Type flowchartCommandType = System.Type.GetType("Fungus.FlowchartCommand, Fungus");
                if (flowchartCommandType != null)
                {
                    // 这里只是一个示例，实际的实现可能需要更复杂的逻辑
                    // 因为不同版本的Fungus可能有不同的API
                    Debug.Log("尝试添加流程控制命令");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"添加流程控制命令时发生异常: {ex.ToString()}");
            }
        }

        /// <summary>
        /// 添加一个自定义命令，在区块结束后执行指定的动作
        /// </summary>
        /// <param name="block">目标区块</param>
        /// <param name="action">要执行的动作</param>
        public static void AddCustomAction(Block block, Action action)
        {
            if (block == null || action == null)
            {
                Debug.LogError("参数无效：block 或 action 为 null");
                return;
            }

            // 创建一个自定义命令来执行动作
            try
            {
                // 这里我们创建一个简单的命令来执行动作
                // 注意：具体的实现可能需要根据Fungus的版本和API进行调整
                CustomActionCommand command = block.gameObject.AddComponent<CustomActionCommand>();
                command.Action = action;
                command.ParentBlock = block;
                command.CommandIndex = block.CommandList.Count;
                block.CommandList.Add(command);
            }
            catch (Exception ex)
            {
                Debug.LogError($"添加自定义动作命令时发生异常: {ex.ToString()}");
            }
        }
        #endregion
    }
}

public enum Sayer
{
    Default = 0,
    Unkown,
    Aliya,
    Kane,
    Ryoko,
    Leon,
    Penny,
    Bitch,
    System,
}