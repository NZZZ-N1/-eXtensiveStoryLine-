using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ExlStoryLineEditor.Extensions;
using ExlStoryLineEditor.ViewModels.NodeEditor;

namespace ExlStoryLineEditor.Views.NodeEditor
{
    /// <summary>
    /// 单节点可视化视图，包含：标题栏（拖拽）、输入端口、输出端口、类型专属属性编辑器
    /// 【注意】NodeView 现在直接作为 InnerCanvas 的子元素（而非 ItemsControl 的 DataTemplate 内容），
    /// 因此可以直接对 self 设置 Canvas.Left/Top，无需再查找 ContentPresenter。
    /// </summary>
    public partial class NodeView : UserControl
    {
        public static readonly StyledProperty<NodeViewModel?> NodeProperty =
            AvaloniaProperty.Register<NodeView, NodeViewModel?>(nameof(Node));

        public NodeViewModel? Node
        {
            get => GetValue(NodeProperty);
            set => SetValue(NodeProperty, value);
        }

        private Point _dragStartMouse;
        private Point _dragStartLoc;
        private bool _isDragging;

        public NodeView()
        {
            InitializeComponent();
            PropertyChanged += OnPropChanged;
        }

        private void OnPropChanged(object? s, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == NodeProperty)
            {
                DataContext = Node;
                if (Node != null)
                {
                    // 监听 Node 属性变化，更新容器位置
                    Node.PropertyChanged -= Node_PropertyChanged;
                    Node.PropertyChanged += Node_PropertyChanged;
                    Dispatcher.UIThread.Post(UpdateContainerLayout, DispatcherPriority.Loaded);
                }
            }
        }

        /// <summary>
        /// Node 的 Location / IsSelected 变化时，直接在 NodeView 自身设置 Canvas.Left / Top / ZIndex
        /// （因为 NodeView 现在是 InnerCanvas 的直接子元素）
        /// </summary>
        private void Node_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(NodeViewModel.Location) ||
                e.PropertyName == nameof(NodeViewModel.IsSelected))
            {
                UpdateContainerLayout();
            }
        }

        /// <summary>直接设置自身的 Canvas 附加属性（NodeView 是 Canvas 直接子元素）</summary>
        private void UpdateContainerLayout()
        {
            if (Node == null) return;
            Canvas.SetLeft(this, Node.Location.X);
            Canvas.SetTop(this, Node.Location.Y);
            this.SetValue(Visual.ZIndexProperty, Node.IsSelected ? 10 : 2);
        }

        // ================ 标题栏拖拽 ================
        protected override void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);
            // Loaded 时 NodeView 已进入视觉树，立即更新 Canvas 位置（覆盖 Dispatcher.Post 的兜底）
            UpdateContainerLayout();

            if (this.FindControl<Border>("TitleBar") is { } title)
            {
                title.PointerPressed += Title_PointerPressed;
                title.PointerMoved += Title_PointerMoved;
                title.PointerReleased += Title_PointerReleased;
            }
            if (this.FindControl<Grid>("RootGrid") is { } root)
            {
                root.PointerPressed += (s, ev) =>
                {
                    if (Node != null)
                    {
                        // 选中节点：冒泡到编辑器
                        RaiseEvent(new NodeViewModelArgs(NodeSelectedEvent, Node));
                    }
                    ev.Handled = false; // 让子控件也能收到
                };
            }
        }

        private void Title_PointerPressed(object? s, PointerPressedEventArgs e)
        {
            if (Node == null) return;
            var p = e.GetCurrentPoint(this);
            if (!p.Properties.IsLeftButtonPressed) return;
            _isDragging = true;
            // 拖拽的参考坐标：相对于 Canvas 父级（即 InnerCanvas 的坐标空间）
            var canvasParent = this.GetVisualParent() as Visual;
            if (canvasParent == null) return;
            _dragStartMouse = e.GetPosition(canvasParent);
            _dragStartLoc = Node.Location;
            e.Pointer.Capture((IInputElement)s!);
            RaiseEvent(new NodeViewModelArgs(NodeSelectedEvent, Node));
            e.Handled = true;
        }

        private void Title_PointerMoved(object? s, PointerEventArgs e)
        {
            if (!_isDragging || Node == null) return;
            var canvasParent = this.GetVisualParent() as Visual;
            if (canvasParent == null) return;
            var now = e.GetPosition(canvasParent);
            var delta = now - _dragStartMouse;
            Node.Location = new Point(_dragStartLoc.X + delta.X, _dragStartLoc.Y + delta.Y);
            // Node_PropertyChanged 会自动更新 Canvas.Left/Top
            RaiseEvent(new NodeViewModelArgs(NodeMovedEvent, Node));
            e.Handled = true;
        }

        private void Title_PointerReleased(object? s, PointerReleasedEventArgs e)
        {
            _isDragging = false;
            e.Pointer.Capture(null);
            e.Handled = true;
        }

        // ================ 路由事件：选中 / 移动 / 连接器交互 ================
        public static readonly RoutedEvent<NodeViewModelArgs> NodeSelectedEvent =
            RoutedEvent.Register<NodeView, NodeViewModelArgs>(nameof(NodeSelected),
                RoutingStrategies.Bubble);

        public static readonly RoutedEvent<NodeViewModelArgs> NodeMovedEvent =
            RoutedEvent.Register<NodeView, NodeViewModelArgs>(nameof(NodeMoved),
                RoutingStrategies.Bubble);

        public static readonly RoutedEvent<ConnectorStartArgs> ConnectorBeginDragEvent =
            RoutedEvent.Register<NodeView, ConnectorStartArgs>(nameof(ConnectorBeginDrag),
                RoutingStrategies.Bubble);

        public static readonly RoutedEvent<ConnectorEndArgs> ConnectorEndDragEvent =
            RoutedEvent.Register<NodeView, ConnectorEndArgs>(nameof(ConnectorEndDrag),
                RoutingStrategies.Bubble);

        public static readonly RoutedEvent<ConnectorDeleteConnectionsArgs> ConnectorDeleteConnectionsEvent =
            RoutedEvent.Register<NodeView, ConnectorDeleteConnectionsArgs>(nameof(ConnectorDeleteConnections),
                RoutingStrategies.Bubble);

        public event EventHandler<NodeViewModelArgs> NodeSelected
        {
            add => AddHandler(NodeSelectedEvent, value);
            remove => RemoveHandler(NodeSelectedEvent, value);
        }
        public event EventHandler<NodeViewModelArgs> NodeMoved
        {
            add => AddHandler(NodeMovedEvent, value);
            remove => RemoveHandler(NodeMovedEvent, value);
        }
        public event EventHandler<ConnectorStartArgs> ConnectorBeginDrag
        {
            add => AddHandler(ConnectorBeginDragEvent, value);
            remove => RemoveHandler(ConnectorBeginDragEvent, value);
        }
        public event EventHandler<ConnectorEndArgs> ConnectorEndDrag
        {
            add => AddHandler(ConnectorEndDragEvent, value);
            remove => RemoveHandler(ConnectorEndDragEvent, value);
        }
        public event EventHandler<ConnectorDeleteConnectionsArgs> ConnectorDeleteConnections
        {
            add => AddHandler(ConnectorDeleteConnectionsEvent, value);
            remove => RemoveHandler(ConnectorDeleteConnectionsEvent, value);
        }

        // ================ 端口交互（由 AXAML 中的 Button 调用） ================
        /// <summary>AXAML: 输出端口按下 → 左键开始连线 / 右键删除该端口连线</summary>
        public void OutputPort_PointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (sender is Control c && c.Tag is ConnectorViewModel vm)
            {
                var p = e.GetCurrentPoint(this);
                // 右键：请求删除该端口上的连线
                if (p.Properties.IsRightButtonPressed)
                {
                    RaiseEvent(new ConnectorDeleteConnectionsArgs(ConnectorDeleteConnectionsEvent, vm));
                    e.Handled = true;
                    return;
                }
                if (!p.Properties.IsLeftButtonPressed) return;

                var canvasParent = this.GetVisualParent() as Visual;
                Point pt = canvasParent != null ? e.GetPosition(canvasParent) : e.GetPosition(this);
                Debug.WriteLine($"[CONN] OutputPort_PointerPressed: node=#{vm.Node?.Id}, dir={vm.Direction}, branchIdx={vm.BranchIndex}, cursor={pt}");
                RaiseEvent(new ConnectorStartArgs(ConnectorBeginDragEvent, vm, pt));
                e.Handled = true;
            }
            else
            {
                Debug.WriteLine($"[CONN] OutputPort_PointerPressed: tag 不是 ConnectorViewModel (sender={sender?.GetType().Name})");
            }
        }

        /// <summary>AXAML: 输入端口按下 → 右键删除该端口连线（左键不处理）</summary>
        public void InputPort_PointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (sender is Control c && c.Tag is ConnectorViewModel vm)
            {
                var p = e.GetCurrentPoint(this);
                if (p.Properties.IsRightButtonPressed)
                {
                    RaiseEvent(new ConnectorDeleteConnectionsArgs(ConnectorDeleteConnectionsEvent, vm));
                    e.Handled = true;
                }
            }
        }

        /// <summary>AXAML: 输入端口松开 → 左键结束连线（右键忽略）</summary>
        public void InputPort_PointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (e.InitialPressMouseButton != MouseButton.Left) return;
            Debug.WriteLine("[CONN] InputPort_PointerReleased CALLED (验证是否触发)");
            if (sender is Control c && c.Tag is ConnectorViewModel vm)
            {
                Debug.WriteLine($"[CONN]   node=#{vm.Node?.Id}, dir={vm.Direction}");
                RaiseEvent(new ConnectorEndArgs(ConnectorEndDragEvent, vm));
                e.Handled = true;
            }
        }

        /// <summary>计算指定连接器相对画布父级(InnerCanvas)的中心点坐标，渲染连接线用</summary>
        public Point? GetConnectorPosition(ConnectorViewModel connector)
        {
            if (connector == null) return null;
            var canvasParent = this.GetVisualParent() as Visual;
            if (canvasParent == null) return null;
            // 通过 Tag 查找对应的 Border
            if (this.FindVisualChildrenOfType<Border>() is { } borders)
            {
                foreach (var b in borders)
                {
                    if (b.Tag == connector)
                    {
                        // 注意：Bounds.Center 是 Border 在其父级坐标系中的中心点，
                        // 而 TranslatePoint 期望传入 Border 自身局部坐标系中的点（原点在 Border 左上角）。
                        // 因此应使用 Border 局部坐标系的中心 (Width/2, Height/2)，
                        // 否则端点会偏移 Border 在父容器中的位置（居中偏移 + margin）。
                        if (b.Bounds.Width == 0 || b.Bounds.Height == 0) return null;
                        var localCenter = new Point(b.Bounds.Width / 2, b.Bounds.Height / 2);
                        return b.TranslatePoint(localCenter, canvasParent);
                    }
                }
            }
            return null;
        }
    }

    public class NodeViewModelArgs : RoutedEventArgs
    {
        public NodeViewModel Node { get; }
        public NodeViewModelArgs(RoutedEvent ev, NodeViewModel node) : base(ev) => Node = node;
    }

    public class ConnectorStartArgs : RoutedEventArgs
    {
        public ConnectorViewModel Connector { get; }
        public Point CanvasCursor { get; }
        public ConnectorStartArgs(RoutedEvent ev, ConnectorViewModel vm, Point cursor) : base(ev)
        {
            Connector = vm;
            CanvasCursor = cursor;
        }
    }

    public class ConnectorEndArgs : RoutedEventArgs
    {
        public ConnectorViewModel Connector { get; }
        public ConnectorEndArgs(RoutedEvent ev, ConnectorViewModel vm) : base(ev)
        {
            Connector = vm;
        }
    }

    public class ConnectorDeleteConnectionsArgs : RoutedEventArgs
    {
        public ConnectorViewModel Connector { get; }
        public ConnectorDeleteConnectionsArgs(RoutedEvent ev, ConnectorViewModel vm) : base(ev)
        {
            Connector = vm;
        }
    }
}
