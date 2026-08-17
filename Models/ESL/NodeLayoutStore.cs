using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace ExlStoryLineEditor.ESL
{
    /// <summary>
    /// 单个节点在画布上的位置信息
    /// </summary>
    public class NodeLayoutEntry
    {
        /// <summary>节点左上角在画布坐标系下的 X</summary>
        public double X { get; set; }

        /// <summary>节点左上角在画布坐标系下的 Y</summary>
        public double Y { get; set; }
    }

    /// <summary>
    /// 画布视图状态（缩放与平移），独立于故事线本身保存
    /// </summary>
    public class CanvasViewState
    {
        public double Zoom { get; set; } = 1.0;
        public double OffsetX { get; set; }
        public double OffsetY { get; set; }
    }

    /// <summary>
    /// 布局文件根对象：节点 ID → 位置；以及画布视图状态。
    /// 该文件独立于故事线 JSON，仅保存编辑器视图层信息。
    /// </summary>
    public class NodeLayoutFile
    {
        /// <summary>节点 ID 到画布位置的映射</summary>
        public Dictionary<string, NodeLayoutEntry> Nodes { get; set; } = new Dictionary<string, NodeLayoutEntry>();

        /// <summary>画布视图状态（缩放/平移）</summary>
        public CanvasViewState View { get; set; } = new CanvasViewState();
    }

    /// <summary>
    /// 节点布局文件读写工具。
    /// 文件命名规则：将故事 JSON 文件路径的扩展名替换为 ".layout.json"，
    /// 例如 "story.json" → "story.layout.json"。
    /// </summary>
    public static class NodeLayoutStore
    {
        /// <summary>
        /// 默认序列化设置：缩进格式 + camelCase 属性名，与 StoryTreeWriter 保持一致
        /// </summary>
        private static readonly JsonSerializerSettings _settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore,
            ContractResolver = new CamelCasePropertyNamesContractResolver()
        };

        /// <summary>
        /// 根据故事 JSON 文件路径推导对应的布局文件路径。
        /// 将原扩展名替换为 ".layout.json"。
        /// </summary>
        /// <param name="storyJsonPath">故事 JSON 文件绝对路径</param>
        /// <returns>布局文件绝对路径</returns>
        public static string GetLayoutFilePath(string storyJsonPath)
        {
            if (string.IsNullOrEmpty(storyJsonPath))
            {
                return storyJsonPath;
            }
            return Path.ChangeExtension(storyJsonPath, ".layout.json");
        }

        /// <summary>
        /// 从指定路径读取布局文件。若文件不存在则返回 null（视为无布局数据，由调用方回退到默认布局）。
        /// </summary>
        /// <param name="layoutFilePath">布局文件路径</param>
        /// <returns>反序列化后的布局对象；文件不存在时返回 null</returns>
        public static NodeLayoutFile Load(string layoutFilePath)
        {
            if (string.IsNullOrEmpty(layoutFilePath) || !File.Exists(layoutFilePath))
            {
                return null;
            }
            string json = File.ReadAllText(layoutFilePath);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }
            return JsonConvert.DeserializeObject<NodeLayoutFile>(json);
        }

        /// <summary>
        /// 将布局数据保存到指定路径。若目录不存在则自动创建。
        /// </summary>
        /// <param name="layout">布局对象</param>
        /// <param name="layoutFilePath">目标文件路径</param>
        public static void Save(NodeLayoutFile layout, string layoutFilePath)
        {
            if (string.IsNullOrEmpty(layoutFilePath))
            {
                return;
            }
            string dir = Path.GetDirectoryName(layoutFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            string json = JsonConvert.SerializeObject(layout ?? new NodeLayoutFile(), _settings);
            File.WriteAllText(layoutFilePath, json);
        }
    }
}
