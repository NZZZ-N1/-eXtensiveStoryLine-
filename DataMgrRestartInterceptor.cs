using EasySaving;
using eXtensiveStoryLine.EslExecutor;
using HarmonyLib;
using System;
using System.Linq;
using System.Reflection;

namespace eXtensiveStoryLine
{
    public static class DataMgrRestartInterceptor
    {
        public static void Apply()
        {
            Harmony.CreateAndPatchAll(typeof(DataMgrRestartInterceptor));
            QLog.Log("拦截已创建", UnityEngine.LogType.Log);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(DataMgr), nameof(DataMgr.ClearPlayerDataForRuntime))]
        public static bool Prefix()
        {
            QLog.Log("游戏已重启，重置存档", UnityEngine.LogType.Log);

            StoryLineDataSaving.Delete();
            GameLinker.Instance.Start_JmpToModStoryLine();
            StoryLineExecutor.RestartIE();
            StoryLineExecutor.ClearCurrentNode();
            StoryLineTree.InitializeVariables();

            return true;
        }
    }
}
