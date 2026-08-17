using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Platform.Storage;
using ExlStoryLineEditor.Controls;
using ExlStoryLineEditor.Extensions;
using ExlStoryLineEditor.ESL;
using ExlStoryLineEditor.ViewModels.NodeEditor;
using ExlStoryLineEditor.Views;

namespace ExlStoryLineEditor.Views.NodeEditor
{
    public partial class NodeEditorView : UserControl
    {
        private ZoomableCanvas? _zoom;
        private Canvas? _innerCanvas;
        private ConnectionLayer? _connLayer;
        private NodeEditorViewModel? _currentVm;
        private readonly Dictionary<NodeViewModel, NodeView> _nodeVMDict = new();

        public NodeEditorView()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            DataContextChanged += OnDataContextChanged;
        }

        private void OnDataContextChanged(object? sender, EventArgs e)
        {
            DetachVm(_currentVm);
            _currentVm = DataContext as NodeEditorViewModel;
            AttachVm(_currentVm);
            Dispatcher.UIThread.Post(() =>
            {
                UpdateAllConnectorPositions();
                _connLayer?.InvalidateVisual();
            }, DispatcherPriority.Loaded);
        }

        private void AttachVm(NodeEditorViewModel? vm)
        {
            if (vm == null) return;
            // 同步现有节点（例如 VM 在 DataContext 赋值前就已经有节点了）
            foreach (var n in vm.Nodes) AddNodeView(n);
            // 监听后续变化
            vm.Nodes.CollectionChanged += OnNodesCollectionChanged;
        }

        private void DetachVm(NodeEditorViewModel? vm)
        {
            if (vm == null) return;
            vm.Nodes.CollectionChanged -= OnNodesCollectionChanged;
            // 移除全部 NodeView
            foreach (var kv in _nodeVMDict)
            {
                _innerCanvas?.Children.Remove(kv.Value);
            }
            _nodeVMDict.Clear();
        }

        private void OnNodesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    if (e.NewItems != null)
                        foreach (NodeViewModel n in e.NewItems) AddNodeView(n);
                    break;
                case NotifyCollectionChangedAction.Remove:
                    if (e.OldItems != null)
                        foreach (NodeViewModel n in e.OldItems) RemoveNodeView(n);
                    break;
                case NotifyCollectionChangedAction.Replace:
                    if (e.OldItems != null)
                        foreach (NodeViewModel n in e.OldItems) RemoveNodeView(n);
                    if (e.NewItems != null)
                        foreach (NodeViewModel n in e.NewItems) AddNodeView(n);
                    break;
                case NotifyCollectionChangedAction.Reset:
                    foreach (var kv in _nodeVMDict.ToArray()) RemoveNodeView(kv.Key);
                    break;
            }
        }

        private void AddNodeView(NodeViewModel node)
        {
            if (_innerCanvas == null || _nodeVMDict.ContainsKey(node)) return;
            var nv = new NodeView { Node = node };
            // 直接设置 Canvas 附加属性，NodeView 本身是 InnerCanvas 的直接子元素
            Canvas.SetLeft(nv, node.Location.X);
            Canvas.SetTop(nv, node.Location.Y);
            nv.SetValue(Visual.ZIndexProperty, node.IsSelected ? 10 : 2);
            _innerCanvas.Children.Add(nv);
            _nodeVMDict[node] = nv;
            // 布局完成后刷新连接器位置
            Dispatcher.UIThread.Post(() =>
            {
                UpdateAllConnectorPositions();
                _connLayer?.InvalidateVisual();
            }, DispatcherPriority.Loaded);
        }

        private void RemoveNodeView(NodeViewModel node)
        {
            if (_innerCanvas == null) return;
            if (_nodeVMDict.TryGetValue(node, out var nv))
            {
                _innerCanvas.Children.Remove(nv);
                _nodeVMDict.Remove(node);
            }
        }

        private void OnLoaded(object? sender, RoutedEventArgs e)
        {
            _zoom = this.FindControl<ZoomableCanvas>("Zoom");
            _innerCanvas = this.FindControl<Canvas>("InnerCanvas");
            _connLayer = this.FindControl<ConnectionLayer>("ConnLayer");

            // 处理冒泡的节点事件
            AddHandler(NodeView.NodeSelectedEvent, (EventHandler<NodeViewModelArgs>)OnNodeSelected);
            AddHandler(NodeView.NodeMovedEvent, (EventHandler<NodeViewModelArgs>)OnNodeMoved);
            AddHandler(NodeView.ConnectorBeginDragEvent, (EventHandler<ConnectorStartArgs>)OnConnectorBegin);
            AddHandler(NodeView.ConnectorEndDragEvent, (EventHandler<ConnectorEndArgs>)OnConnectorEnd);
            AddHandler(NodeView.ConnectorDeleteConnectionsEvent, (EventHandler<ConnectorDeleteConnectionsArgs>)OnConnectorDeleteConnections);

            if (_innerCanvas != null)
            {
                _innerCanvas.PointerMoved += CanvasPointerMoved;
                _innerCanvas.PointerReleased += CanvasPointerReleased;
                _innerCanvas.PointerPressed += CanvasPointerPressed;
            }

            // 在画布上直接订阅 KeyDown，作为快捷键捕获的可靠入口
            if (_zoom != null)
                _zoom.KeyDown += CanvasOrZoom_KeyDown;

            // 让画布获得键盘焦点，使 Delete / Ctrl+S 等快捷键立即可用
            Dispatcher.UIThread.Post(() => _zoom?.Focus(), DispatcherPriority.Loaded);
        }

        // 点击画布空白处：取消选中、让画布获得焦点，确保快捷键可用
        private void CanvasPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            // 只处理点击在 InnerCanvas 本身（不命中任何 NodeView / 子控件）的情况
            var p = e.GetCurrentPoint(_innerCanvas);
            if (p.Properties.IsLeftButtonPressed && _innerCanvas != null)
            {
                var pos = e.GetPosition(_innerCanvas);
                var hits = _innerCanvas.GetVisualsAt(pos).ToList();
                // 若没有命中 NodeView，则视为点击空白区域
                var hitNodeView = false;
                foreach (var v in hits)
                {
                    if (v is NodeView || (v as Visual)?.FindAncestorOfType<NodeView>() != null)
                    {
                        hitNodeView = true;
                        break;
                    }
                }
                if (!hitNodeView)
                {
                    if (DataContext is NodeEditorViewModel vm) vm.SelectedNode = null;
                    _zoom?.Focus();
                    e.Handled = true;
                }
            }
        }

        // ======================================================================
        //  键盘快捷键：Delete 删除选中节点，Ctrl+S 保存 JSON
        //  —— 在 ZoomableCanvas.KeyDown 和 UserControl.OnKeyDown 中共享同一个处理方法，
        //     保证无论焦点在画布的哪一层都能捕获到快捷键。
        // ======================================================================
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            HandleShortcuts(e);
        }

        private void CanvasOrZoom_KeyDown(object? sender, KeyEventArgs e)
        {
            HandleShortcuts(e);
        }

        private void HandleShortcuts(KeyEventArgs e)
        {
            if (e.Handled) return;

            if (e.Key == Key.Delete)
            {
                // 若焦点在文本框中，Delete 应由文本控件处理，不要在这里删除节点
                var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
                if (focused is TextBox) return;

                // 统一调用按钮删除的逻辑（合并两条路径）
                DeleteNode_Click(this, new RoutedEventArgs());
                e.Handled = true;
            }
            else if (e.Key == Key.S && e.KeyModifiers == KeyModifiers.Control)
            {
                SaveJson_Click(this, new RoutedEventArgs());
                e.Handled = true;
            }
        }

        private void OnNodeSelected(object? sender, NodeViewModelArgs e)
        {
            if (DataContext is NodeEditorViewModel vm)
            {
                vm.SelectedNode = e.Node;
                // 更新受影响节点的 ZIndex
                if (_nodeVMDict.TryGetValue(e.Node, out var nv))
                    nv.SetValue(Visual.ZIndexProperty, 10);

                // 选中节点后让画布获得键盘焦点，使 Delete 等快捷键可用。
                // 但若当前焦点已在文本框中（正在编辑属性），则不打扰。
                var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
                if (focused is not TextBox)
                    _zoom?.Focus();
            }
        }

        private void OnNodeMoved(object? sender, NodeViewModelArgs e)
        {
            // 节点移动 → 刷新所有连接器 Position，并重绘连线
            UpdateAllConnectorPositions();
            _connLayer?.InvalidateVisual();
        }

        private void UpdateAllConnectorPositions()
        {
            if (DataContext is not NodeEditorViewModel vm || _innerCanvas == null) return;
            var nodeViews = _innerCanvas.FindVisualChildrenOfType<NodeView>()?.ToArray()
                            ?? Array.Empty<NodeView>();
            foreach (var nv in nodeViews)
            {
                if (nv.Node == null) continue;
                foreach (var c in nv.Node.Inputs.Concat(nv.Node.Outputs))
                {
                    var p = nv.GetConnectorPosition(c);
                    if (p.HasValue) c.Position = p.Value;
                }
            }
        }

        // ---- 连线拖拽 ----
        private void OnConnectorBegin(object? sender, ConnectorStartArgs e)
        {
            if (DataContext is NodeEditorViewModel vm)
            {
                Debug.WriteLine($"[CONN] OnConnectorBegin: connector=#{e.Connector?.Node?.Id}.{e.Connector?.Direction}, cursor={e.CanvasCursor}");
                // 先刷新一下起点位置
                UpdateAllConnectorPositions();
                Point start = e.Connector.Position;
                if (start == default) start = e.CanvasCursor;
                Debug.WriteLine($"[CONN] OnConnectorBegin: start={start} (fromPos={e.Connector.Position != default})");

                vm.BeginConnection(e.Connector, e.CanvasCursor);
                if (_connLayer != null)
                {
                    _connLayer.PendingStart = start;
                    _connLayer.PendingEnd = e.CanvasCursor;
                }
            }
        }

        private void OnConnectorEnd(object? sender, ConnectorEndArgs e)
        {
            Debug.WriteLine($"[CONN] OnConnectorEnd: connector=#{e.Connector?.Node?.Id}.{e.Connector?.Direction}");
            if (DataContext is not NodeEditorViewModel vm) return;
            vm.EndConnection(e.Connector);
        }

        private void OnConnectorDeleteConnections(object? sender, ConnectorDeleteConnectionsArgs e)
        {
            if (DataContext is not NodeEditorViewModel vm) return;
            vm.RemoveConnectionsForConnector(e.Connector);
            _connLayer?.InvalidateVisual();
        }

        private void CanvasPointerMoved(object? sender, PointerEventArgs e)
        {
            if (DataContext is NodeEditorViewModel vm && _zoom != null && vm.IsDrawingConnection)
            {
                var canvasPos = _zoom.ControlToCanvas(e.GetPosition(_zoom));
                vm.UpdatePendingConnection(canvasPos);
                if (_connLayer != null) _connLayer.PendingEnd = canvasPos;
            }
        }

        private void CanvasPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (DataContext is not NodeEditorViewModel vm || !vm.IsDrawingConnection)
            {
                var drawing = DataContext is NodeEditorViewModel v ? v.IsDrawingConnection.ToString() : "n/a";
                Debug.WriteLine($"[CONN] CanvasPointerReleased: skip (vm null or not drawing, isDrawing={drawing})");
                return;
            }

            // 指针按下时命中的是输出端口，PointerReleased 只会沿冒泡路径回传到输出端口所在
            // 的 NodeView → InnerCanvas，不会进入输入端口所在的 NodeView，因此无法依赖
            // 输入端口自身的 PointerReleased。这里在释放点主动 hit-test 查找输入端口。
            if (_innerCanvas != null)
            {
                var pos = e.GetPosition(_innerCanvas);
                var hits = _innerCanvas.GetVisualsAt(pos).ToList();
                Debug.WriteLine($"[CONN] CanvasPointerReleased: pos={pos}, hitCount={hits.Count}");
                foreach (var v in hits)
                {
                    var tag = (v as Border)?.Tag;
                    Debug.WriteLine($"[CONN]   hit: {v.GetType().Name}, Tag={(tag == null ? "null" : tag.GetType().Name)}");
                    if (v is Border b && b.Tag is ConnectorViewModel conn
                        && conn.Direction == ConnectorDirection.Input)
                    {
                        Debug.WriteLine($"[CONN]   → matched INPUT port: node=#{conn.Node?.Id}");
                        vm.EndConnection(conn);
                        return;
                    }
                }
            }
            else
            {
                Debug.WriteLine("[CONN] CanvasPointerReleased: _innerCanvas is null");
            }

            // 未命中输入端口 → 取消
            Debug.WriteLine("[CONN] CanvasPointerReleased: no input port hit → CancelConnection");
            vm.CancelConnection();
        }

        // ======= 渲染后首次更新连接器位置 =======
        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            // 安排在下一次布局完成后刷新位置
            Dispatcher.UIThread.Post(() =>
            {
                UpdateAllConnectorPositions();
                _connLayer?.InvalidateVisual();
            }, DispatcherPriority.Loaded);
        }

        // ======================================================================
        //  顶部菜单：导入 / 导出 / 清空 / 删除节点
        // ======================================================================

        public async void LoadJson_Click(object? s, RoutedEventArgs e)
        {
            if (DataContext is not NodeEditorViewModel vm) return;
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel == null) return;
            var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "打开剧情 JSON",
                AllowMultiple = false,
                FileTypeFilter = new[] { new FilePickerFileType("JSON") { Patterns = new[] { "*.json" } }, FilePickerFileTypes.All }
            });
            if (files.Count == 0) return;

            string filePath = files[0].Path.LocalPath;

            // 禁止直接打开布局文件（.layout.json），它是编辑器内部辅助文件
            if (filePath.EndsWith(".layout.json", System.StringComparison.OrdinalIgnoreCase))
            {
                vm.StatusMessage = "不能选择布局文件（*.layout.json），请选择原始剧情 JSON 文件";
                await ShowErrorDialogAsync(topLevel,
                    "文件类型错误",
                    "不能选择布局文件 (*.layout.json)。\n\n布局文件是编辑器自动生成的辅助文件，用于保存节点在画布上的位置。请选择原始的剧情 JSON 文件（同目录下不带 .layout 后缀的 .json 文件）。");
                return;
            }

            try
            {
                vm.LoadFromJsonFile(filePath);
                Dispatcher.UIThread.Post(() =>
                {
                    // 加载后重新计算各节点位置下的连接器坐标
                    UpdateAllConnectorPositions();
                    _connLayer?.InvalidateVisual();

                    // 加载完成后自动将画布视口居中到 ID 为 "1" 的节点；
                    // 若该节点不存在则保留布局文件中保存的偏移。
                    if (_zoom != null && _zoom.Bounds.Width > 0)
                    {
                        vm.CenterOnNode("1", _zoom.Bounds.Width, _zoom.Bounds.Height);
                    }
                }, DispatcherPriority.Loaded);
            }
            catch (Exception ex)
            {
                vm.StatusMessage = $"加载失败：{ex.Message}";
                Debug.WriteLine($"[LOAD] 读取 JSON 失败：{ex}");
                await ShowErrorDialogAsync(topLevel,
                    "加载失败",
                    $"读取文件时发生错误：\n\n{ex.Message}\n\n文件：{Path.GetFileName(filePath)}");
            }
        }

        public async void SaveJson_Click(object? s, RoutedEventArgs e)
        {
            if (DataContext is not NodeEditorViewModel vm) return;
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel == null) return;

            // 若已有当前文件路径（之前加载或保存过），直接覆盖保存，无需再次选择保存位置
            if (!string.IsNullOrEmpty(vm.CurrentFilePath) &&
                !vm.CurrentFilePath.EndsWith(".layout.json", System.StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    vm.SaveToJsonFile(vm.CurrentFilePath);
                }
                catch (Exception ex)
                {
                    vm.StatusMessage = $"保存失败：{ex.Message}";
                    Debug.WriteLine($"[SAVE] 写入 JSON 失败：{ex}");
                    await ShowErrorDialogAsync(topLevel,
                        "保存失败",
                        $"写入文件时发生错误：\n\n{ex.Message}\n\n文件：{Path.GetFileName(vm.CurrentFilePath)}");
                }
                return;
            }

            // 没有当前路径，则走"另存为"流程，让用户选择保存位置
            await SaveAsJsonCoreAsync(vm, topLevel);
        }

        /// <summary>
        /// 另存为：无论是否已有当前文件路径，都弹出保存对话框让用户选择新的保存位置。
        /// 保存成功后会更新 CurrentFilePath，使后续 Ctrl+S 直接覆盖到新路径。
        /// </summary>
        public async void SaveAsJson_Click(object? s, RoutedEventArgs e)
        {
            if (DataContext is not NodeEditorViewModel vm) return;
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel == null) return;
            await SaveAsJsonCoreAsync(vm, topLevel);
        }

        private async Task SaveAsJsonCoreAsync(NodeEditorViewModel vm, TopLevel topLevel)
        {
            var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "保存剧情 JSON",
                DefaultExtension = "json",
                SuggestedFileName = "story.json",
                FileTypeChoices = new[] { new FilePickerFileType("JSON") { Patterns = new[] { "*.json" } } }
            });
            if (file == null) return;

            string filePath = file.Path.LocalPath;

            // 禁止保存到布局文件（.layout.json），它是编辑器内部辅助文件
            if (filePath.EndsWith(".layout.json", System.StringComparison.OrdinalIgnoreCase))
            {
                vm.StatusMessage = "不能保存到布局文件（*.layout.json），请选择剧情 JSON 文件路径";
                await ShowErrorDialogAsync(topLevel,
                    "文件类型错误",
                    "不能保存到布局文件 (*.layout.json)。\n\n布局文件是编辑器自动生成的辅助文件，用于保存节点在画布上的位置。请选择一个普通的剧情 JSON 文件路径（同目录下不带 .layout 后缀的 .json 文件）。");
                return;
            }

            try
            {
                vm.SaveToJsonFile(filePath);
            }
            catch (Exception ex)
            {
                vm.StatusMessage = $"保存失败：{ex.Message}";
                Debug.WriteLine($"[SAVE] 写入 JSON 失败：{ex}");
                await ShowErrorDialogAsync(topLevel,
                    "保存失败",
                    $"写入文件时发生错误：\n\n{ex.Message}\n\n文件：{Path.GetFileName(filePath)}");
            }
        }

        /// <summary>
        /// 显示一个模态错误对话框。若无法获取父窗口则回退到非模态显示。
        /// </summary>
        private async Task ShowErrorDialogAsync(TopLevel topLevel, string title, string message)
        {
            var dlg = new SimpleMessageDialog(title, message);
            if (topLevel is Window owner)
                await dlg.ShowDialog(owner);
            else
                dlg.Show();
        }

        public void ClearAll_Click(object? s, RoutedEventArgs e)
        {
            if (DataContext is NodeEditorViewModel vm) vm.ClearAllCommand.Execute().Subscribe();
        }

        public void DeleteNode_Click(object? s, RoutedEventArgs e)
        {
            if (DataContext is NodeEditorViewModel vm) vm.DeleteSelectedCommand.Execute().Subscribe();
        }

        // 节点创建按钮点击
        public void AddNode_Click(object? s, RoutedEventArgs e)
        {
            if (s is Control c && c.Tag is string tag && DataContext is NodeEditorViewModel vm)
            {
                if (Enum.TryParse<NodeType>(tag, out var nt))
                {
                    vm.CreateAndAddNode(nt, CalculateNewNodeLocation(vm));
                }
            }
        }

        /// <summary>
        /// 计算新节点的位置：取当前视口中心在画布坐标系中的位置，
        /// 让节点中心对准视口中心，并对连续添加的节点做级联偏移。
        /// </summary>
        private Point CalculateNewNodeLocation(NodeEditorViewModel vm)
        {
            if (_zoom == null || _zoom.Bounds.Width == 0)
                return new Point(100 + vm.Nodes.Count * 30, 80 + vm.Nodes.Count * 20);

            // 视口中心（控件坐标）→ 画布坐标
            var center = new Point(_zoom.Bounds.Width / 2, _zoom.Bounds.Height / 2);
            var canvasCenter = _zoom.ControlToCanvas(center);

            // 节点默认尺寸约 240x152，让节点中心对准视口中心
            double x = canvasCenter.X - 120;
            double y = canvasCenter.Y - 76;

            // 连续添加时做轻微级联偏移，避免完全重叠
            int offset = vm.Nodes.Count % 5;
            x += offset * 25;
            y += offset * 25;

            if (x < 0) x = 0;
            if (y < 0) y = 0;
            return new Point(x, y);
        }
    }
}
