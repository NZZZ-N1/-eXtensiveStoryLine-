using System;

namespace ExlStoryLineEditor.ESL
{
    /// <summary>
    /// 条件表达式评估器，支持使用 {{valueName}} 语法引用变量
    /// 支持逻辑运算符：&&（与）、||（或）
    /// 支持比较运算符：>=、<=、!=、==、=、>、<
    /// </summary>
    public static class ConditionEvaluator
    {
        /// <summary>
        /// 评估条件表达式
        /// </summary>
        /// <param name="condition">条件表达式字符串</param>
        /// <returns>条件结果，空条件返回 true</returns>
        public static bool Evaluate(string condition)
        {
            if (string.IsNullOrEmpty(condition))
                return true;

            condition = condition.Trim();

            // 空字符串视为 true
            if (condition.Length == 0)
                return true;

            // 布尔字面量
            if (string.Equals(condition, "true", StringComparison.OrdinalIgnoreCase))
                return true;
            if (string.Equals(condition, "false", StringComparison.OrdinalIgnoreCase))
                return false;

            // 纯变量引用 {{varName}}
            if (condition.StartsWith("{{") && condition.EndsWith("}}"))
            {
                string varName = condition.Substring(2, condition.Length - 4);
                object value = VariableManager.GetValue(varName);
                if (value is bool bVal)
                    return bVal;
                return value != null;
            }

            // 单大括号兼容：{varName}
            if (condition.StartsWith("{") && condition.EndsWith("}") &&
                !condition.StartsWith("{{"))
            {
                string varName = condition.Substring(1, condition.Length - 2);
                object value = VariableManager.GetValue(varName);
                if (value is bool bVal)
                    return bVal;
                return value != null;
            }

            // 逻辑与 &&（优先级高于 ||）
            if (condition.Contains("&&"))
            {
                string[] parts = condition.Split(new[] { "&&" }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string part in parts)
                {
                    if (!Evaluate(part.Trim()))
                        return false;
                }
                return true;
            }

            // 逻辑或 ||
            if (condition.Contains("||"))
            {
                string[] parts = condition.Split(new[] { "||" }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string part in parts)
                {
                    if (Evaluate(part.Trim()))
                        return true;
                }
                return false;
            }

            // 比较运算（按长度从长到短，防止 == 被 = 截断）
            string[] operators = { ">=", "<=", "!=", "==", ">", "<", "=" };
            foreach (string op in operators)
            {
                int idx = condition.IndexOf(op, StringComparison.Ordinal);
                if (idx > 0)
                {
                    string left = condition.Substring(0, idx).Trim();
                    string right = condition.Substring(idx + op.Length).Trim();

                    // 解析左右值
                    object leftValue = VariableManager.ParseValue(left);
                    object rightValue = VariableManager.ParseValue(right);

                    // 左值为空直接返回 false
                    if (leftValue == null)
                        return false;

                    return CompareValues(leftValue, rightValue, op);
                }
            }

            // 无运算符：作为变量名或表达式处理
            // 先尝试整段解析为值
            object varValue = VariableManager.ParseValue(condition);
            if (varValue is bool bVal2)
                return bVal2;
            if (varValue != null)
            {
                // 数值非零视为 true
                if (varValue is int iVal) return iVal != 0;
                if (varValue is float fVal) return Math.Abs(fVal) > float.Epsilon;
                if (varValue is double dVal) return Math.Abs(dVal) > double.Epsilon;
                // 字符串非空视为 true
                if (varValue is string sVal) return !string.IsNullOrEmpty(sVal);
                // 其他非 null 对象视为 true
                return true;
            }

            // 尝试作为表达式计算
            object exprResult = VariableManager.EvaluateExpression(condition);
            if (exprResult is bool bVal3)
                return bVal3;
            if (exprResult != null)
            {
                if (exprResult is int iVal2) return iVal2 != 0;
                if (exprResult is float fVal2) return Math.Abs(fVal2) > float.Epsilon;
                if (exprResult is double dVal2) return Math.Abs(dVal2) > double.Epsilon;
                return true;
            }

            // 无法解析，默认返回 true（与模组原逻辑一致）
            return true;
        }

        /// <summary>
        /// 比较两个值
        /// </summary>
        private static bool CompareValues(object left, object right, string op)
        {
            // 类型优先级：int < float < double
            // 尝试按数值类型比较
            if (TryGetNumeric(left, out double leftNum) && TryGetNumeric(right, out double rightNum))
            {
                return CompareNumbers(leftNum, rightNum, op);
            }

            // 布尔比较
            if (left is bool leftBool && right is bool rightBool)
            {
                return CompareBools(leftBool, rightBool, op);
            }
            if (left is bool leftBool2)
            {
                if (right is string rightStr)
                {
                    if (bool.TryParse(rightStr, out bool rb))
                        return CompareBools(leftBool2, rb, op);
                    if (string.Equals(rightStr, "true", StringComparison.OrdinalIgnoreCase))
                        return CompareBools(leftBool2, true, op);
                    if (string.Equals(rightStr, "false", StringComparison.OrdinalIgnoreCase))
                        return CompareBools(leftBool2, false, op);
                }
                // 0/1 兼容
                if (TryGetNumeric(right, out double rbNum))
                    return CompareBools(leftBool2, rbNum != 0, op);
            }
            if (right is bool rightBool2)
            {
                if (left is string leftStr)
                {
                    if (bool.TryParse(leftStr, out bool lb))
                        return CompareBools(lb, rightBool2, op);
                    if (string.Equals(leftStr, "true", StringComparison.OrdinalIgnoreCase))
                        return CompareBools(true, rightBool2, op);
                    if (string.Equals(leftStr, "false", StringComparison.OrdinalIgnoreCase))
                        return CompareBools(false, rightBool2, op);
                }
                if (TryGetNumeric(left, out double lbNum))
                    return CompareBools(lbNum != 0, rightBool2, op);
            }

            // 字符串比较
            string leftStrVal = left?.ToString() ?? "";
            string rightStrVal = right?.ToString() ?? "";
            return CompareStrings(leftStrVal, rightStrVal, op);
        }

        /// <summary>
        /// 尝试将对象转换为数值（double）
        /// </summary>
        private static bool TryGetNumeric(object obj, out double value)
        {
            value = 0;
            switch (obj)
            {
                case int i:
                    value = i;
                    return true;
                case float f:
                    value = f;
                    return true;
                case double d:
                    value = d;
                    return true;
                case long l:
                    value = l;
                    return true;
                case short s:
                    value = s;
                    return true;
                case byte b:
                    value = b;
                    return true;
                case decimal dec:
                    value = (double)dec;
                    return true;
                case string str:
                    if (double.TryParse(str, out double parsed))
                    {
                        value = parsed;
                        return true;
                    }
                    return false;
                default:
                    return false;
            }
        }

        /// <summary>
        /// 数值比较
        /// </summary>
        private static bool CompareNumbers(double left, double right, string op)
        {
            switch (op)
            {
                case ">": return left > right;
                case "<": return left < right;
                case ">=": return left >= right;
                case "<=": return left <= right;
                case "==":
                case "=": return Math.Abs(left - right) < 1e-9;
                case "!=": return Math.Abs(left - right) >= 1e-9;
                default: return false;
            }
        }

        /// <summary>
        /// 布尔比较
        /// </summary>
        private static bool CompareBools(bool left, bool right, string op)
        {
            switch (op)
            {
                case "==":
                case "=": return left == right;
                case "!=": return left != right;
                default: return false;
            }
        }

        /// <summary>
        /// 字符串比较
        /// </summary>
        private static bool CompareStrings(string left, string right, string op)
        {
            switch (op)
            {
                case "==":
                case "=": return left == right;
                case "!=": return left != right;
                default: return false;
            }
        }
    }
}
