using BepInEx;
using BepInEx.Unity.Mono;
using EasySaving;
using eXtensiveStoryLine.ESL;
using eXtensiveStoryLine.EslExecutor;
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace eXtensiveStoryLine
{
    [BepInPlugin(INFO.MOD_GUI, INFO.MOD_NAME, INFO.MOD_VERSION)]
    public class GameLinker : BaseUnityPlugin
    {
        public static GameLinker Instance { get; private set; }

        private FlowchartMgr flowchartMgr;
        
        public void Awake()
        {
            Instance = this;
            new QLog(Logger);
            DataMgrRestartInterceptor.Apply();

            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, INFO.SaveFolderName);
            QLog.Log("存档路径:" + path, UnityEngine.LogType.Log);
            new SavingInfo(path, INFO.SaveFileExtension, transform);
            QLog.Log($"<{INFO.MOD_NAME}> 加载完成", UnityEngine.LogType.Log);
            
            flowchartMgr = FlowchartMgr.GetInstance();
        }

        public IEnumerator Start()
        {
            QLog.Log("已初始化子组件", LogLevel.Warning);

            MonoBehaviour v = new GameObject("ModGuiController").AddComponent<TYPE_GuiController>();
            DontDestroyOnLoad(v.gameObject);

            StoryLineExecutor.InitializeExecutionCoroutine();

            yield return null;
            Start_JmpToModStoryLine();
        }

        public void Update()
        {
            // 检查flowchartMgr是否为null，如果是则尝试重新获取
            if (flowchartMgr == null)
            {
                flowchartMgr = FlowchartMgr.GetInstance();
                if (flowchartMgr != null)
                    QLog.Log("重新获取FlowchartMgr实例成功", UnityEngine.LogType.Log);
                else
                    return; 
            }

            // 只在需要时获取流程图和区块名称
            string flowchartName = flowchartMgr.NowFlowchartName;
            string blockName = flowchartMgr.NowBlockName;
            Update_CheckJmp(flowchartName, blockName);
        }

        void Update_CheckJmp(string nowFlowchartName, string nowBlockName)
        {
            if (StoryLineTree.rootTreeNode == null)
                return;

            if (nowFlowchartName == null || nowBlockName == null)
                return;
            StoryMetadata data = StoryLineTree.storyTree.Metadata;
            if (data == null)
                return;
            var insertData = data.InsertInfo;
            if (insertData == null)
                return;
            if (!(nowFlowchartName == insertData.FlowchartName && nowBlockName == insertData.FlowchartNodeId))
                return;

            //进入跳转替换的位置
            if (!StoryLineExecutor.ExecutingStoryLine)
                StoryLineExecutor.StartExecutingAt(insertData.StoryStartNodeId);
        }

        public void Start_JmpToModStoryLine()
        {
            if (StoryLineTree.storyTree == null)
                return;

            //如果有存档就直接从存档位置开始
            bool hasDataSaved = StoryLineDataSaving.Load();
            if (hasDataSaved)
                return;
        }
    }
}