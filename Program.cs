using Avalonia;
using Avalonia.ReactiveUI;
using System;
using System.Diagnostics;

namespace ExlStoryLineEditor
{
    internal sealed class Program
    {
        // Initialization code. Don't use any Avalonia, third-party APIs or any
        // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
        // yet and stuff might break.
        [STAThread]
        public static void Main(string[] args)
        {
            ClearImmediateWindow();
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        /// <summary>
        /// 程序启动时清空即时窗口的内容。
        /// 说明：VS 即时窗口无法由应用程序代码直接清空（>cls 是 VS 内部命令），
        /// 此处通过输出一个醒目的分隔横幅来标识新会话开始，便于区分每次运行的输出。
        /// 若需真正清空，可在即时窗口中手动输入 >cls。
        /// </summary>
        private static void ClearImmediateWindow()
        {
            // 输出若干空行将旧内容推出可视区域，再打印会话分隔横幅
            for (int i = 0; i < 60; i++)
                Debug.WriteLine(string.Empty);
            Debug.WriteLine("================================================================");
            Debug.WriteLine($" ExlStoryLineEditor 会话开始 @ {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}");
            Debug.WriteLine("================================================================");
        }

        // Avalonia configuration, don't remove; also used by visual designer.
        public static AppBuilder BuildAvaloniaApp()
            => AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .WithInterFont()
                .LogToTrace()
                .UseReactiveUI();
    }
}
