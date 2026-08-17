using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace ExlStoryLineEditor.Controls
{
    /// <summary>
    /// 可平移缩放画布容器：
    /// - 滚轮缩放（中心以鼠标位置为锚点）
    /// - 中键拖拽平移
    /// - 通过 DependencyProperty 暴露 Zoom、OffsetX、OffsetY 供 VM 绑定
    /// </summary>
    public class ZoomableCanvas : ContentControl
    {
        public static readonly StyledProperty<double> ZoomProperty =
            AvaloniaProperty.Register<ZoomableCanvas, double>(nameof(Zoom), 1.0, false,
                Avalonia.Data.BindingMode.TwoWay);

        public static readonly StyledProperty<double> OffsetXProperty =
            AvaloniaProperty.Register<ZoomableCanvas, double>(nameof(OffsetX), 0.0, false,
                Avalonia.Data.BindingMode.TwoWay);

        public static readonly StyledProperty<double> OffsetYProperty =
            AvaloniaProperty.Register<ZoomableCanvas, double>(nameof(OffsetY), 0.0, false,
                Avalonia.Data.BindingMode.TwoWay);

        public double Zoom
        {
            get => GetValue(ZoomProperty);
            set => SetValue(ZoomProperty, value);
        }
        public double OffsetX
        {
            get => GetValue(OffsetXProperty);
            set => SetValue(OffsetXProperty, value);
        }
        public double OffsetY
        {
            get => GetValue(OffsetYProperty);
            set => SetValue(OffsetYProperty, value);
        }

        private bool _isPanning;
        private Point _panStart;
        private Point _originOffset;
        private bool _batchUpdate;

        static ZoomableCanvas()
        {
            ClipToBoundsProperty.OverrideDefaultValue<ZoomableCanvas>(true);
            BackgroundProperty.OverrideDefaultValue<ZoomableCanvas>(new SolidColorBrush(Color.FromRgb(40, 42, 54)));
        }

        public ZoomableCanvas()
        {
            LayoutUpdated += (_, __) => UpdateTransform();
            PropertyChanged += (s, e) =>
            {
                if (!_batchUpdate &&
                    (e.Property == ZoomProperty || e.Property == OffsetXProperty || e.Property == OffsetYProperty))
                    UpdateTransform();
            };
        }

        private void UpdateTransform()
        {
            if (Content is Visual visual)
            {
                // 矩阵: screen = canvas * Zoom + Offset
                // M = Scale * Translate (Avalonia 中 A*B 表示先 A 后 B)
                visual.RenderTransformOrigin = new RelativePoint(0, 0, RelativeUnit.Absolute);
                visual.RenderTransform = new MatrixTransform(
                    new Matrix(Zoom, 0, 0, Zoom, OffsetX, OffsetY));
            }
        }

        // ---------- 辅助坐标转换 ----------
        /// <summary>将屏幕（控件）坐标转换为画布（内部内容）坐标</summary>
        public Point ControlToCanvas(Point controlPoint)
        {
            if (Content is Visual visual)
            {
                // 画布原点(0,0)在控件坐标系中的位置 O（同时包含布局偏移 L 与当前 Offset）
                var originInControl = visual.TranslatePoint(new Point(0, 0), this);
                if (originInControl.HasValue)
                {
                    // C = (mouseControl - O) / Zoom
                    return new Point(
                        (controlPoint.X - originInControl.Value.X) / Zoom,
                        (controlPoint.Y - originInControl.Value.Y) / Zoom);
                }
            }
            // 回退：内容不可用时按无偏移计算
            return new Point(
                (controlPoint.X - OffsetX) / Zoom,
                (controlPoint.Y - OffsetY) / Zoom);
        }

        protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
        {
            base.OnPointerWheelChanged(e);
            if (Content is not Visual visual) { e.Handled = true; return; }

            // 鼠标在控件坐标系中的位置（稳定，不受 RenderTransform 影响）
            var mouseControl = e.GetPosition(this);

            // 画布原点(0,0)在控件坐标系中的位置 O = L + oldOffset
            // （TranslatePoint 会自动叠加 ContentPresenter 带来的布局偏移 L 与当前 Offset）
            var originInControl = visual.TranslatePoint(new Point(0, 0), this);
            if (!originInControl.HasValue) { e.Handled = true; return; }
            double ox = originInControl.Value.X;
            double oy = originInControl.Value.Y;

            // 根据滚轮方向确定缩放因子
            double delta = e.Delta.Y;
            if (delta == 0) { e.Handled = true; return; }

            double oldZoom = Zoom;
            double oldOffsetX = OffsetX;
            double oldOffsetY = OffsetY;

            // 使用delta的绝对值来调整缩放幅度，使缩放更平滑
            double factor = delta > 0 ? (1.0 + Math.Min(Math.Abs(delta), 1.0) * 0.15) : 1.0 / (1.0 + Math.Min(Math.Abs(delta), 1.0) * 0.15);
            double newZoom = Math.Clamp(oldZoom * factor, 0.2, 4.0);
            if (newZoom == oldZoom) { e.Handled = true; return; }

            double actualFactor = newZoom / oldZoom;

            // —— 以鼠标为锚点缩放 ——
            // 1) 记录缩放前鼠标指向的画布坐标点 C：
            //    鼠标在控件中为 M，画布原点在控件中为 O，则
            //      M = O + C * oldZoom  =>  C = (M - O) / oldZoom
            // 2) 缩放后希望同一个画布点 C 仍落在鼠标 M 下方（M、L 均不变）：
            //      M = O_new + C * newZoom
            //      O_new = L + newOffset
            //      又 O = L + oldOffset => L = O - oldOffset
            //      => newOffset = O_new - L = (M - C*newZoom) - (O - oldOffset)
            //                   = oldOffset + (M - O) - (M - O)*actualFactor
            //                   = oldOffset + (M - O) * (1 - actualFactor)
            double newOffsetX = oldOffsetX + (mouseControl.X - ox) * (1.0 - actualFactor);
            double newOffsetY = oldOffsetY + (mouseControl.Y - oy) * (1.0 - actualFactor);

            // 批量更新：避免中间态触发 UpdateTransform 导致渲染错位
            _batchUpdate = true;
            try
            {
                OffsetX = newOffsetX;
                OffsetY = newOffsetY;
                Zoom = newZoom;
            }
            finally
            {
                _batchUpdate = false;
            }
            UpdateTransform();
            e.Handled = true;
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            var p = e.GetCurrentPoint(this);
            if (p.Properties.IsMiddleButtonPressed ||
                (p.Properties.IsRightButtonPressed))
            {
                _isPanning = true;
                _panStart = p.Position;
                _originOffset = new Point(OffsetX, OffsetY);
                e.Handled = true;
            }
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            if (_isPanning)
            {
                var p = e.GetPosition(this);
                var delta = p - _panStart;
                OffsetX = _originOffset.X + delta.X;
                OffsetY = _originOffset.Y + delta.Y;
                e.Handled = true;
            }
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            _isPanning = false;
        }
    }
}
