using eXtensiveStoryLine.ESL;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eXtensiveStoryLine.EslExecutor
{
    /// <summary>
    /// 剧情树管理器，负责从JSON文件加载剧情数据并构建树形结构
    /// </summary>
    public static class StoryLineTree
    {
        /// <summary>
        /// 构建后的剧情树根节点
        /// </summary>
        public static TreeNode rootTreeNode { get; private set; }

        /// <summary>
        /// 原始的剧情树数据根对象
        /// </summary>
        public static StoryTreeRoot storyTree { get; private set; }

        /// <summary>
        /// 静态构造函数，在类首次使用时自动加载并构建剧情树
        /// </summary>
        static StoryLineTree()
        {
            QLog.Info("尝试读取Json文件");
            try
            {
                StoryTreeRoot root = JsonTreeReader.ReadFromTRSMod<StoryTreeRoot>();
                if (root == null)
                {
                    QLog.Error("ReadFromTRSMod returned null");
                    return;
                }

                TreeNode tree = TreeNodeLoader.BuildTree(root);
                if (tree == null)
                {
                    QLog.Error("BuildTree returned null");
                    return;
                }

                rootTreeNode = tree;
                storyTree = root;

                //QLog.Info(JsonTreeReader.TreeNodeToString(tree));
            }
            catch (DirectoryNotFoundException ex)
            {
                QLog.Error("TRSMod directory not found: " + ex.Message);
            }
            catch (FileNotFoundException ex)
            {
                QLog.Error("JSON file not found: " + ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                QLog.Error("Multiple JSON files found: " + ex.Message);
            }
            catch (JsonReaderException ex)
            {
                QLog.Error("JSON parse error: " + ex.Message);
            }
            catch (Exception ex)
            {
                QLog.Error("Unknown error in Start_TestJson: " + ex.Message);
                QLog.Error("Stack trace: " + ex.StackTrace);
            }

            InitializeVariables();
        }

        public static void InitializeVariables(StoryTreeRoot data = null)
        {
            if (data == null)
                data = storyTree;
            if (data == null)
                return;

            LinkedList<(string, object)> list = new LinkedList<(string, object)>();
            foreach (StoryVariable i in data.Metadata.Variables)
            {
                list.AddLast((i.Name, i.Default));
            }
            VariableManager.SetAllVariables(list.ToArray());
        }

        /// <summary>
        /// 通过节点ID从剧情树中查找节点
        /// </summary>
        /// <param name="id">要查找的节点ID</param>
        /// <returns>找到的节点，未找到返回null</returns>
        public static TreeNode Find(string id)
        {
            if (string.IsNullOrEmpty(id) || rootTreeNode == null)
            {
                return null;
            }

            return FindRecursive(rootTreeNode, id, new HashSet<string>());
        }

        /// <summary>
        /// 递归查找节点，支持循环检测
        /// </summary>
        /// <param name="node">当前节点</param>
        /// <param name="id">目标节点ID</param>
        /// <param name="visited">已访问节点ID集合（用于循环检测）</param>
        /// <returns>找到的节点，未找到返回null</returns>
        private static TreeNode FindRecursive(TreeNode node, string id, HashSet<string> visited)
        {
            if (node == null)
            {
                return null;
            }

            if (visited.Contains(node.Id))
            {
                return null;
            }

            visited.Add(node.Id);

            if (node.Id == id)
            {
                return node;
            }

            if (node.Children != null)
            {
                foreach (var child in node.Children)
                {
                    TreeNode found = FindRecursive(child, id, visited);
                    if (found != null)
                    {
                        return found;
                    }
                }
            }

            return null;
        }
    }
}