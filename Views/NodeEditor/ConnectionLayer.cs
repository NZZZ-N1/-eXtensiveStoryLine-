using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using ExlStoryLineEditor.ViewModels.NodeEditor;

namespace ExlStoryLineEditor.Views.NodeEditor
{
    /// <summary>
    /// 连接线绘制层：绘制所有贝塞尔曲线 + 临时虚线连线
    /// </summary>
    public class ConnectionLayer : Control
    {
        public static readonly StyledProperty<IEnumerable<ConnectionViewModel>?> ConnectionsProperty =
            AvaloniaProperty.Register<ConnectionLayer, IEnumerable<ConnectionViewModel>?>(nameof(Connections));

        public static readonly StyledProperty<bool> IsDrawingPendingProperty =
            AvaloniaProperty.Register<ConnectionLayer, bool>(nameof(IsDrawingPending));

        public static readonly StyledProperty<Point> PendingStartProperty =
            AvaloniaProperty.Register<ConnectionLayer, Point>(nameof(PendingStart));

        public static readonly StyledProperty<Point> PendingEndProperty =
            AvaloniaProperty.Register<ConnectionLayer, Point>(nameof(PendingEnd));

        private INotifyCollectionChanged? _previousCollectionNotifier;

        public IEnumerable<ConnectionViewModel>? Connections
        {
            get => GetValue(ConnectionsProperty);
            set => SetValue(ConnectionsProperty, value);
        }
        public bool IsDrawingPending
        {
            get => GetValue(IsDrawingPendingProperty);
            set => SetValue(IsDrawingPendingProperty, value);
        }
        public Point PendingStart
        {
            get => GetValue(PendingStartProperty);
            set => SetValue(PendingStartProperty, value);
        }
        public Point PendingEnd
        {
            get => GetValue(PendingEndProperty);
            set => SetValue(PendingEndProperty, value);
        }

        static ConnectionLayer()
        {
            AffectsRender<ConnectionLayer>(
                ConnectionsProperty,
                IsDrawingPendingProperty,
                PendingStartProperty,
                PendingEndProperty);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == ConnectionsProperty)
            {
                // 解绑旧集合的变化通知
                if (_previousCollectionNotifier != null)
                {
                    _previousCollectionNotifier.CollectionChanged -= OnConnectionsCollectionChanged;
                    _previousCollectionNotifier = null;
                }
                // 绑定新集合的变化通知（如果实现了 INotifyCollectionChanged）
                if (change.NewValue is INotifyCollectionChanged notifier)
                {
                    _previousCollectionNotifier = notifier;
                    notifier.CollectionChanged += OnConnectionsCollectionChanged;
                }
            }
        }

        private void OnConnectionsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            // 连线集合增删项 / 清空时，立即重绘（AffectsRender 只在属性引用替换时触发）
            InvalidateVisual();
        }

        public override void Render(DrawingContext context)
        {
            base.Render(context);
            if (Connections != null)
            {
                var stroke = new Pen(new SolidColorBrush(Color.FromRgb(0x62, 0xA4, 0xFF)), 3d)
                {
                    LineCap = PenLineCap.Round
                };
                foreach (var conn in Connections)
                {
                    var a = conn.Source?.Position ?? default;
                    var b = conn.Target?.Position ?? default;
                    if (a == default || b == default) continue;
                    DrawBezier(context, stroke, a, b);
                }
            }
            if (IsDrawingPending && PendingStart != default)
            {
                var stroke = new Pen(new SolidColorBrush(Color.FromRgb(0xFF, 0xCF, 0x42)), 3d)
                {
                    DashStyle = new DashStyle(new double[] { 6, 4 }, 0),
                    LineCap = PenLineCap.Round
                };
                DrawBezier(context, stroke, PendingStart, PendingEnd);
            }
        }

        private static void DrawBezier(DrawingContext ctx, Pen pen, Point start, Point end)
        {
            var dx = Math.Max(40, Math.Abs(end.X - start.X) * 0.5);
            var p1 = new Point(start.X + dx, start.Y);
            var p2 = new Point(end.X - dx, end.Y);
            var geometry = new StreamGeometry();
            using (var writer = geometry.Open())
            {
                writer.BeginFigure(start, false);
                writer.CubicBezierTo(p1, p2, end);
                writer.EndFigure(false);
            }
            ctx.DrawGeometry(null, pen, geometry);
        }
    }
}
