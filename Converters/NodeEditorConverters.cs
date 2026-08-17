using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using ExlStoryLineEditor.ESL;

namespace ExlStoryLineEditor.Converters
{
    /// <summary>根据 NodeType 返回对应背景色 Brush</summary>
    public class NodeTypeBrushConverter : IValueConverter
    {
        public static readonly NodeTypeBrushConverter Instance = new();

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is NodeType t)
            {
                var c = t switch
                {
                    NodeType.PlayerChoice => Color.FromRgb(0xA3, 0x4B, 0xBE),   // 紫
                    NodeType.AliyaMessage => Color.FromRgb(0x1D, 0x7F, 0xDE),   // 蓝
                    NodeType.WriteVariable => Color.FromRgb(0x33, 0x99, 0x66),  // 绿
                    NodeType.If => Color.FromRgb(0xD1, 0x7A, 0x17),             // 橙
                    NodeType.SetHeartRate => Color.FromRgb(0xC1, 0x3A, 0x53),   // 红
                    NodeType.ChangeBGM => Color.FromRgb(0x5E, 0x68, 0xC9),      // 靛
                    NodeType.WaitTime => Color.FromRgb(0x44, 0x66, 0x55),       // 暗绿
                    _ => Color.FromRgb(0x55, 0x55, 0x55)
                };
                return new SolidColorBrush(c);
            }
            return new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55));
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }

    /// <summary>IsSelected 为 true → 黄色边框，否则透明</summary>
    public class BoolToBorderConverter : IValueConverter
    {
        public static readonly BoolToBorderConverter Instance = new();

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is bool sel)
                return sel
                    ? new SolidColorBrush(Color.FromRgb(0xFF, 0xCF, 0x42))
                    : new SolidColorBrush(Colors.Transparent);
            return new SolidColorBrush(Colors.Transparent);
        }
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }

    // ---------- 节点类型 → 可见性 ----------
    public class AliyaVisibleConverter : IValueConverter
    {
        public static readonly AliyaVisibleConverter Instance = new();
        public object Convert(object? v, Type t, object? p, CultureInfo c)
            => v is NodeType nt && nt == NodeType.AliyaMessage;
        public object ConvertBack(object? v, Type t, object? p, CultureInfo c)
            => throw new NotSupportedException();
    }
    public class HeartVisibleConverter : IValueConverter
    {
        public static readonly HeartVisibleConverter Instance = new();
        public object Convert(object? v, Type t, object? p, CultureInfo c)
            => v is NodeType nt && nt == NodeType.SetHeartRate;
        public object ConvertBack(object? v, Type t, object? p, CultureInfo c)
            => throw new NotSupportedException();
    }
    public class BgmVisibleConverter : IValueConverter
    {
        public static readonly BgmVisibleConverter Instance = new();
        public object Convert(object? v, Type t, object? p, CultureInfo c)
            => v is NodeType nt && nt == NodeType.ChangeBGM;
        public object ConvertBack(object? v, Type t, object? p, CultureInfo c)
            => throw new NotSupportedException();
    }
    public class WaitVisibleConverter : IValueConverter
    {
        public static readonly WaitVisibleConverter Instance = new();
        public object Convert(object? v, Type t, object? p, CultureInfo c)
            => v is NodeType nt && nt == NodeType.WaitTime;
        public object ConvertBack(object? v, Type t, object? p, CultureInfo c)
            => throw new NotSupportedException();
    }
    public class WriteVarVisibleConverter : IValueConverter
    {
        public static readonly WriteVarVisibleConverter Instance = new();
        public object Convert(object? v, Type t, object? p, CultureInfo c)
            => v is NodeType nt && nt == NodeType.WriteVariable;
        public object ConvertBack(object? v, Type t, object? p, CultureInfo c)
            => throw new NotSupportedException();
    }
    public class ChoiceVisibleConverter : IValueConverter
    {
        public static readonly ChoiceVisibleConverter Instance = new();
        public object Convert(object? v, Type t, object? p, CultureInfo c)
            => v is NodeType nt && nt == NodeType.PlayerChoice;
        public object ConvertBack(object? v, Type t, object? p, CultureInfo c)
            => throw new NotSupportedException();
    }
    public class IfVisibleConverter : IValueConverter
    {
        public static readonly IfVisibleConverter Instance = new();
        public object Convert(object? v, Type t, object? p, CultureInfo c)
            => v is NodeType nt && nt == NodeType.If;
        public object ConvertBack(object? v, Type t, object? p, CultureInfo c)
            => throw new NotSupportedException();
    }

    /// <summary>选中节点 → ZIndex=10，否则=2，让选中节点浮到最上层</summary>
    public class SelectedZIndexConverter : IValueConverter
    {
        public static readonly SelectedZIndexConverter Instance = new();
        public object Convert(object? v, Type t, object? p, CultureInfo c)
            => v is true ? 10 : 2;
        public object ConvertBack(object? v, Type t, object? p, CultureInfo c)
            => throw new NotSupportedException();
    }
}
