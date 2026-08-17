using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;

namespace ExlStoryLineEditor.ESL
{
    /// <summary>
    /// 编辑器变量管理器，负责存储变量、解析变量语法、计算表达式
    /// 变量引用语法：{{valueName}}
    /// </summary>
    public static class VariableManager
    {
        private static readonly Dictionary<string, object> _variableStore = new Dictionary<string, object>();

        /// <summary>
        /// 获取所有已存储的变量
        /// </summary>
        public static (string, object)[] GetAllVariables()
        {
            var result = new (string, object)[_variableStore.Count];
            int index = 0;
            foreach (var kvp in _variableStore)
            {
                result[index++] = (kvp.Key, kvp.Value);
            }
            return result;
        }

        /// <summary>
        /// 批量设置变量（会先清空现有变量）
        /// </summary>
        public static void SetAllVariables((string, object)[] arr)
        {
            _variableStore.Clear();
            if (arr == null)
                return;
            foreach (var pair in arr)
            {
                _variableStore[pair.Item1] = pair.Item2;
            }
        }

        /// <summary>
        /// 从 StoryMetadata 初始化变量默认值
        /// </summary>
        public static void InitializeFromMetadata(StoryMetadata metadata)
        {
            _variableStore.Clear();
            if (metadata?.Variables == null)
                return;
            foreach (var variable in metadata.Variables)
            {
                if (variable == null || string.IsNullOrEmpty(variable.Name))
                    continue;
                _variableStore[variable.Name] = variable.Default;
            }
        }

        /// <summary>
        /// 获取变量值
        /// 查找顺序：本地存储 → null
        /// </summary>
        /// <param name="varName">变量名称</param>
        /// <returns>变量值，未找到返回 null</returns>
        public static object GetValue(string varName)
        {
            if (string.IsNullOrEmpty(varName))
                return null;

            if (_variableStore.TryGetValue(varName, out object value))
            {
                return value;
            }
            return null;
        }

        /// <summary>
        /// 设置变量值
        /// </summary>
        public static void SetValue(string varName, object value)
        {
            if (string.IsNullOrEmpty(varName))
                return;

            if (_variableStore.ContainsKey(varName))
                _variableStore[varName] = value;
            else
                _variableStore.Add(varName, value);
        }

        /// <summary>
        /// 清除所有变量
        /// </summary>
        public static void ClearAll()
        {
            _variableStore.Clear();
        }

        /// <summary>
        /// 尝试解析单个值：字面量或 {{varName}} 变量引用
        /// </summary>
        /// <param name="token">待解析的字符串</param>
        /// <returns>解析后的值</returns>
        public static object ParseValue(string token)
        {
            if (string.IsNullOrEmpty(token))
                return null;

            token = token.Trim();

            // 双大括号变量语法：{{varName}}
            if (token.StartsWith("{{") && token.EndsWith("}}"))
            {
                string varName = token.Substring(2, token.Length - 4);
                return GetValue(varName);
            }

            // 布尔字面量
            if (string.Equals(token, "true", StringComparison.OrdinalIgnoreCase))
                return true;
            if (string.Equals(token, "false", StringComparison.OrdinalIgnoreCase))
                return false;

            // 整数字面量
            if (int.TryParse(token, out int intValue))
                return intValue;

            // 浮点数字面量
            if (float.TryParse(token, out float floatValue))
                return floatValue;

            // 字符串字面量（带引号）
            if ((token.StartsWith("\"") && token.EndsWith("\"")) ||
                (token.StartsWith("'") && token.EndsWith("'")))
            {
                return token.Substring(1, token.Length - 2);
            }

            // 尝试作为裸变量名（不带大括号）
            object varValue = GetValue(token);
            if (varValue != null)
                return varValue;

            // 作为普通字符串
            return token;
        }

        /// <summary>
        /// 计算表达式，支持变量替换和算术运算
        /// </summary>
        /// <param name="expression">表达式字符串</param>
        /// <returns>计算结果，出错返回 null</returns>
        public static object EvaluateExpression(string expression)
        {
            if (string.IsNullOrEmpty(expression))
                return null;

            expression = expression.Trim();

            // 布尔字面量
            if (string.Equals(expression, "true", StringComparison.OrdinalIgnoreCase))
                return true;
            if (string.Equals(expression, "false", StringComparison.OrdinalIgnoreCase))
                return false;

            // 纯整数字面量
            if (int.TryParse(expression, out int intValue))
                return intValue;

            // 纯浮点数字面量
            if (float.TryParse(expression, out float floatValue))
                return floatValue;

            // 纯变量引用 {{varName}}
            if (expression.StartsWith("{{") && expression.EndsWith("}}"))
            {
                string varName = expression.Substring(2, expression.Length - 4);
                object varValue = GetValue(varName);
                if (varValue != null)
                    return varValue;
                return null;
            }

            // 处理包含 {{varName}} 语法的表达式，先替换所有变量
            string processedExpression = ReplaceVariablesInExpression(expression);

            try
            {
                using var dt = new DataTable();
                object result = dt.Compute(processedExpression, null);
                if (result is int)
                    return (int)result;
                if (result is float)
                    return (float)result;
                if (result is double dVal)
                {
                    if (dVal == Math.Floor(dVal))
                        return (int)dVal;
                    return (float)dVal;
                }
                if (result is decimal decVal)
                {
                    if (decVal == Math.Floor(decVal))
                        return (int)decVal;
                    return (float)decVal;
                }
                return result;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 将表达式中的 {{varName}} 替换为变量值（用于 DataTable.Compute）
        /// 布尔值转为 1/0，其他类型转为字符串
        /// </summary>
        private static string ReplaceVariablesInExpression(string expression)
        {
            return Regex.Replace(expression, @"{{(\w+)}}", match =>
            {
                string varName = match.Groups[1].Value;
                object val = GetValue(varName);
                if (val != null)
                {
                    if (val is bool bVal)
                        return bVal ? "1" : "0";
                    return val.ToString();
                }
                return "0";
            });
        }

        /// <summary>
        /// 替换文本中的 {{varName}} 为变量值（用于显示文本）
        /// 未找到的变量保持原样
        /// </summary>
        public static string ReplaceVariablesInText(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            return Regex.Replace(text, @"{{(\w+)}}", match =>
            {
                string varName = match.Groups[1].Value;
                object value = GetValue(varName);
                if (value != null)
                    return value.ToString();
                return match.Value;
            });
        }

        /// <summary>
        /// 从文本中提取所有引用的变量名（去重）
        /// </summary>
        public static string[] ExtractVariableNames(string text)
        {
            if (string.IsNullOrEmpty(text))
                return Array.Empty<string>();

            var matches = Regex.Matches(text, @"{{(\w+)}}");
            var names = new HashSet<string>();
            foreach (Match m in matches)
            {
                names.Add(m.Groups[1].Value);
            }
            return names.ToArray();
        }
    }
}
