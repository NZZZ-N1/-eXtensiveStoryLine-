using System;
using System.Reactive.Subjects;
using Avalonia;
using ReactiveUI;

namespace ExlStoryLineEditor.ViewModels.NodeEditor
{
    public enum ConnectorDirection
    {
        Input,
        Output
    }

    /// <summary>
    /// 节点连接器（端口）ViewModel：表示节点左侧的输入端口或右侧的输出端口
    /// </summary>
    public class ConnectorViewModel : ViewModelBase
    {
        private string _title;
        private Point _position;
        private bool _isHighlighted;

        public NodeViewModel Node { get; }
        public ConnectorDirection Direction { get; }

        /// <summary>分支索引：PlayerChoice 的第N个选项、If 的第N个 condition</summary>
        public int BranchIndex { get; }

        public string Title
        {
            get => _title;
            set => this.RaiseAndSetIfChanged(ref _title, value);
        }

        /// <summary>
        /// 在画布坐标空间中的连接器中心位置（相对于画布原点，不随节点位置变化）
        /// 由 NodeView 渲染后更新
        /// </summary>
        public Point Position
        {
            get => _position;
            set => this.RaiseAndSetIfChanged(ref _position, value);
        }

        public bool IsHighlighted
        {
            get => _isHighlighted;
            set => this.RaiseAndSetIfChanged(ref _isHighlighted, value);
        }

        public ConnectorViewModel(NodeViewModel node, ConnectorDirection direction, string title, int branchIndex = 0)
        {
            Node = node ?? throw new ArgumentNullException(nameof(node));
            Direction = direction;
            Title = title;
            BranchIndex = branchIndex;
        }
    }
}
