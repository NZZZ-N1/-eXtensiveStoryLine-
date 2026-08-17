using EasySaving;
using OverallTK.Generic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eXtensiveStoryLine
{
    public class MessageRecordTemp
    {
        public string msg;
        public EMessageSource source;

        public MessageRecordTemp() { }

        public MessageRecordTemp(string msg, EMessageSource source)
        {
            this.msg = msg;
            this.source = source;
        }
    }

    public static class MessageRecorder
    {
        const string FILENAME = "msgRcd";
        const string KEY = "value";

        /// <summary>
        /// 保存聊天记录
        /// </summary>
        public static void Save()
        {
            MessageMgr messageMgr = SingletonMono<MessageMgr>.GetInstance();
            MessageRecord record = messageMgr.AllMessageRecord;
            IReadOnlyList<MessageData> allMessages = record.Messages;
            LinkedList<MessageRecordTemp> list = new LinkedList<MessageRecordTemp>();

            foreach (MessageData i in allMessages)
            {
                if (i.messageType == EMessageType.Image)
                    continue;
                MessageRecordTemp t = new MessageRecordTemp(i.text, i.messageSource);
                list.AddLast(t);
            }

            MessageRecordTemp[] arr = list.ToArray();
            SavingPack pack = new SavingPack();
            pack.Add(KEY, arr);
            DataSaving.Save(pack, FILENAME);

            QLog.Info("聊天记录保存完成");
        }

        /// <summary>
        /// 输出聊天记录
        /// </summary>
        public static void Dump()
        {
            SavingPack pack = DataSaving.Load(FILENAME, true);
            if (pack == null)
                return;
            MessageRecordTemp[] arr = pack.TryGetValue(KEY, new MessageRecordTemp[0]);
            foreach (var i in arr)
            {
                ForcedMsgSender.AsyncSendText(i.msg, i.source);
            }

            QLog.Info("聊天记录输出");
        }

        /// <summary>
        /// 清空记录
        /// </summary>
        public static void Clear()
        {
            DataSaving.Delete(FILENAME);
        }
    }
}