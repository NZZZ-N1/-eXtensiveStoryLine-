using EasySaving;
using eXtensiveStoryLine.ESL;
using System;
using System.Collections.Generic;
using System.Linq;

namespace eXtensiveStoryLine.EslExecutor
{
    public static class StoryLineDataSaving
    {
        static TreeNode CurrentNode => StoryLineExecutor.CurrentNode;

        /// <summary>
        /// 上次节点保存时的时间
        /// </summary>
        public static DateTime NodeTime { get; private set; } =  DateTime.Now;

        const string FILENAME = "StoryLineSavedData";
        const string KEY_NODE = "#||#NodeID";
        const string KEY_TIME = "#||#Time";
        const string KEY_STORY_NAME = "#||#StoryName";

        public static void Save()
        {
            if (CurrentNode == null)
            {
                QLog.Warning("尝试在没有指定节点的情况下保存！");
                return;
            }

            SavingPack pack = new SavingPack();

            //节点ID
            pack.Add(KEY_NODE, CurrentNode.Id);

            //变量
            (string, object)[] arr = VariableManager.GetAllVariables();
            foreach (var (id, value) in arr)
                pack.Add(id, value);

            //保存时间
            DateTime now = DateTime.Now;
            string timeStr = now.ToString("yyyy-MM-dd HH:mm:ss");
            pack.Add(KEY_TIME, timeStr);
            NodeTime = now;

            //聊天记录
            MessageRecorder.Save();

            //故事线名称
            pack.Add(KEY_STORY_NAME, StoryLineTree.storyTree.Metadata.Author + "/" + StoryLineTree.storyTree.Metadata.Name);

            DataSaving.Save(pack, FILENAME);
        }

        public static bool Load()
        {
            SavingPack pack = DataSaving.Load(FILENAME, true);
            if (pack == null) 
            {
                //QLog.Error("尝试读取不存在的存档数据！");
                return false;
            }

            bool isAnotherStory = 
                (
                pack.TryGetValue<string>(KEY_STORY_NAME, null) 
                != 
                (StoryLineTree.storyTree.Metadata.Author + "/" + StoryLineTree.storyTree.Metadata.Name)
                );

            //节点
            string id = pack.TryGetValue(KEY_NODE, "1");

            //变量
            LinkedList<(string, object)> list = new LinkedList<(string, object)>();
            foreach (var key in pack.Dic.Keys)
            {
                if (key == KEY_NODE || key == KEY_TIME)
                    continue;
                object value = pack.Dic[key];
                list.AddLast((key, value));
            }
            if (!isAnotherStory)
                VariableManager.SetAllVariables(list.ToArray());

            //保存时间
            string timeStr = pack.TryGetValue(KEY_TIME, (string)null);
            DateTime savedTime = DateTime.ParseExact(timeStr, "yyyy-MM-dd HH:mm:ss", null);
            NodeTime = savedTime;

            //聊天记录
            MessageRecorder.Clear();
            MessageRecorder.Dump();

            StoryLineExecutor.StartExecutingAt(id);
            return true;
        }

        public static void Delete()
        {
            DataSaving.Delete(FILENAME);
        }
    }
}