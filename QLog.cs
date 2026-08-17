using BepInEx.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace eXtensiveStoryLine
{
    /// <summary>
    /// 日志级别枚举
    /// </summary>
    public enum LogLevel
    {
        Trace = 0,
        Debug = 1,
        Info = 2,
        Warning = 3,
        Error = 4,
        Fatal = 5
    }

    public class QLog
    {
        static QLog Instance;
        ManualLogSource source;
        
        // 当前日志级别
        public static LogLevel CurrentLogLevel { get; set; } = LogLevel.Info;
        
        // 日志标签过滤
        private static HashSet<string> enabledTags = new HashSet<string>();

        public QLog(ManualLogSource s)
        {
            Instance = this;
            source = s;
        }

        public static ManualLogSource LogSource => Instance?.source;

        /// <summary>
        /// 启用指定标签的日志
        /// </summary>
        /// <param name="tag">日志标签</param>
        public static void EnableTag(string tag)
        {
            enabledTags.Add(tag);
        }

        /// <summary>
        /// 禁用指定标签的日志
        /// </summary>
        /// <param name="tag">日志标签</param>
        public static void DisableTag(string tag)
        {
            enabledTags.Remove(tag);
        }

        /// <summary>
        /// 检查标签是否启用
        /// </summary>
        /// <param name="tag">日志标签</param>
        /// <returns>是否启用</returns>
        private static bool IsTagEnabled(string tag)
        {
            return string.IsNullOrEmpty(tag) || enabledTags.Contains(tag);
        }

        /// <summary>
        /// 检查日志级别是否启用
        /// </summary>
        /// <param name="level">日志级别</param>
        /// <returns>是否启用</returns>
        private static bool IsLevelEnabled(LogLevel level)
        {
            return level >= CurrentLogLevel;
        }

        /// <summary>
        /// 记录日志
        /// </summary>
        /// <param name="msg">日志消息</param>
        /// <param name="level">日志级别</param>
        /// <param name="tag">日志标签</param>
        public static void Log(string msg, LogLevel level = LogLevel.Info, string tag = null)
        {
            if (LogSource == null) return;
            
            // 检查日志级别和标签
            if (!IsLevelEnabled(level) || !IsTagEnabled(tag)) return;
            
            // 构建日志消息
            string logMessage = string.IsNullOrEmpty(tag) ? msg : $"[{tag}] {msg}";
            
            // 根据日志级别输出
            switch (level)
            {
                case LogLevel.Trace:
                case LogLevel.Debug:
                case LogLevel.Info:
                    LogSource.LogMessage(logMessage);
                    break;
                case LogLevel.Warning:
                    LogSource.LogWarning(logMessage);
                    break;
                case LogLevel.Error:
                case LogLevel.Fatal:
                    LogSource.LogError(logMessage);
                    break;
            }
        }

        /// <summary>
        /// 记录调试日志
        /// </summary>
        /// <param name="msg">日志消息</param>
        /// <param name="tag">日志标签</param>
        public static void Debug(string msg, string tag = null)
        {
            Log(msg, LogLevel.Debug, tag);
        }

        /// <summary>
        /// 记录信息日志
        /// </summary>
        /// <param name="msg">日志消息</param>
        /// <param name="tag">日志标签</param>
        public static void Info(string msg, string tag = null)
        {
            Log(msg, LogLevel.Info, tag);
        }

        /// <summary>
        /// 记录警告日志
        /// </summary>
        /// <param name="msg">日志消息</param>
        /// <param name="tag">日志标签</param>
        public static void Warning(string msg, string tag = null)
        {
            Log(msg, LogLevel.Warning, tag);
        }

        /// <summary>
        /// 记录错误日志
        /// </summary>
        /// <param name="msg">日志消息</param>
        /// <param name="tag">日志标签</param>
        public static void Error(string msg, string tag = null)
        {
            Log(msg, LogLevel.Error, tag);
        }

        /// <summary>
        /// 记录致命错误日志
        /// </summary>
        /// <param name="msg">日志消息</param>
        /// <param name="tag">日志标签</param>
        public static void Fatal(string msg, string tag = null)
        {
            Log(msg, LogLevel.Fatal, tag);
        }

        /// <summary>
        /// 兼容旧版本的日志方法
        /// </summary>
        /// <param name="msg">日志消息</param>
        /// <param name="t">Unity日志类型</param>
        public static void Log(string msg, LogType t = LogType.Log)
        {
            LogLevel level;
            switch (t)
            {
                case LogType.Log:
                    level = LogLevel.Info;
                    break;
                case LogType.Warning:
                case LogType.Assert:
                    level = LogLevel.Warning;
                    break;
                case LogType.Error:
                case LogType.Exception:
                    level = LogLevel.Error;
                    break;
                default:
                    level = LogLevel.Info;
                    break;
            }
            Log(msg, level);
        }
    }
}