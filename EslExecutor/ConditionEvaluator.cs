using UnityEngine;

namespace eXtensiveStoryLine.EslExecutor
{
    public static class ConditionEvaluator
    {
        public static bool Evaluate(string condition)
        {
            if (string.IsNullOrEmpty(condition))
                return true;

            condition = condition.Trim();

            if (string.Equals(condition, "true", System.StringComparison.OrdinalIgnoreCase))
                return true;

            if (string.Equals(condition, "false", System.StringComparison.OrdinalIgnoreCase))
                return false;

            if (condition.StartsWith("{") && condition.EndsWith("}"))
            {
                string varName = condition.Substring(1, condition.Length - 2);
                object value = VariableManager.GetValue(varName);
                if (value is bool)
                    return (bool)value;
                return value != null;
            }

            if (condition.Contains("&&"))
            {
                string[] parts = condition.Split(new[] { "&&" }, System.StringSplitOptions.RemoveEmptyEntries);
                foreach (string part in parts)
                {
                    if (!Evaluate(part.Trim()))
                        return false;
                }
                return true;
            }

            if (condition.Contains("||"))
            {
                string[] parts = condition.Split(new[] { "||" }, System.StringSplitOptions.RemoveEmptyEntries);
                foreach (string part in parts)
                {
                    if (Evaluate(part.Trim()))
                        return true;
                }
                return false;
            }

            string[] operators = { ">=", "<=", "!=", "==", ">", "<", "=" };
            foreach (string op in operators)
            {
                int idx = condition.IndexOf(op);
                if (idx > 0)
                {
                    string left = condition.Substring(0, idx).Trim();
                    string right = condition.Substring(idx + op.Length).Trim();

                    if (left.StartsWith("{") && left.EndsWith("}"))
                        left = left.Substring(1, left.Length - 2);

                    object leftValue = VariableManager.GetValue(left);
                    if (leftValue == null)
                        return false;

                    bool result = false;
                    if (leftValue is int)
                    {
                        int leftInt = (int)leftValue;
                        if (int.TryParse(right, out int rightInt))
                            result = CompareInts(leftInt, rightInt, op);
                    }
                    else if (leftValue is float)
                    {
                        float leftFloat = (float)leftValue;
                        if (float.TryParse(right, out float rightFloat))
                            result = CompareFloats(leftFloat, rightFloat, op);
                    }
                    else if (leftValue is bool)
                    {
                        bool leftBool = (bool)leftValue;
                        if (bool.TryParse(right, out bool rightBool))
                            result = CompareBools(leftBool, rightBool, op);
                        else if (string.Equals(right, "true", System.StringComparison.OrdinalIgnoreCase))
                            result = CompareBools(leftBool, true, op);
                        else if (string.Equals(right, "false", System.StringComparison.OrdinalIgnoreCase))
                            result = CompareBools(leftBool, false, op);
                    }
                    else if (leftValue is string)
                    {
                        string leftStr = (string)leftValue;
                        result = CompareStrings(leftStr, right, op);
                    }

                    return result;
                }
            }

            object varValue = VariableManager.GetValue(condition);
            if (varValue is bool)
                return (bool)varValue;
            if (varValue != null)
                return true;

            return true;
        }

        static bool CompareInts(int left, int right, string op)
        {
            switch (op)
            {
                case ">": return left > right;
                case "<": return left < right;
                case ">=": return left >= right;
                case "<=": return left <= right;
                case "==":
                case "=": return left == right;
                case "!=": return left != right;
                default: return false;
            }
        }

        static bool CompareFloats(float left, float right, string op)
        {
            switch (op)
            {
                case ">": return left > right;
                case "<": return left < right;
                case ">=": return left >= right;
                case "<=": return left <= right;
                case "==":
                case "=": return Mathf.Approximately(left, right);
                case "!=": return !Mathf.Approximately(left, right);
                default: return false;
            }
        }

        static bool CompareBools(bool left, bool right, string op)
        {
            switch (op)
            {
                case "==":
                case "=": return left == right;
                case "!=": return left != right;
                default: return false;
            }
        }

        static bool CompareStrings(string left, string right, string op)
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