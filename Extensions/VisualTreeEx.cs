using System.Collections.Generic;
using Avalonia;
using Avalonia.VisualTree;

namespace ExlStoryLineEditor.Extensions
{
    /// <summary>可视化树遍历扩展方法</summary>
    public static class VisualTreeEx
    {
        public static IEnumerable<T> FindVisualChildrenOfType<T>(this Visual visual)
            where T : Visual
        {
            if (visual == null) yield break;
            foreach (var child in visual.GetVisualChildren())
            {
                if (child is T t) yield return t;
                if (child is Visual vChild)
                {
                    foreach (var grand in vChild.FindVisualChildrenOfType<T>())
                        yield return grand;
                }
            }
        }
    }
}
