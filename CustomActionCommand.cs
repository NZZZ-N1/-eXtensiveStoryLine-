using Fungus;
using System;
using UnityEngine;

namespace eXtensiveStoryLine
{
    /// <summary>
    /// 自定义动作命令，用于在Fungus流程中执行自定义的C#动作
    /// </summary>
    public class CustomActionCommand : Command
    {
        /// <summary>
        /// 要执行的自定义动作
        /// </summary>
        public Action Action { get; set; }

        /// <summary>
        /// 命令执行时调用
        /// </summary>
        public override void OnEnter()
        {
            try
            {
                Action?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogError($"执行自定义动作时发生异常: {ex.ToString()}");
            }
            finally
            {
                Continue();
            }
        }

        /// <summary>
        /// 获取命令摘要
        /// </summary>
        /// <returns>命令摘要</returns>
        public override string GetSummary()
        {
            return "执行自定义动作";
        }
    }
}