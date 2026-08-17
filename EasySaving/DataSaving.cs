using eXtensiveStoryLine;
using System;
using System.IO;
using System.Xml.Serialization;

namespace EasySaving
{
	public static class DataSaving
	{
		private static SavingInfo info => SavingInfo.Instance;

		/// <summary>
		/// 检查各数据是否有效
		/// </summary>
		public static void CheckValidCall()
		{
			if (info == null)
				throw new InfoInstanceMissingException();
		}

		/// <summary>
		/// 通过相对路径获取文件的绝对路径
		/// 允许使用folder1/folder2/file的格式
		/// </summary>
		public static string GetFilePath(string relativeFilePath)
		{
			CheckValidCall();
			if (string.IsNullOrEmpty(relativeFilePath))
				throw new ArgumentException("相对文件路径不能为空");
			
			// 验证路径安全性，防止路径遍历攻击
			if (relativeFilePath.Contains("..") || relativeFilePath.StartsWith(".") || Path.IsPathRooted(relativeFilePath))
				throw new ArgumentException("无效的文件路径，不允许使用绝对路径或上级目录引用");
			
			string[] strs = relativeFilePath.Split('/');
			string path = info.Folder;
			for (int i = 0; i < strs.Length; i++)
				path = Path.Combine(path, strs[i]);

			string ext = Path.GetExtension(path);
            if (string.IsNullOrEmpty(ext))
				path = Path.ChangeExtension(path, info.Ext);
            return path;
        }

		/// <summary>
		/// 检查文件是否存在
		/// </summary>
		public static bool FileExists(string fileName)
		{
			CheckValidCall();
			return File.Exists(GetFilePath(fileName));
		}

		/// <summary>
		/// 保存文件
		/// </summary>
		public static void Save(SavingPack pack, string relativeFilePath)
		{
			CheckValidCall();

			string path = GetFilePath(relativeFilePath);

			var dir = Path.GetDirectoryName(path);
			if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
				Directory.CreateDirectory(dir);

			SavingTemp t = new SavingTemp(pack);
			var serializer = new XmlSerializer(typeof(SavingTemp));
			using (var writer = new StreamWriter(path))
			{
				try
				{
					serializer.Serialize(writer, t);
				}
				catch (Exception ex)
				{
					QLog.Log(ex.ToString(), UnityEngine.LogType.Error);
				}
			}
		}

		/// <summary>
		/// 读取文件
		/// </summary>
		public static SavingPack Load(string relativeFilePath, bool returnNullWhenNotExist = false)
		{
			CheckValidCall();

			try
			{
				string path = GetFilePath(relativeFilePath);
				if (!File.Exists(path))
					if (!returnNullWhenNotExist)
						throw new DirectoryNotFoundException();
					else
						return null;
				
				var serializer = new XmlSerializer(typeof(SavingTemp));
				using (var reader = new StreamReader(path))
				{
					SavingTemp t = (SavingTemp)serializer.Deserialize(reader);
					return t.ToSavingPack();
				}
			}
			catch (Exception e)
			{
				QLog.Log(e.ToString(), UnityEngine.LogType.Error);
				if (returnNullWhenNotExist)
					return null;
				return new SavingPack();
			}
		}

        /// <summary>
        /// 删除文件
        /// </summary>
        public static void Delete(string relativeFilePath)
        {
            CheckValidCall();
            try
            {
                string path = GetFilePath(relativeFilePath);
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception ex)
            {
                QLog.Log(ex.ToString(), UnityEngine.LogType.Error);
            }
        }
    }
}