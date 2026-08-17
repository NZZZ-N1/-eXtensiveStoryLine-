using eXtensiveStoryLine;
using eXtensiveStoryLine.EslExecutor;
using OverallTK.Generic;
using System;
using System.Text;
using UnityEngine;
using static INFO;

public class TYPE_GuiController : MonoBehaviour
{
    static TYPE_GuiController instance;
    #region WindowInfos
    static bool WindowOpen = false;

    //窗口长宽
    static float Width;// = 0;
    static float Height; //= 0;

    //窗口文本区域起始位置
    const float WinWidthPosMul = 0.15f;
    const float WinHeightPosMul = 0.1f;

    //窗口长宽是屏幕的多少
    const float WidthStart = 0.4f;
    const float HeightStart = 0.8f;

    //窗口位置(相对于屏幕)
    const float WidthPos = 0.07f;
    const float HeightPos = 0.08f;
    #endregion

    static string jmpFlowchartName = "";
    static string jmpBlockName = "";

    static string variablesInfo = "Undetected";

    //FuncCaller
    public void Awake()
    {
        instance = this;
    }
    public void Start()
    {

    }
    public void Update()
    {
        Update_SetWindowOpen();
        //Debug.Log(WindowOpen);
    }

    //FuncHead
    public void OnGUI()
    {
        if (!WindowOpen)
            return;
        //Log.LogInfo("test window");

        float width = Screen.width;
        float height = Screen.height;
        Width = width * WidthStart;
        Height = height * HeightStart;
        Rect windowRect = new Rect(width * WidthPos, height * HeightPos, Width, Height);
        windowRect = GUI.Window(791043, windowRect, DoMyWindow, (MOD_NAME + ".toolWindow"));
    }
    public void DoMyWindow(int WinID)
    {
        void endl(int line = 1) { for (int i = 0; i < line; i++) GUILayout.Label(""); };
        void ___() { endl(); }

        GUILayout.BeginArea(new Rect(
            Width * WinWidthPosMul,
            Height * WinHeightPosMul,
            Width * (1 - WinWidthPosMul * 2.2f),
            Height * (1 - WinHeightPosMul * 2.2f)
            ));
        {
            //块信息
            {
                var flowchartMgr = FlowchartMgr.GetInstance();
                string flowchartName = flowchartMgr.NowFlowchartName;
                string blockName = flowchartMgr.NowBlockName;
                GUILayout.Label("Flowchart名称：" + flowchartName + "\nBlock名称：" + blockName);
            }

            ___();

#if DEBUG
            //停用原游戏Fungus
            if (GUILayout.Button("停用原游戏的Fungus流程"))
                StoryLineExecutor.StopFungus();

            //加载模组流程
            if (GUILayout.Button("强制加载模组流程"))
            {
                bool hasDataSaved = StoryLineDataSaving.Load();
                if (!hasDataSaved)
                    StoryLineExecutor.StartExecutingAt(StoryLineTree.storyTree.Metadata.InsertInfo.StoryStartNodeId);
            }
            ___();

            GUILayout.Label("<跳转节点>");
            GUILayout.Label("(仅支持跳转游戏本体的位置)");
            GUILayout.Label("(这个操作有点危险，小心报错)");
            GUILayout.Label("(模组剧情开始时会和原游戏Fungus打一架)");
            GUILayout.Label("(所以模组剧情开始后此功能无效(理论上是的，不过总有意外))");
            GUILayout.Label("flowchartName");
            jmpFlowchartName = GUILayout.TextField(jmpFlowchartName);
            GUILayout.Label("blockName");
            jmpBlockName = GUILayout.TextField(jmpBlockName);
            if (GUILayout.Button("确认跳转")) 
            {
                var mgr = SingletonMono<FlowchartMgr>.GetInstance();
                mgr.ExecuteFlowChart(jmpFlowchartName, jmpBlockName);
            }


            ___();

            if (GUILayout.Button("输出变量信息(小心剧透)")) 
            {
                StringBuilder sb = new StringBuilder();
                var arr = VariableManager.GetAllVariables();
                QLog.Warning(arr.Length.ToString());
                foreach (var (name, value) in arr)
                    sb.AppendLine("<" + name + ">:" + value.ToString());
                variablesInfo = sb.ToString();
                if (variablesInfo.Length <= 1)
                    variablesInfo = "无变量";
            }
            GUILayout.Label(variablesInfo);
#endif
        }
        GUILayout.EndArea();
    }

    //FuncBody
    void Update_SetWindowOpen()
    {
        if (Input.GetKeyDown(KeyCode.Slash))
        {
            //Logs.LogMessage("Change window Open");
            WindowOpen = !WindowOpen;
        }
    }
}