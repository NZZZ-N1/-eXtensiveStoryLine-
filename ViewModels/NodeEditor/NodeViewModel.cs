using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive;
using Avalonia;
using ReactiveUI;
using ExlStoryLineEditor.ESL;

namespace ExlStoryLineEditor.ViewModels.NodeEditor
{
    /// <summary>
    /// 编辑器节点 ViewModel：画布上的一个可拖拽节点
    /// 聚合：位置、尺寸、节点数据（ESL.TreeNode 等价）、输入/输出连接器
    /// </summary>
    public class NodeViewModel : ViewModelBase
    {
        private string _id;
        private NodeType _type;
        private Point _location;
        private Size _size;
        private bool _isSelected;

        // 节点数据
        private string _aliyaText;
        private int _setHeartRateValue;
        private string _changeBgmName;
        private float _waitTimeValue;
        private float _timeoutTime;
        private string _timeoutTarget;

        // PlayerChoice 分支列表
        public ObservableCollection<PlayerChoiceBranch> PlayerChoiceBranches { get; } = new ObservableCollection<PlayerChoiceBranch>();

        // WriteVariable 操作列表
        public ObservableCollection<VariableOperation> VariableOperations { get; } = new ObservableCollection<VariableOperation>();

        // If 条件/目标列表
        public ObservableCollection<IfBranch> IfBranches { get; } = new ObservableCollection<IfBranch>();

        public ObservableCollection<ConnectorViewModel> Inputs { get; } = new ObservableCollection<ConnectorViewModel>();
        public ObservableCollection<ConnectorViewModel> Outputs { get; } = new ObservableCollection<ConnectorViewModel>();

        public string Id
        {
            get => _id;
            set => this.RaiseAndSetIfChanged(ref _id, value);
        }

        public NodeType Type
        {
            get => _type;
            set => this.RaiseAndSetIfChanged(ref _type, value);
        }

        /// <summary>画布坐标下节点左上角位置</summary>
        public Point Location
        {
            get => _location;
            set => this.RaiseAndSetIfChanged(ref _location, value);
        }

        public Size Size
        {
            get => _size;
            set => this.RaiseAndSetIfChanged(ref _size, value);
        }

        public bool IsSelected
        {
            get => _isSelected;
            set => this.RaiseAndSetIfChanged(ref _isSelected, value);
        }

        // ---------- 各类型专属字段 ----------
        public string AliyaText
        {
            get => _aliyaText;
            set => this.RaiseAndSetIfChanged(ref _aliyaText, value);
        }

        public int SetHeartRateValue
        {
            get => _setHeartRateValue;
            set => this.RaiseAndSetIfChanged(ref _setHeartRateValue, value);
        }

        public string ChangeBgmName
        {
            get => _changeBgmName;
            set => this.RaiseAndSetIfChanged(ref _changeBgmName, value);
        }

        public float WaitTimeValue
        {
            get => _waitTimeValue;
            set => this.RaiseAndSetIfChanged(ref _waitTimeValue, value);
        }

        public float TimeoutTime
        {
            get => _timeoutTime;
            set => this.RaiseAndSetIfChanged(ref _timeoutTime, value);
        }

        public string TimeoutTarget
        {
            get => _timeoutTarget;
            set => this.RaiseAndSetIfChanged(ref _timeoutTarget, value);
        }

        /// <summary>供 UI 显示的标题</summary>
        public string DisplayTitle => $"{Type} #{Id}";

        public NodeViewModel()
        {
            Size = new Size(240, 160);

            AddPlayerChoiceBranchCommand = ReactiveCommand.Create(() =>
            {
                PlayerChoiceBranches.Add(new PlayerChoiceBranch());
                RefreshConnectors();
            });
            RemovePlayerChoiceBranchCommand = ReactiveCommand.Create<PlayerChoiceBranch>(b =>
            {
                if (b != null && PlayerChoiceBranches.Count > 1)
                {
                    PlayerChoiceBranches.Remove(b);
                    RefreshConnectors();
                }
            });
            AddIfBranchCommand = ReactiveCommand.Create(() =>
            {
                IfBranches.Add(new IfBranch());
                RefreshConnectors();
            });
            RemoveIfBranchCommand = ReactiveCommand.Create<IfBranch>(b =>
            {
                if (b != null && IfBranches.Count > 1)
                {
                    IfBranches.Remove(b);
                    RefreshConnectors();
                }
            });
            AddVariableOpCommand = ReactiveCommand.Create(() =>
            {
                VariableOperations.Add(new VariableOperation());
            });
            RemoveVariableOpCommand = ReactiveCommand.Create<VariableOperation>(o =>
            {
                if (o != null) VariableOperations.Remove(o);
            });
        }

        // ---------- 列表增删命令（供 UI 绑定） ----------
        public ReactiveCommand<Unit, Unit> AddPlayerChoiceBranchCommand { get; }
        public ReactiveCommand<PlayerChoiceBranch, Unit> RemovePlayerChoiceBranchCommand { get; }
        public ReactiveCommand<Unit, Unit> AddIfBranchCommand { get; }
        public ReactiveCommand<IfBranch, Unit> RemoveIfBranchCommand { get; }
        public ReactiveCommand<Unit, Unit> AddVariableOpCommand { get; }
        public ReactiveCommand<VariableOperation, Unit> RemoveVariableOpCommand { get; }

        /// <summary>
        /// 根据节点类型初始化默认的连接器结构
        /// </summary>
        public void RefreshConnectors()
        {
            Inputs.Clear();
            Outputs.Clear();

            // 所有类型（包括起始节点）都有输入端口，便于连线
            Inputs.Add(new ConnectorViewModel(this, ConnectorDirection.Input, "In"));

            switch (Type)
            {
                case NodeType.PlayerChoice:
                    for (int i = 0; i < PlayerChoiceBranches.Count; i++)
                    {
                        Outputs.Add(new ConnectorViewModel(this, ConnectorDirection.Output,
                            $"选项{i + 1}", i));
                    }
                    Outputs.Add(new ConnectorViewModel(this, ConnectorDirection.Output, "Timeout",
                        PlayerChoiceBranches.Count));
                    break;

                case NodeType.If:
                    for (int i = 0; i < IfBranches.Count; i++)
                    {
                        Outputs.Add(new ConnectorViewModel(this, ConnectorDirection.Output,
                            $"分支{i + 1}", i));
                    }
                    break;

                default:
                    // AliyaMessage / WriteVariable / SetHeartRate / ChangeBGM / WaitTime
                    Outputs.Add(new ConnectorViewModel(this, ConnectorDirection.Output, "Out"));
                    break;
            }
        }

        public static NodeViewModel CreateDefault(NodeType type, string id)
        {
            var node = new NodeViewModel
            {
                Id = id,
                Type = type,
                AliyaText = "",
                SetHeartRateValue = 60,
                ChangeBgmName = "",
                WaitTimeValue = 0f,
                TimeoutTime = -1f,
                TimeoutTarget = ""
            };

            switch (type)
            {
                case NodeType.PlayerChoice:
                    node.PlayerChoiceBranches.Add(new PlayerChoiceBranch());
                    break;
                case NodeType.If:
                    node.IfBranches.Add(new IfBranch());
                    node.IfBranches.Add(new IfBranch { TargetId = "" });
                    break;
            }

            node.RefreshConnectors();
            return node;
        }
    }

    /// <summary>PlayerChoice 一个选项的分支数据</summary>
    public class PlayerChoiceBranch : ReactiveObject
    {
        private string _choiceText = "";
        private string _choiceCondition = "true";
        private string _targetId = "";

        public string ChoiceText
        {
            get => _choiceText;
            set => this.RaiseAndSetIfChanged(ref _choiceText, value);
        }
        public string ChoiceCondition
        {
            get => _choiceCondition;
            set => this.RaiseAndSetIfChanged(ref _choiceCondition, value);
        }
        public string TargetId
        {
            get => _targetId;
            set => this.RaiseAndSetIfChanged(ref _targetId, value);
        }
    }

    /// <summary>If 节点的一个条件分支</summary>
    public class IfBranch : ReactiveObject
    {
        private string _condition = "true";
        private string _targetId = "";

        public string Condition
        {
            get => _condition;
            set => this.RaiseAndSetIfChanged(ref _condition, value);
        }
        public string TargetId
        {
            get => _targetId;
            set => this.RaiseAndSetIfChanged(ref _targetId, value);
        }
    }
}
