using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace ExlStoryLineEditor.Views
{
    /// <summary>
    /// 简单的模态提示对话框，替代项目未引用的 MessageBox 包。
    /// </summary>
    public class SimpleMessageDialog : Window
    {
        public SimpleMessageDialog(string title, string message)
        {
            Title = title;
            Width = 360;
            Height = 160;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            var panel = new StackPanel
            {
                Margin = new Thickness(16),
                Spacing = 16
            };

            var txt = new TextBlock
            {
                Text = message,
                TextWrapping = Avalonia.Media.TextWrapping.Wrap
            };

            var okBtn = new Button
            {
                Content = "确定",
                HorizontalAlignment = HorizontalAlignment.Right,
                MinWidth = 80,
                Padding = new Thickness(12, 6)
            };
            okBtn.Click += (_, _) => Close();

            panel.Children.Add(txt);
            panel.Children.Add(okBtn);
            Content = panel;
        }
    }
}
