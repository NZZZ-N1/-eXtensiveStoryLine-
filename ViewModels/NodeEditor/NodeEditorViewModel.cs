using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reactive;
using System.Reactive.Subjects;
using Avalonia;
using ReactiveUI;
using ExlStoryLineEditor.ESL;
using Newtonsoft.Json.Linq;

namespace ExlStoryLineEditor.ViewModels.NodeEditor
{
    /// <summary>
    /// 节点编辑器主 ViewModel：画布管理、节点/连线集合、添加/删除、JSON 导入导出
    /// </summary>
    public class NodeEditorViewModel : ViewModelBase
    {
        private double _zoom = 1.0;
        private Point _panOffset;
        private NodeViewModel _selectedNode;
        private string _statusMessage = "就绪";
        private StoryMetadata _metadata = StoryTreeWriter.CreateDefaultMetadata();
        private string _currentFilePath;

        /// <summary>支持的变量类型选项（供类型下拉框绑定）</summary>
        public static IReadOnlyList<string> VariableTypeOptions { get; } = new[] { "int", "float", "bool", "string" };

        // ---- 临时连线（拖拽过程中） ----
        private bool _isDrawingConnection;
        private ConnectorViewModel _pendingSource;
        private Point _pendingEndPoint;

        public ObservableCollection<NodeViewModel> Nodes { get; } = new ObservableCollection<NodeViewModel>();
        public ObservableCollection<ConnectionViewModel> Connections { get; } = new ObservableCollection<ConnectionViewModel>();

        // ---------- 元数据字段 ----------
        public StoryMetadata Metadata
        {
            get => _metadata;
            set => this.RaiseAndSetIfChanged(ref _metadata, value);
        }

        // ---------- 视图状态 ----------
        public double Zoom
        {
            get => _zoom;
            set
            {
                this.RaiseAndSetIfChanged(ref _zoom, Math.Clamp(value, 0.2, 4.0));
                this.RaisePropertyChanged(nameof(ZoomPercent));
            }
        }

        /// <summary>缩放百分比（Zoom × 100），供状态栏显示</summary>
        public double ZoomPercent => _zoom * 100;

        public Point PanOffset
        {
            get => _panOffset;
            set => this.RaiseAndSetIfChanged(ref _panOffset, value);
        }

        public NodeViewModel SelectedNode
        {
            get => _selectedNode;
            set
            {
                if (_selectedNode != null) _selectedNode.IsSelected = false;
                this.RaiseAndSetIfChanged(ref _selectedNode, value);
                if (_selectedNode != null) _selectedNode.IsSelected = true;
            }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => this.RaiseAndSetIfChanged(ref _statusMessage, value);
        }

        /// <summary>
        /// 当前已加载或已保存的剧情 JSON 文件绝对路径。
        /// 为 null 表示尚未加载/保存过任何文件，此时 Ctrl+S 会弹出保存对话框；
        /// 非 null 时 Ctrl+S 将直接覆盖保存到该路径，无需再次选择。
        /// </summary>
        public string CurrentFilePath
        {
            get => _currentFilePath;
            set => this.RaiseAndSetIfChanged(ref _currentFilePath, value);
        }

        // ---- 临时连线状态 ----
        public bool IsDrawingConnection
        {
            get => _isDrawingConnection;
            set => this.RaiseAndSetIfChanged(ref _isDrawingConnection, value);
        }

        public ConnectorViewModel PendingSource
        {
            get => _pendingSource;
            set
            {
                if (_pendingSource != null)
                    _pendingSource.PropertyChanged -= OnPendingSourcePropertyChanged;
                this.RaiseAndSetIfChanged(ref _pendingSource, value);
                if (_pendingSource != null)
                    _pendingSource.PropertyChanged += OnPendingSourcePropertyChanged;
                this.RaisePropertyChanged(nameof(PendingStartPoint));
            }
        }

        private void OnPendingSourcePropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ConnectorViewModel.Position))
                this.RaisePropertyChanged(nameof(PendingStartPoint));
        }

        public Point PendingEndPoint
        {
            get => _pendingEndPoint;
            set => this.RaiseAndSetIfChanged(ref _pendingEndPoint, value);
        }

        /// <summary>
        /// 避免 AXAML 绑定 PendingSource.Position 在 PendingSource == null 时报路径解析错误。
        /// 直接包装一层，在源为 null 时返回空点。
        /// </summary>
        public Point PendingStartPoint => PendingSource?.Position ?? default;

        // ---------- Commands ----------
        public ReactiveCommand<NodeType, Unit> AddNodeCommand { get; }
        public ReactiveCommand<Unit, Unit> DeleteSelectedCommand { get; }
        public ReactiveCommand<string, Unit> LoadJsonCommand { get; }
        public ReactiveCommand<string, Unit> SaveJsonCommand { get; }
        public ReactiveCommand<Unit, Unit> ClearAllCommand { get; }
        public ReactiveCommand<PlayerChoiceBranch, Unit> AddPlayerChoiceBranchCommand { get; }
        public ReactiveCommand<PlayerChoiceBranch, Unit> RemovePlayerChoiceBranchCommand { get; }
        public ReactiveCommand<IfBranch, Unit> AddIfBranchCommand { get; }
        public ReactiveCommand<IfBranch, Unit> RemoveIfBranchCommand { get; }
        public ReactiveCommand<VariableOperation, Unit> AddVariableOpCommand { get; }
        public ReactiveCommand<VariableOperation, Unit> RemoveVariableOpCommand { get; }
        public ReactiveCommand<Unit, Unit> AddVariableCommand { get; }
        public ReactiveCommand<StoryVariable, Unit> RemoveVariableCommand { get; }

        public NodeEditorViewModel()
        {
            AddNodeCommand = ReactiveCommand.Create<NodeType>(t => CreateAndAddNode(t));
            DeleteSelectedCommand = ReactiveCommand.Create(DeleteSelected);
            LoadJsonCommand = ReactiveCommand.Create<string>(LoadFromJsonFile);
            SaveJsonCommand = ReactiveCommand.Create<string>(SaveToJsonFile);
            ClearAllCommand = ReactiveCommand.Create(ClearAll);
            AddPlayerChoiceBranchCommand = ReactiveCommand.Create<PlayerChoiceBranch>(AddPCBranch);
            RemovePlayerChoiceBranchCommand = ReactiveCommand.Create<PlayerChoiceBranch>(RemovePCBranch);
            AddIfBranchCommand = ReactiveCommand.Create<IfBranch>(AddIfBranchItem);
            RemoveIfBranchCommand = ReactiveCommand.Create<IfBranch>(RemoveIfBranchItem);
            AddVariableOpCommand = ReactiveCommand.Create<VariableOperation>(AddVariableOp);
            RemoveVariableOpCommand = ReactiveCommand.Create<VariableOperation>(RemoveVariableOp);
            AddVariableCommand = ReactiveCommand.Create(AddDefaultVariable);
            RemoveVariableCommand = ReactiveCommand.Create<StoryVariable>(RemoveDefaultVariable);
        }

        // ======================================================================
        //  画布操作：节点增删
        // ======================================================================

        public int NextAvailableId()
        {
            int max = 0;
            foreach (var n in Nodes)
            {
                if (int.TryParse(n.Id, out var v) && v > max) max = v;
            }
            return max + 1;
        }

        public void CreateAndAddNode(NodeType type, Point? preferredLocation = null)
        {
            var id = NextAvailableId().ToString();
            var node = NodeViewModel.CreateDefault(type, id);
            if (preferredLocation.HasValue)
                node.Location = preferredLocation.Value;
            else
                node.Location = new Point(100 + Nodes.Count * 30, 80 + Nodes.Count * 20);
            Nodes.Add(node);
            SelectedNode = node;
            StatusMessage = $"已添加节点 {type} #{id}";
        }

        public void DeleteSelected()
        {
            if (SelectedNode == null) return;
            RemoveNode(SelectedNode);
        }

        public void RemoveNode(NodeViewModel node)
        {
            // 先移除与其相关的全部连线
            for (int i = Connections.Count - 1; i >= 0; i--)
            {
                var c = Connections[i];
                if (c.Source?.Node == node || c.Target?.Node == node)
                    Connections.RemoveAt(i);
            }
            Nodes.Remove(node);
            if (SelectedNode == node) SelectedNode = null;
            StatusMessage = $"已删除节点 #{node.Id}";
        }

        public void ClearAll()
        {
            Nodes.Clear();
            Connections.Clear();
            Metadata = StoryTreeWriter.CreateDefaultMetadata();
            NormalizeMetadataVariables();
            SelectedNode = null;
            // 清空画布后内容已与任何文件无关，重置当前路径，避免 Ctrl+S 误覆盖旧文件
            CurrentFilePath = null;
            StatusMessage = "已清空画布";
        }

        // ======================================================================
        //  分支 / 操作项增删
        // ======================================================================

        public void AddPCBranch(PlayerChoiceBranch current)
        {
            if (SelectedNode?.Type != NodeType.PlayerChoice) return;
            SelectedNode.PlayerChoiceBranches.Add(new PlayerChoiceBranch());
            SelectedNode.RefreshConnectors();
        }
        public void RemovePCBranch(PlayerChoiceBranch current)
        {
            if (SelectedNode?.Type != NodeType.PlayerChoice) return;
            if (SelectedNode.PlayerChoiceBranches.Count <= 1) return; // 至少保留一个
            SelectedNode.PlayerChoiceBranches.Remove(current);
            SelectedNode.RefreshConnectors();
        }
        public void AddIfBranchItem(IfBranch current)
        {
            if (SelectedNode?.Type != NodeType.If) return;
            SelectedNode.IfBranches.Add(new IfBranch());
            SelectedNode.RefreshConnectors();
        }
        public void RemoveIfBranchItem(IfBranch current)
        {
            if (SelectedNode?.Type != NodeType.If) return;
            if (SelectedNode.IfBranches.Count <= 1) return;
            SelectedNode.IfBranches.Remove(current);
            SelectedNode.RefreshConnectors();
        }
        public void AddVariableOp(VariableOperation current)
        {
            if (SelectedNode?.Type != NodeType.WriteVariable) return;
            SelectedNode.VariableOperations.Add(new VariableOperation());
        }
        public void RemoveVariableOp(VariableOperation current)
        {
            if (SelectedNode?.Type != NodeType.WriteVariable) return;
            SelectedNode.VariableOperations.Remove(current);
        }

        /// <summary>
        /// 确保 Metadata.Variables 为非 null 的 ObservableCollection，并把 JToken 值转为原生类型。
        /// 每次 ClearAll / Load 之后调用，避免 UI 绑定到 null 集合或显示 JToken.ToString() 垃圾值。
        /// </summary>
        private void NormalizeMetadataVariables()
        {
            if (Metadata == null) Metadata = StoryTreeWriter.CreateDefaultMetadata();
            if (Metadata.Variables == null)
            {
                Metadata.Variables = new ObservableCollection<StoryVariable>();
                return;
            }
            if (Metadata.Variables is not ObservableCollection<StoryVariable>)
            {
                var rebuilt = new ObservableCollection<StoryVariable>(Metadata.Variables.Where(v => v != null));
                Metadata.Variables = rebuilt;
            }
            // 修复 JToken → 原生类型
            for (int i = 0; i < Metadata.Variables.Count; i++)
            {
                var v = Metadata.Variables[i];
                if (v == null) continue;
                if (v.Default is JToken jt)
                {
                    switch (jt.Type)
                    {
                        case JTokenType.Integer:
                            long lv = jt.ToObject<long>();
                            v.Default = (lv >= int.MinValue && lv <= int.MaxValue) ? (int)lv : lv;
                            break;
                        case JTokenType.Float:
                            v.Default = jt.ToObject<float>();
                            break;
                        case JTokenType.Boolean:
                            v.Default = jt.ToObject<bool>();
                            break;
                        case JTokenType.Null:
                        case JTokenType.Undefined:
                            v.Default = "";
                            break;
                        default:
                            v.Default = jt.ToString();
                            break;
                    }
                }
                // 兼容：Name/Type 若从旧 JSON 反序列化为字段默认值，避免空白
                if (string.IsNullOrWhiteSpace(v.Type)) v.Type = "int";
            }
        }

        /// <summary>添加一个默认变量（节点执行前已存在的变量）</summary>
        public void AddDefaultVariable()
        {
            NormalizeMetadataVariables();
            Metadata.Variables.Add(new StoryVariable());
        }

        /// <summary>移除指定的默认变量</summary>
        public void RemoveDefaultVariable(StoryVariable v)
        {
            if (v == null) return;
            NormalizeMetadataVariables();
            Metadata.Variables.Remove(v);
        }

        // ======================================================================
        //  连线操作
        // ======================================================================

        /// <summary>从某个输出端口开始连线</summary>
        public void BeginConnection(ConnectorViewModel source, Point cursorCanvasPos)
        {
            if (source == null || source.Direction != ConnectorDirection.Output)
            {
                Debug.WriteLine($"[CONN] BeginConnection REJECTED: sourceNull={source == null}, dir={source?.Direction}");
                return;
            }
            Debug.WriteLine($"[CONN] BeginConnection: source=#{source.Node?.Id}, cursor={cursorCanvasPos}");
            IsDrawingConnection = true;
            PendingSource = source;
            PendingEndPoint = cursorCanvasPos;
        }

        /// <summary>拖拽过程中更新临时终点</summary>
        public void UpdatePendingConnection(Point cursorCanvasPos)
        {
            if (!IsDrawingConnection) return;
            PendingEndPoint = cursorCanvasPos;
        }

        /// <summary>在输入端口完成连线</summary>
        public bool EndConnection(ConnectorViewModel target)
        {
            Debug.WriteLine($"[CONN] EndConnection ENTER: target={(target == null ? "null" : $"#{target.Node?.Id}.{target.Direction}")}, isDrawing={IsDrawingConnection}, hasPending={PendingSource != null}");
            if (!IsDrawingConnection || PendingSource == null)
            {
                Debug.WriteLine("[CONN] EndConnection: not drawing or no pending source → return false");
                return false;
            }
            if (target == null || target.Direction != ConnectorDirection.Input)
            {
                Debug.WriteLine($"[CONN] EndConnection: target invalid (null={target == null}, dir={target?.Direction}) → cancel");
                CancelConnection();
                return false;
            }
            if (target.Node == PendingSource.Node)
            {
                Debug.WriteLine("[CONN] EndConnection: same node → cancel");
                CancelConnection();
                return false;
            }
            // 防止重复连线
            if (Connections.Any(c => c.Source == PendingSource && c.Target == target))
            {
                Debug.WriteLine("[CONN] EndConnection: duplicate → cancel");
                CancelConnection();
                return false;
            }
            // 输入端口允许多个来源；此处不限制
            Connections.Add(new ConnectionViewModel(PendingSource, target));
            Debug.WriteLine($"[CONN] EndConnection: SUCCESS #{PendingSource.Node.Id} → #{target.Node.Id}");

            // 同时写入 TargetId 字段（PlayerChoice / If）
            var srcNode = PendingSource.Node;
            if (srcNode.Type == NodeType.PlayerChoice)
            {
                int idx = PendingSource.BranchIndex;
                if (idx >= 0 && idx < srcNode.PlayerChoiceBranches.Count)
                    srcNode.PlayerChoiceBranches[idx].TargetId = target.Node.Id;
                else if (idx == srcNode.PlayerChoiceBranches.Count) // timeout
                    srcNode.TimeoutTarget = target.Node.Id;
            }
            else if (srcNode.Type == NodeType.If)
            {
                int idx = PendingSource.BranchIndex;
                if (idx >= 0 && idx < srcNode.IfBranches.Count)
                    srcNode.IfBranches[idx].TargetId = target.Node.Id;
            }

            StatusMessage = $"已连接 #{PendingSource.Node.Id} → #{target.Node.Id}";
            CancelConnection();
            return true;
        }

        public void CancelConnection()
        {
            Debug.WriteLine($"[CONN] CancelConnection (was drawing={IsDrawingConnection}, hadSource={PendingSource != null})");
            IsDrawingConnection = false;
            PendingSource = null;
        }

        public void RemoveConnection(ConnectionViewModel conn)
        {
            if (conn == null) return;
            ClearTargetIdForConnection(conn);
            Connections.Remove(conn);
        }

        /// <summary>
        /// 删除与指定端口相关的所有连线（Source 或 Target 为该端口）。
        /// 同时清除源节点（PlayerChoice / If）的 TargetId 字段，保持 JSON 数据一致。
        /// </summary>
        public void RemoveConnectionsForConnector(ConnectorViewModel connector)
        {
            if (connector == null) return;
            int removed = 0;
            for (int i = Connections.Count - 1; i >= 0; i--)
            {
                var c = Connections[i];
                if (c.Source == connector || c.Target == connector)
                {
                    ClearTargetIdForConnection(c);
                    Connections.RemoveAt(i);
                    removed++;
                }
            }
            if (removed > 0)
                StatusMessage = $"已删除端口 #{connector.Node?.Id}.{connector.Direction} 上的 {removed} 条连线";
            else
                StatusMessage = "该端口上没有连线";
        }

        /// <summary>
        /// 清除连线对应的源节点 TargetId 字段（PlayerChoice 的 choiceTarget / timeoutTarget，If 的 targets）。
        /// 模组运行时通过这些字段而非 edges 来决定 PlayerChoice / If 的跳转目标，因此删除连线时必须同步清除。
        /// </summary>
        private void ClearTargetIdForConnection(ConnectionViewModel conn)
        {
            var srcNode = conn.Source?.Node;
            var tgtNode = conn.Target?.Node;
            if (srcNode == null || tgtNode == null) return;
            string targetId = tgtNode.Id;
            var srcConn = conn.Source!;

            if (srcNode.Type == NodeType.PlayerChoice)
            {
                int idx = srcConn.BranchIndex;
                if (idx >= 0 && idx < srcNode.PlayerChoiceBranches.Count)
                {
                    if (srcNode.PlayerChoiceBranches[idx].TargetId == targetId)
                        srcNode.PlayerChoiceBranches[idx].TargetId = "";
                }
                else if (idx == srcNode.PlayerChoiceBranches.Count)
                {
                    if (srcNode.TimeoutTarget == targetId)
                        srcNode.TimeoutTarget = "";
                }
            }
            else if (srcNode.Type == NodeType.If)
            {
                int idx = srcConn.BranchIndex;
                if (idx >= 0 && idx < srcNode.IfBranches.Count)
                {
                    if (srcNode.IfBranches[idx].TargetId == targetId)
                        srcNode.IfBranches[idx].TargetId = "";
                }
            }
        }

        // ======================================================================
        //  JSON ↔ 编辑器节点 导入导出
        // ======================================================================

        public void LoadFromJsonFile(string filePath)
        {
            var root = JsonTreeReader.ReadJsonFile<StoryTreeRoot>(filePath);

            // 尝试加载对应的布局文件（与故事 JSON 同目录，扩展名替换为 .layout.json）
            // 若不存在则 layout 为 null，LoadFromStoryTreeRoot 会回退到自动布局
            string layoutPath = NodeLayoutStore.GetLayoutFilePath(filePath);
            var layout = NodeLayoutStore.Load(layoutPath);

            LoadFromStoryTreeRoot(root, layout);

            // 应用画布视图状态（缩放/平移）
            if (layout?.View != null)
            {
                Zoom = layout.View.Zoom;
                PanOffset = new Point(layout.View.OffsetX, layout.View.OffsetY);
            }

            // 记录当前文件路径，使后续 Ctrl+S 可直接覆盖保存而无需再次选择
            CurrentFilePath = filePath;

            StatusMessage = $"已加载：{Path.GetFileName(filePath)}，共 {Nodes.Count} 个节点，{Connections.Count} 条连线";
        }

        /// <summary>
        /// 让画布视口居中显示指定 ID 的节点。
        /// 打开 JSON 后调用：保留 layout 中保存的缩放级别，但把平移偏移改为以该节点为中心。
        /// 公式：screen = canvas * Zoom + Offset
        ///   => viewportCenter = nodeCenter * Zoom + Offset
        ///   => Offset = viewportCenter - nodeCenter * Zoom
        /// </summary>
        /// <param name="nodeId">要居中显示的节点 ID（如 "1"）</param>
        /// <param name="viewportWidth">ZoomableCanvas 视口宽度</param>
        /// <param name="viewportHeight">ZoomableCanvas 视口高度</param>
        /// <returns>是否成功（节点不存在则返回 false，调用方可保留已加载的偏移）</returns>
        public bool CenterOnNode(string nodeId, double viewportWidth, double viewportHeight)
        {
            if (string.IsNullOrEmpty(nodeId)) return false;
            var node = Nodes.FirstOrDefault(n => n.Id == nodeId);
            if (node == null) return false;

            // 节点中心点在画布坐标系中的位置
            double cx = node.Location.X + node.Size.Width / 2.0;
            double cy = node.Location.Y + node.Size.Height / 2.0;

            double offsetX = viewportWidth / 2.0 - cx * Zoom;
            double offsetY = viewportHeight / 2.0 - cy * Zoom;

            PanOffset = new Point(offsetX, offsetY);
            return true;
        }

        /// <summary>
        /// 从 StoryTreeRoot 构建编辑器节点。
        /// </summary>
        /// <param name="root">故事树根对象</param>
        /// <param name="layout">
        /// 可选的节点布局数据。若提供且包含某节点 ID 的位置，则使用该位置；
        /// 否则回退到自动级联布局。
        /// </param>
        public void LoadFromStoryTreeRoot(StoryTreeRoot root, NodeLayoutFile layout = null)
        {
            ClearAll();
            if (root?.Metadata != null)
                Metadata = root.Metadata;
            NormalizeMetadataVariables();

            if (root?.Nodes == null) return;

            var idToVM = new Dictionary<string, NodeViewModel>();

            int x = 100, y = 80;
            foreach (var raw in root.Nodes)
            {
                var vm = NodeViewModel.CreateDefault(TreeNodeLoader.ParseNodeType(raw.Type), raw.Id);
                PopulateNodeFromRaw(vm, raw);

                // 优先使用布局文件中的位置；否则使用自动级联布局
                if (layout?.Nodes != null && layout.Nodes.TryGetValue(raw.Id, out var pos))
                {
                    vm.Location = new Point(pos.X, pos.Y);
                }
                else
                {
                    vm.Location = new Point(x, y);
                    x += 280;
                    if (x > 1200) { x = 100; y += 260; }
                }

                Nodes.Add(vm);
                idToVM[vm.Id] = vm;
            }

            // 连线：根据 Edges 创建连接
            if (root.Edges != null)
            {
                foreach (var edge in root.Edges)
                {
                    if (!idToVM.TryGetValue(edge.Source, out var src)) continue;
                    if (!idToVM.TryGetValue(edge.Target, out var tgt)) continue;
                    if (tgt.Inputs.Count == 0) continue;

                    ConnectorViewModel srcConn = FindBestOutputConnector(src, edge.Target);
                    var tgtConn = tgt.Inputs[0];
                    if (srcConn == null) continue;

                    // 避免重复
                    if (Connections.Any(c => c.Source == srcConn && c.Target == tgtConn)) continue;
                    Connections.Add(new ConnectionViewModel(srcConn, tgtConn));
                }
            }
        }

        /// <summary>根据目标节点 ID 反推源节点应使用哪一个输出连接器</summary>
        private ConnectorViewModel FindBestOutputConnector(NodeViewModel src, string targetId)
        {
            switch (src.Type)
            {
                case NodeType.PlayerChoice:
                    // 遍历 PlayerChoiceBranches 的 TargetId
                    for (int i = 0; i < src.PlayerChoiceBranches.Count; i++)
                    {
                        if (src.PlayerChoiceBranches[i].TargetId == targetId &&
                            i < src.Outputs.Count) return src.Outputs[i];
                    }
                    // 否则可能是超时输出
                    if (src.TimeoutTarget == targetId && src.Outputs.Count > 0)
                        return src.Outputs[src.Outputs.Count - 1];
                    return src.Outputs.FirstOrDefault();

                case NodeType.If:
                    for (int i = 0; i < src.IfBranches.Count; i++)
                    {
                        if (src.IfBranches[i].TargetId == targetId &&
                            i < src.Outputs.Count) return src.Outputs[i];
                    }
                    return src.Outputs.FirstOrDefault();

                default:
                    return src.Outputs.FirstOrDefault();
            }
        }

        private static void PopulateNodeFromRaw(NodeViewModel vm, StoryNodeRaw raw)
        {
            var type = vm.Type;
            switch (type)
            {
                case NodeType.AliyaMessage:
                    vm.AliyaText = TreeNodeLoader.GetValue<string>(raw.Data, "text") ?? "";
                    break;

                case NodeType.SetHeartRate:
                    vm.SetHeartRateValue = TreeNodeLoader.GetValue<int>(raw.Data, "baseHeartRate");
                    break;

                case NodeType.ChangeBGM:
                    vm.ChangeBgmName = TreeNodeLoader.GetValue<string>(raw.Data, "bgmName") ?? "";
                    break;

                case NodeType.WaitTime:
                    vm.WaitTimeValue = TreeNodeLoader.GetValue<float>(raw.Data, "time");
                    break;

                case NodeType.PlayerChoice:
                    vm.PlayerChoiceBranches.Clear();
                    var texts = TreeNodeLoader.GetListValue<string>(raw.Data, "choiceText");
                    var conds = TreeNodeLoader.GetListValue<string>(raw.Data, "choiceCondition");
                    var tgts = TreeNodeLoader.GetListValue<string>(raw.Data, "choiceTarget");
                    int count = Math.Max(Math.Max(texts.Count, conds.Count), tgts.Count);
                    for (int i = 0; i < count; i++)
                    {
                        vm.PlayerChoiceBranches.Add(new PlayerChoiceBranch
                        {
                            ChoiceText = i < texts.Count ? texts[i] ?? "" : "",
                            ChoiceCondition = i < conds.Count ? conds[i] ?? "" : "true",
                            TargetId = i < tgts.Count ? tgts[i] ?? "" : ""
                        });
                    }
                    vm.TimeoutTime = TreeNodeLoader.GetValue<float>(raw.Data, "timeoutTime");
                    vm.TimeoutTarget = TreeNodeLoader.GetValue<string>(raw.Data, "timeoutTarget") ?? "";
                    vm.RefreshConnectors();
                    break;

                case NodeType.WriteVariable:
                    vm.VariableOperations.Clear();
                    var opsRaw = TreeNodeLoader.GetListValue<Newtonsoft.Json.Linq.JObject>(raw.Data, "operations");
                    foreach (var jo in opsRaw)
                    {
                        vm.VariableOperations.Add(new VariableOperation
                        {
                            VariableName = TreeNodeLoader.GetValue<string>(jo, "variableName") ?? "",
                            OperationExpression = TreeNodeLoader.GetValue<string>(jo, "operationExpression") ?? ""
                        });
                    }
                    break;

                case NodeType.If:
                    vm.IfBranches.Clear();
                    var cs = TreeNodeLoader.GetListValue<string>(raw.Data, "conditions");
                    var ts = TreeNodeLoader.GetListValue<string>(raw.Data, "targets");
                    int n = Math.Max(cs.Count, ts.Count);
                    for (int i = 0; i < n; i++)
                    {
                        vm.IfBranches.Add(new IfBranch
                        {
                            Condition = i < cs.Count ? cs[i] ?? "" : "true",
                            TargetId = i < ts.Count ? ts[i] ?? "" : ""
                        });
                    }
                    vm.RefreshConnectors();
                    break;
            }
        }

        public void SaveToJsonFile(string filePath)
        {
            var root = BuildStoryTreeRoot();
            StoryTreeWriter.Save(root, filePath);

            // 同时保存节点布局文件（独立于故事 JSON，仅记录画布上的位置和视图状态）
            string layoutPath = NodeLayoutStore.GetLayoutFilePath(filePath);
            var layout = BuildNodeLayoutFile();
            NodeLayoutStore.Save(layout, layoutPath);

            // 记录保存路径，使后续 Ctrl+S 可直接覆盖保存
            CurrentFilePath = filePath;

            StatusMessage = $"已保存：{Path.GetFileName(filePath)}";
        }

        /// <summary>
        /// 根据当前画布上的节点位置和视图状态构建布局文件对象
        /// </summary>
        /// <returns>用于序列化的 NodeLayoutFile</returns>
        private NodeLayoutFile BuildNodeLayoutFile()
        {
            var layout = new NodeLayoutFile
            {
                View = new CanvasViewState
                {
                    Zoom = Zoom,
                    OffsetX = PanOffset.X,
                    OffsetY = PanOffset.Y
                }
            };
            foreach (var n in Nodes)
            {
                if (string.IsNullOrEmpty(n.Id)) continue;
                layout.Nodes[n.Id] = new NodeLayoutEntry
                {
                    X = n.Location.X,
                    Y = n.Location.Y
                };
            }
            return layout;
        }

        public StoryTreeRoot BuildStoryTreeRoot()
        {
            // 节点
            var rawNodes = Nodes.Select(n =>
            {
                var raw = new StoryNodeRaw
                {
                    Id = n.Id,
                    Type = n.Type.ToString()
                };
                switch (n.Type)
                {
                    case NodeType.AliyaMessage:
                        raw.Data = new Newtonsoft.Json.Linq.JObject { ["text"] = n.AliyaText ?? "" };
                        break;
                    case NodeType.SetHeartRate:
                        raw.Data = new Newtonsoft.Json.Linq.JObject { ["baseHeartRate"] = n.SetHeartRateValue };
                        break;
                    case NodeType.ChangeBGM:
                        raw.Data = new Newtonsoft.Json.Linq.JObject { ["bgmName"] = n.ChangeBgmName ?? "" };
                        break;
                    case NodeType.WaitTime:
                        raw.Data = new Newtonsoft.Json.Linq.JObject { ["time"] = n.WaitTimeValue };
                        break;
                    case NodeType.PlayerChoice:
                        var pct = new Newtonsoft.Json.Linq.JArray();
                        var pcc = new Newtonsoft.Json.Linq.JArray();
                        var pctg = new Newtonsoft.Json.Linq.JArray();
                        foreach (var b in n.PlayerChoiceBranches)
                        {
                            pct.Add(b.ChoiceText ?? "");
                            pcc.Add(b.ChoiceCondition ?? "");
                            pctg.Add(b.TargetId ?? "");
                        }
                        raw.Data = new Newtonsoft.Json.Linq.JObject
                        {
                            ["choiceText"] = pct,
                            ["choiceCondition"] = pcc,
                            ["choiceTarget"] = pctg,
                            ["timeoutTime"] = n.TimeoutTime,
                            ["timeoutTarget"] = n.TimeoutTarget ?? ""
                        };
                        break;
                    case NodeType.WriteVariable:
                        var arr = new Newtonsoft.Json.Linq.JArray();
                        foreach (var op in n.VariableOperations)
                        {
                            arr.Add(new Newtonsoft.Json.Linq.JObject
                            {
                                ["variableName"] = op.VariableName ?? "",
                                ["operationExpression"] = op.OperationExpression ?? ""
                            });
                        }
                        raw.Data = new Newtonsoft.Json.Linq.JObject { ["operations"] = arr };
                        break;
                    case NodeType.If:
                        var cArr = new Newtonsoft.Json.Linq.JArray();
                        var tArr = new Newtonsoft.Json.Linq.JArray();
                        foreach (var b in n.IfBranches)
                        {
                            cArr.Add(b.Condition ?? "");
                            tArr.Add(b.TargetId ?? "");
                        }
                        raw.Data = new Newtonsoft.Json.Linq.JObject
                        {
                            ["conditions"] = cArr,
                            ["targets"] = tArr
                        };
                        break;
                    default:
                        raw.Data = new Newtonsoft.Json.Linq.JObject();
                        break;
                }
                return raw;
            }).ToList();

            // 边：优先从 ConnectionVMs 构建；同时 TargetId 字段也写入 data 中
            var edges = new List<StoryEdge>();
            foreach (var conn in Connections)
            {
                if (conn.Source?.Node == null || conn.Target?.Node == null) continue;
                edges.Add(new StoryEdge
                {
                    Source = conn.Source.Node.Id,
                    Target = conn.Target.Node.Id
                });
            }

            return new StoryTreeRoot
            {
                Metadata = Metadata ?? StoryTreeWriter.CreateDefaultMetadata(),
                Nodes = rawNodes,
                Edges = edges
            };
        }
    }
}
