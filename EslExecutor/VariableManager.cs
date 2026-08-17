using Fungus;
using OverallTK.Generic;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;

namespace eXtensiveStoryLine.EslExecutor
{
    public static class VariableManager
    {
        static Dictionary<string, object> variableStore = new Dictionary<string, object>();

        public static (string, object)[] GetAllVariables()
        {
            (string, object)[] result = new (string, object)[variableStore.Count];
            int index = 0;
            foreach (var kvp in variableStore)
            {
                result[index++] = (kvp.Key, kvp.Value);
            }
            return result;
        }

        public static void SetAllVariables((string, object)[] arr)
        {
            variableStore.Clear();
            if (arr == null)
                return;
            foreach (var pair in arr)
            {
                variableStore[pair.Item1] = pair.Item2;
            }
        }

        public static object GetValue(string varName)
        {
            if (string.IsNullOrEmpty(varName))
                return null;

            if (variableStore.TryGetValue(varName, out object value))
            {
                QLog.Log("GetValue: " + varName + " found in variableStore, value: " + value, LogLevel.Info);
                return value;
            }

            try
            {
                var dataMgr = SingletonMono<DataMgr>.GetInstance();
                QLog.Log("GetValue: DataMgr instance: " + (dataMgr != null), LogLevel.Info);
                
                if (dataMgr != null)
                {
                    var playerData = dataMgr.LoadPlayerData();
                    QLog.Log("GetValue: playerData: " + (playerData != null), LogLevel.Info);
                    
                    if (playerData != null)
                    {
                        var varTable = playerData.variableArrayTable.ToDicTable();
                        QLog.Log("GetValue: varTable: " + (varTable != null), LogLevel.Info);
                        
                        if (varTable != null)
                        {
                            QLog.Log("GetValue: intVariables count: " + varTable.intVariables.Count, LogLevel.Info);
                            QLog.Log("GetValue: floatVariables count: " + varTable.floatVariables.Count, LogLevel.Info);
                            QLog.Log("GetValue: stringVariables count: " + varTable.stringVariables.Count, LogLevel.Info);
                            QLog.Log("GetValue: boolVariables count: " + varTable.boolVariables.Count, LogLevel.Info);
                            
                            if (varTable.intVariables.TryGetValue(varName, out int intVal))
                            {
                                QLog.Log("GetValue: " + varName + " found in intVariables, value: " + intVal, LogLevel.Info);
                                return intVal;
                            }
                            if (varTable.floatVariables.TryGetValue(varName, out float floatVal))
                            {
                                QLog.Log("GetValue: " + varName + " found in floatVariables, value: " + floatVal, LogLevel.Info);
                                return floatVal;
                            }
                            if (varTable.stringVariables.TryGetValue(varName, out string strVal))
                            {
                                QLog.Log("GetValue: " + varName + " found in stringVariables, value: " + strVal, LogLevel.Info);
                                return strVal;
                            }
                            if (varTable.boolVariables.TryGetValue(varName, out bool boolVal))
                            {
                                QLog.Log("GetValue: " + varName + " found in boolVariables, value: " + boolVal, LogLevel.Info);
                                return boolVal;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                QLog.Error("GetValue exception: " + ex.ToString());
            }

            try
            {
                Flowchart flowChart = FlowchartMgr.GetInstance().FlowchartIsExecuting;
                QLog.Log("GetValue: flowChart: " + (flowChart != null), LogLevel.Info);
                
                if (flowChart != null)
                {
                    Variable variable = flowChart.GetVariable(varName);
                    QLog.Log("GetValue: variable from flowChart: " + (variable != null), LogLevel.Info);
                    
                    if (variable != null)
                    {
                        object varValue = variable.GetValue();
                        QLog.Log("GetValue: " + varName + " found in flowChart, value: " + varValue, LogLevel.Info);
                        return varValue;
                    }
                }
            }
            catch (Exception ex)
            {
                QLog.Error("GetValue flowChart exception: " + ex.ToString());
            }

            QLog.Warning("GetValue: " + varName + " not found in any storage");
            return null;
        }

        public static void SetValue(string varName, object value)
        {
            try
            {
                var playerData = SingletonMono<DataMgr>.GetInstance().LoadPlayerData();
                if (playerData != null)
                {
                    var varTable = playerData.variableArrayTable.ToDicTable();
                    if (value is int)
                        varTable.intVariables[varName] = (int)value;
                    else if (value is float)
                        varTable.floatVariables[varName] = (float)value;
                    else if (value is string)
                        varTable.stringVariables[varName] = (string)value;
                    else if (value is bool)
                        varTable.boolVariables[varName] = (bool)value;
                }
            }
            catch (Exception)
            {
            }

            if (variableStore.ContainsKey(varName))
                variableStore[varName] = value;
            else
                variableStore.Add(varName, value);
        }

        public static object EvaluateExpression(string expression)
        {
            if (string.IsNullOrEmpty(expression))
                return null;

            expression = expression.Trim();

            if (string.Equals(expression, "true", StringComparison.OrdinalIgnoreCase))
                return true;

            if (string.Equals(expression, "false", StringComparison.OrdinalIgnoreCase))
                return false;

            if (int.TryParse(expression, out int intValue))
                return intValue;

            if (float.TryParse(expression, out float floatValue))
                return floatValue;

            string varName = expression;
            if (expression.StartsWith("{") && expression.EndsWith("}"))
            {
                varName = expression.Substring(1, expression.Length - 2);
            }
            object varValue = GetValue(varName);
            if (varValue != null)
                return varValue;

            string processedExpression = Regex.Replace(expression, @"\b[a-zA-Z_]\w*\b", match =>
            {
                string name = match.Value;
                object val = GetValue(name);
                if (val != null)
                {
                    if (val is bool)
                        return ((bool)val) ? "1" : "0";
                    return val.ToString();
                }
                return "0";
            });

            try
            {
                DataTable dt = new DataTable();
                object result = dt.Compute(processedExpression, null);
                if (result is int)
                    return (int)result;
                if (result is float)
                    return (float)result;
                if (result is double)
                {
                    double dVal = (double)result;
                    if (dVal == Math.Floor(dVal))
                        return (int)dVal;
                    return (float)dVal;
                }
                return result;
            }
            catch (Exception ex)
            {
                QLog.Error("EvaluateExpression compute error: " + ex.ToString());
                return null;
            }
        } 
         
        public static string ReplaceVariablesInText(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            return Regex.Replace(text, @"{{(\w+)}}", match =>
            {
                string varName = match.Groups[1].Value;
                if (varName != "PlayerName")
                {
                    object value = GetValue(varName);
                    if (value != null)
                        return value.ToString();
                    return match.Value;
                }
                else
                {
                    return INFO.PlayerName;
                }
            });
        }
    }
}