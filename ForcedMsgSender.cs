using Fungus;
using OverallTK.Generic;
using System;
using UnityEngine;

namespace eXtensiveStoryLine
{
    public static class ForcedMsgSender
    {
        static MessageMgr msgMgr => SingletonMono<MessageMgr>.GetInstance();

        public static async void AsyncSendText(string msg, EMessageSource messageSource = EMessageSource.Aliya)
        {
            MessageData textMessage = new MessageData
            {
                messageType = EMessageType.Text,
                text = msg,
                messageSource = messageSource,
                sendTime = DateTime.Now,
            };

            await msgMgr.OrderSendMessage(textMessage, autoScrollToEnd: true, isNewMsg: true, autoSave: true);
        }
    }
}