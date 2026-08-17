using Cysharp.Threading.Tasks;
using Designer;
using eXtensiveStoryLine.ESL;
using eXtensiveStoryLine.MusicManagement;
using Fungus;
using GameUI;
using OverallTK.Generic;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace eXtensiveStoryLine.EslExecutor
{
    public static class StoryLineExecutor
    {
        public static TreeNode CurrentNode { get; private set; } = null;
        public static void ClearCurrentNode() => CurrentNode = null;

        public static void StartExecutingAt(string id)
        {

            TreeNode node = StoryLineTree.Find(id);
            if (node == null)
            {
                QLog.Error("尝试执行一个不存在的节点，ID：" + id);
                return;
            }

            if (CurrentNode == node)
                return;
            QLog.Info("开始执行，从节点ID为" + node.Id);
            CurrentNode = node;
        }

        static bool hasInitializeExecutionCoroutine = false;
        public static void InitializeExecutionCoroutine()
        {
            if (hasInitializeExecutionCoroutine)
                return;
            IeObject.StartCoroutine(IeMonoBehaviour.IE_Executing());
        }

        public static void StopFungus()
        {
            MessageMgr messageMgr = SingletonMono<MessageMgr>.GetInstance();
            if (messageMgr != null)
            {
                messageMgr.CancelMessageSendWait();
            }

            FlowchartMgr flowchartMgr = SingletonMono<FlowchartMgr>.GetInstance();
            if (flowchartMgr != null && flowchartMgr.FlowchartIsExecuting != null)
            {
                flowchartMgr.StopNowExecutingFlowchartWithNotDestroy();
            }

            TimeMgr timeMgr = SingletonMono<TimeMgr>.GetInstance();
            if (timeMgr != null)
            {
                timeMgr.ClearAllOptionsAndEvent();
                timeMgr.ResetContinueRegister();
            }

            Flowchart[] allFlowcharts = UnityEngine.Object.FindObjectsByType<Flowchart>(FindObjectsSortMode.None);
            foreach (Flowchart flowchart in allFlowcharts)
            {
                flowchart.StopAllBlocks();
                flowchart.StopAllCoroutines();
                flowchart.enabled = false;

                var blocks = flowchart.GetComponents<Block>();
                foreach (var block in blocks)
                {
                    System.Reflection.FieldInfo stateField = typeof(Block).GetField("executionState", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    if (stateField != null)
                    {
                        stateField.SetValue(block, ExecutionState.Idle);
                    }
                    System.Reflection.FieldInfo activeCommandField = typeof(Block).GetField("activeCommand", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    if (activeCommandField != null)
                    {
                        activeCommandField.SetValue(block, null);
                    }
                    System.Reflection.FieldInfo jumpField = typeof(Block).GetField("jumpToCommandIndex", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    if (jumpField != null)
                    {
                        jumpField.SetValue(block, -1);
                    }

                    foreach (var command in block.CommandList)
                    {
                        command.IsExecuting = false;
                        System.Reflection.MethodInfo onStopMethod = command.GetType().GetMethod("OnStopExecuting", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
                        if (onStopMethod != null)
                        {
                            onStopMethod.Invoke(command, null);
                        }
                    }
                }

                var eventHandlers = flowchart.GetComponents<Fungus.EventHandler>();
                foreach (var handler in eventHandlers)
                {
                    handler.enabled = false;
                }
            }

            SayDialog[] allSayDialogs = UnityEngine.Object.FindObjectsByType<SayDialog>(FindObjectsSortMode.None);
            foreach (SayDialog dialog in allSayDialogs)
            {
                dialog.Stop();
                dialog.Clear();
                dialog.StopAllCoroutines();

                Writer writer = dialog.GetComponent<Writer>();
                if (writer != null)
                {
                    writer.Stop();
                    writer.StopAllCoroutines();
                    System.Reflection.FieldInfo isWritingField = typeof(Writer).GetField("isWriting", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    if (isWritingField != null)
                    {
                        isWritingField.SetValue(writer, false);
                    }
                    System.Reflection.FieldInfo isWaitingField = typeof(Writer).GetField("isWaitingForInput", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    if (isWaitingField != null)
                    {
                        isWaitingField.SetValue(writer, false);
                    }
                    System.Reflection.FieldInfo exitFlagField = typeof(Writer).GetField("exitFlag", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    if (exitFlagField != null)
                    {
                        exitFlagField.SetValue(writer, true);
                    }
                    System.Reflection.FieldInfo inputFlagField = typeof(Writer).GetField("inputFlag", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    if (inputFlagField != null)
                    {
                        inputFlagField.SetValue(writer, true);
                    }
                }

                WriterAudio writerAudio = dialog.GetComponent<WriterAudio>();
                if (writerAudio != null)
                {
                    System.Reflection.MethodInfo stopMethod = typeof(WriterAudio).GetMethod("Stop", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    if (stopMethod != null)
                    {
                        stopMethod.Invoke(writerAudio, null);
                    }
                }

                DialogInput dialogInput = dialog.GetComponent<DialogInput>();
                if (dialogInput != null)
                {
                    dialogInput.enabled = false;
                }

                dialog.gameObject.SetActive(false);
            }

            SayDialog.ActiveSayDialog = null;

            MenuDialog[] allMenuDialogs = UnityEngine.Object.FindObjectsByType<MenuDialog>(FindObjectsSortMode.None);
            foreach (MenuDialog dialog in allMenuDialogs)
            {
                dialog.Clear();
                dialog.StopAllCoroutines();

                DialogInput dialogInput = dialog.GetComponent<DialogInput>();
                if (dialogInput != null)
                {
                    dialogInput.enabled = false;
                }

                dialog.gameObject.SetActive(false);
            }

            MenuDialog.ActiveMenuDialog = null;

            DialogInput[] allDialogInputs = UnityEngine.Object.FindObjectsByType<DialogInput>(FindObjectsSortMode.None);
            foreach (DialogInput input in allDialogInputs)
            {
                input.enabled = false;
            }

            Stage[] allStages = UnityEngine.Object.FindObjectsByType<Stage>(FindObjectsSortMode.None);
            foreach (Stage stage in allStages)
            {
                stage.enabled = false;
            }

            Character[] allCharacters = UnityEngine.Object.FindObjectsByType<Character>(FindObjectsSortMode.None);
            foreach (Character character in allCharacters)
            {
                character.enabled = false;
            }

            SayDialog.StopPortraitTweens();

            var allCommands = UnityEngine.Object.FindObjectsByType<Fungus.Command>(FindObjectsSortMode.None);
            foreach (var command in allCommands)
            {
                command.IsExecuting = false;
            }

            var allMessageReceived = UnityEngine.Object.FindObjectsByType<MessageReceived>(FindObjectsSortMode.None);
            foreach (var msg in allMessageReceived)
            {
                msg.enabled = false;
            }

            MainUI mainUI = SingletonMono<MainUI>.GetInstance();
            if (mainUI != null && mainUI.PlayerChoiceWindow != null)
            {
                mainUI.PlayerChoiceWindow.Clear();
            }

            //强拉控制权失败了qwq
            //var fMgr = FlowchartMgr.GetInstance();
            //try
            //{
            //    fMgr.ExecuteFlowChart("1-1-1", "去修飞船");
            //}
            //catch { }

            var fflowchart = SingletonMono<FlowchartMgr>.GetInstance()?.FlowchartIsExecuting;
            if(fflowchart != null)
            {
                try
                {
                    fflowchart.StopAllBlocks();
                    Flowchart newFlowchart = ResMgr.Load<GameObject>(ResourcesPathConfig.FlowchartPathPrefix + "NewFlowchart").GetComponent<Flowchart>();
                    newFlowchart.ExecuteBlock(new Block());
                }
                catch { }
            }
        }

        static bool SkipKeyPressed => 
            Input.GetKeyDown(KeyCode.LeftShift) || 
            Input.GetKeyDown(KeyCode.RightAlt);

        static MonoBehaviour IeObject = new GameObject("IeExecutor").AddComponent<IeMonoBehaviour>();
        protected class IeMonoBehaviour : MonoBehaviour 
        {
            public static IEnumerator IE_Executing()
            {
                for (; ; )
                {
                NEXT:
                    yield return null;
                    if (CurrentNode == null)
                        goto NEXT;

                    QLog.Info("开始执行模组流程，正在初始化……");

                    StopFungus();

                    yield return IeObject.StartCoroutine(IE_Executing_PerStoryLine());
                }
            }

            public static IEnumerator IE_Executing_PerStoryLine()
            {
                ExecutingStoryLine = true;
                yield return new WaitForSeconds(1f);
                StopFungus();
                yield return null;
                yield return new WaitForSeconds(1.5f);
                StopFungus();
                yield return null;
                for (; ; )
                {
                    yield return null;
                    StopFungus();
                    yield return null;

                    TreeNode node = CurrentNode;
                    QLog.Log("执行类型为" + node.Type + "的节点，ID：" + node.Id, LogLevel.Info);

                    void setNextNode(int index = 0)
                    {
                        if (index < 0 || index >= node.Children.Count)
                            return;
                        CurrentNode = node.Children[index];
                    }
                    void setNextNodeExactly(TreeNode _node)
                    {
                        if (!node.Children.Contains(_node))
                            throw new System.MissingMemberException();
                        CurrentNode = _node;
                    }

                    if (node.Type == NodeType.AliyaMessage)
                    {
                        AliyaMessageData data = node.Data as AliyaMessageData;
                        if (data == null)
                            goto ERROR;
                        string processedText = VariableManager.ReplaceVariablesInText(data.Text);
                        ForcedMsgSender.AsyncSendText(processedText, EMessageSource.Aliya);

                        MainUI mui = SingletonMono<MainUI>.GetInstance();
                        mui.TogglePointsAni(true);

                        float needWaitTime = DesignerFormula.GetMessageTypeWait(processedText.Length);
                        for (float i = 0; i < needWaitTime; i += Time.deltaTime)
                        {
                            yield return null;
                            if (SkipKeyPressed)
                                break;
                        }

                        mui.TogglePointsAni(false);

                        setNextNode();
                    }
                    else if (node.Type == NodeType.SetHeartRate)
                    {
                        SetHeartRateData data = node.Data as SetHeartRateData;
                        if (data == null)
                            goto ERROR;
                        SingletonMono<PlayerResMgr>.GetInstance().SetHeartRateBase(data.BaseHeartRate);
                        setNextNode();
                    }
                    else if (node.Type == NodeType.ChangeBGM)
                    {
                        ChangeBGMData data = node.Data as ChangeBGMData;
                        if (data == null)
                            goto ERROR;
                        MusicController.ChangeBGMusic(data.BgmName);
                        setNextNode();
                    }
                    else if (node.Type == NodeType.PlayerChoice)
                    {
                        PlayerChoiceData data = node.Data as PlayerChoiceData;
                        if (data == null)
                            goto ERROR;

                        MainUI uiMgr = SingletonMono<MainUI>.GetInstance();
                        MessageMgr msgMgr = SingletonMono<MessageMgr>.GetInstance();
                        bool choiceMade = false;
                        bool isTimeout = false;
                        int selectedIndex = -1;
                        string selectedText = "";

                        if (uiMgr.PlayerChoiceWindow == null)
                        {
                            QLog.Error("PlayerChoiceWindow is null! Cannot show choices.");
                            setNextNode();
                            continue;
                        }

                        yield return new WaitForSeconds(0.2f);

                        if (data.TimeoutTime > 0 && !string.IsNullOrEmpty(data.TimeoutTarget))
                        {
                            DateTime deadline = StoryLineDataSaving.NodeTime.AddSeconds(data.TimeoutTime);
                            if (DateTime.Now >= deadline)
                            {
                                isTimeout = true;
                                goto CHECK_TIMEOUT;
                            }
                        }

                        for (int i = 0; i < data.ChoiceText.Count; i++)
                        {
                            string condition = (i < data.ChoiceCondition.Count) ? data.ChoiceCondition[i] : null;
                            if (!string.IsNullOrEmpty(condition))
                            {
                                bool evalResult = ConditionEvaluator.Evaluate(condition);
                                if (!evalResult)
                                    continue;
                            }

                            int index = i;
                            string displayText = VariableManager.ReplaceVariablesInText(data.ChoiceText[i]);
                            try
                            {
                                msgMgr.OfferChoice(displayText, null, displayText, null, null, null);
                            }
                            catch (Exception ex)
                            {
                                QLog.Error("OfferChoice failed for: " + data.ChoiceText[i] + ", error: " + ex.Message);
                                continue;
                            }

                            if (uiMgr.PlayerChoiceWindow.childCount > 0)
                            {
                                VisualElement lastChild = uiMgr.PlayerChoiceWindow.ElementAt(uiMgr.PlayerChoiceWindow.childCount - 1);
                                Button lastButton = lastChild as Button;
                                if (lastButton == null)
                                {
                                    lastButton = lastChild.Q<Button>();
                                }
                                if (lastButton != null)
                                {
                                    lastButton.clicked += () =>
                                    {
                                        if (!choiceMade)
                                        {
                                            choiceMade = true;
                                            selectedIndex = index;
                                            selectedText = displayText;
                                        }
                                    };
                                }
                                else
                                {
                                    QLog.Error("Last child is not a Button and no Button found in children");
                                }
                            }
                        }

                        if (data.TimeoutTime > 0 && !string.IsNullOrEmpty(data.TimeoutTarget))
                        {
                            DateTime deadline = StoryLineDataSaving.NodeTime.AddSeconds(data.TimeoutTime);
                            bool skipPressedDuringWait = false;
                            while (!choiceMade && DateTime.Now < deadline && !skipPressedDuringWait)
                            {
                                yield return null;
                                if (SkipKeyPressed)
                                    skipPressedDuringWait = true;
                            }

                            if (!choiceMade || skipPressedDuringWait)
                            {
                                isTimeout = true;
                            }
                        }
                        else
                        {
                            yield return new WaitUntil(() => choiceMade);
                        }

                    CHECK_TIMEOUT:
                        uiMgr.PlayerChoiceWindow.Clear();

                        if (isTimeout)
                        {
                            TreeNode timeoutTargetNode = StoryLineTree.Find(data.TimeoutTarget);
                            if (timeoutTargetNode != null)
                            {
                                CurrentNode = timeoutTargetNode;
                                QLog.Log("选择超时，跳转至节点 " + data.TimeoutTarget, LogLevel.Info);
                            }
                            else
                            {
                                QLog.Error("找不到超时目标节点，ID：" + data.TimeoutTarget);
                                setNextNode();
                            }
                        }
                        else
                        {
                            yield return new WaitForSeconds(DesignerFormula.GetMessageTypeWait(selectedText.Length));

                            if (selectedIndex >= 0 && selectedIndex < data.ChoiceTarget.Count)
                            {
                                TreeNode targetNode = StoryLineTree.Find(data.ChoiceTarget[selectedIndex]);
                                if (targetNode != null)
                                {
                                    setNextNodeExactly(targetNode);
                                }
                                else
                                {
                                    QLog.Error("找不到目标节点，ID：" + data.ChoiceTarget[selectedIndex]);
                                    setNextNode();
                                }
                            }
                            else
                            {
                                QLog.Error("选择索引无效：" + selectedIndex);
                                setNextNode();
                            }
                        }
                    }
                    else if (node.Type == NodeType.WriteVariable)
                    {
                        WriteVariableData data = node.Data as WriteVariableData;
                        if (data == null)
                            goto ERROR;

                        foreach (var operation in data.Operations)
                        {
                            object result = VariableManager.EvaluateExpression(operation.OperationExpression);
                            if (result != null)
                            {
                                VariableManager.SetValue(operation.VariableName, result);
                                QLog.Log("变量 " + operation.VariableName + " 已设置为 " + result, LogLevel.Info);
                            }
                            else
                            {
                                QLog.Error("无法计算表达式: " + operation.OperationExpression);
                            }
                        }

                        setNextNode();
                    }
                    else if (node.Type == NodeType.If)
                    {
                        IfData data = node.Data as IfData;
                        if (data == null)
                            goto ERROR;

                        string targetId = null;
                        for (int i = 0; i < data.Conditions.Count; i++)
                        {
                            bool conditionResult = ConditionEvaluator.Evaluate(data.Conditions[i]);
                            if (conditionResult)
                            {
                                if (i < data.Targets.Count)
                                {
                                    targetId = data.Targets[i];
                                }
                                break;
                            }
                        }

                        if (!string.IsNullOrEmpty(targetId))
                        {
                            TreeNode targetNode = StoryLineTree.Find(targetId);
                            if (targetNode != null)
                            {
                                setNextNodeExactly(targetNode);
                                QLog.Log("条件分支跳转至节点 " + targetId, LogLevel.Info);
                            }
                            else
                            {
                                QLog.Error("找不到目标节点，ID：" + targetId);
                                setNextNode();
                            }
                        }
                        else
                        {
                            QLog.Error("没有条件匹配，且没有默认目标");
                            setNextNode();
                        }
                    }
                    else if (node.Type == NodeType.WaitTime)
                    {
                        WaitTimeData data = node.Data as WaitTimeData;
                        if (data == null)
                            goto ERROR;
                        DateTime startTime = StoryLineDataSaving.NodeTime;
                        DateTime endTime = startTime.AddSeconds(data.Time);
                        var uiMgr = SingletonMono<MainUI>.GetInstance();
                        uiMgr.ToggleTimerAni(true);
                        for (; ; )
                        {
                            yield return null;
                            if (DateTime.Now > endTime || SkipKeyPressed)
                                break;
                        }
                        uiMgr.ToggleTimerAni(false);

                        setNextNode();
                    }
                    else
                    {
                        goto ERROR;
                    }

                    StoryLineDataSaving.Save();

                    if (CurrentNode == null)
                        break;
                    if (node.Children.Count <= 0)
                        break;

                    continue;
                ERROR:
                    QLog.Error("执行当前节点出现问题，当前节点ID:" + node.Id + "，当前节点类型:" + node.Type);
                    yield return new WaitForSeconds(0.5f);
                    setNextNode();
                    continue;
                }
                ExecutingStoryLine = false;
            }
        }

        public static void RestartIE()
        {
            GameLinker.Instance.StartCoroutine(IE_RestartIE());
        }
        static IEnumerator IE_RestartIE()
        {
            UnityEngine.Object.Destroy(IeObject.gameObject);
            yield return null;
            IeObject = new GameObject("IeExecutor").AddComponent<IeMonoBehaviour>();
            yield return null;
            yield return null;
            IeObject.StartCoroutine(IeMonoBehaviour.IE_Executing());
            ExecutingStoryLine = false;
        }

        public static bool ExecutingStoryLine { get; private set; } = false;
    }
}