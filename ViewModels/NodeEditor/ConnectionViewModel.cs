using System;
using ReactiveUI;

namespace ExlStoryLineEditor.ViewModels.NodeEditor
{
    /// <summary>
    /// 连接线 ViewModel：连接两个节点连接器的边
    /// </summary>
    public class ConnectionViewModel : ViewModelBase
    {
        private ConnectorViewModel _source;
        private ConnectorViewModel _target;

        public ConnectorViewModel Source
        {
            get => _source;
            set => this.RaiseAndSetIfChanged(ref _source, value);
        }

        public ConnectorViewModel Target
        {
            get => _target;
            set => this.RaiseAndSetIfChanged(ref _target, value);
        }

        public ConnectionViewModel()
        {
        }

        public ConnectionViewModel(ConnectorViewModel source, ConnectorViewModel target)
        {
            Source = source ?? throw new ArgumentNullException(nameof(source));
            Target = target ?? throw new ArgumentNullException(nameof(target));
        }
    }
}
