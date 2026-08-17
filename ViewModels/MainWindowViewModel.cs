using ExlStoryLineEditor.ViewModels.NodeEditor;

namespace ExlStoryLineEditor.ViewModels
{
    public class MainWindowViewModel : ViewModelBase
    {
        public NodeEditorViewModel Editor { get; } = new();
    }
}
