using System;
using System.Collections.Generic;
using System.IO;
using OverallTK.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace eXtensiveStoryLine.MusicManagement
{
    public static class ExternalMusicManager
    {
        private const string ExternalMusicFolderName = "TRSMod";
        private static readonly Dictionary<string, AudioClip> _cachedClips = new Dictionary<string, AudioClip>();
        private static readonly Dictionary<string, string> _filePathCache = new Dictionary<string, string>();

        public static string ExternalMusicPath => Path.Combine(Application.dataPath, ExternalMusicFolderName);

        public static bool HasExternalMusic(string musicId)
        {
            if (_cachedClips.ContainsKey(musicId))
                return true;

            if (_filePathCache.ContainsKey(musicId))
                return _filePathCache[musicId] != null;

            string path = FindMusicFile(musicId);
            _filePathCache[musicId] = path;
            return path != null;
        }

        public static string GetMusicFilePath(string musicId)
        {
            if (_filePathCache.TryGetValue(musicId, out string cachedPath))
                return cachedPath;

            string path = FindMusicFile(musicId);
            _filePathCache[musicId] = path;
            return path;
        }

        public static AudioClip LoadMusic(string musicId)
        {
            if (_cachedClips.TryGetValue(musicId, out AudioClip cachedClip))
                return cachedClip;

            string filePath = GetMusicFilePath(musicId);
            if (string.IsNullOrEmpty(filePath))
                return null;

            AudioClip clip = LoadAudioClipFromFile(filePath);
            if (clip != null)
            {
                _cachedClips[musicId] = clip;
                QLog.Info($"[ExternalMusicManager] 成功加载外部音乐: {musicId}", "Music");
            }
            else
            {
                QLog.Error($"[ExternalMusicManager] 加载外部音乐失败: {musicId}", "Music");
            }

            return clip;
        }

        private static string FindMusicFile(string musicId)
        {
            if (!Directory.Exists(ExternalMusicPath))
                return null;

            string searchPattern = $"{musicId}.mp3";
            string[] files = Directory.GetFiles(ExternalMusicPath, searchPattern, SearchOption.AllDirectories);

            if (files.Length > 0)
                return files[0];

            return null;
        }

        private static AudioClip LoadAudioClipFromFile(string filePath)
        {
            try
            {
                using (UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip("file://" + filePath, AudioType.MPEG))
                {
                    www.SendWebRequest();
                    while (!www.isDone) { }

                    if (www.result != UnityWebRequest.Result.Success)
                    {
                        QLog.Error($"[ExternalMusicManager] UnityWebRequest 加载失败: {www.error}", "Music");
                        return null;
                    }

                    return DownloadHandlerAudioClip.GetContent(www);
                }
            }
            catch (Exception e)
            {
                QLog.Error($"[ExternalMusicManager] 加载音频文件异常: {e.Message}", "Music");
                return null;
            }
        }

        public static void PlayMusicDirect(AudioClip clip)
        {
            AudioMgr audioMgr = SingletonMono<AudioMgr>.GetInstance();
            if (audioMgr == null)
                return;

            audioMgr.ChangeBGMusic("");

            System.Reflection.FieldInfo bgmField = typeof(AudioMgr).GetField("backgroundMusic", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (bgmField != null)
            {
                AudioSource bgmSource = bgmField.GetValue(audioMgr) as AudioSource;
                if (bgmSource != null)
                {
                    bgmSource.clip = clip;
                    bgmSource.volume = audioMgr.BGMVolume;
                    bgmSource.Play();
                }
            }
        }

        public static void ClearCache()
        {
            foreach (var clip in _cachedClips.Values)
            {
                if (clip != null)
                {
                    UnityEngine.Object.Destroy(clip);
                }
            }
            _cachedClips.Clear();
            _filePathCache.Clear();
        }

        public static void ClearCache(string musicId)
        {
            if (_cachedClips.TryGetValue(musicId, out AudioClip clip))
            {
                if (clip != null)
                {
                    UnityEngine.Object.Destroy(clip);
                }
                _cachedClips.Remove(musicId);
            }
            _filePathCache.Remove(musicId);
        }

        public static List<string> GetAllExternalMusicIds()
        {
            List<string> ids = new List<string>();
            if (!Directory.Exists(ExternalMusicPath))
                return ids;

            string[] files = Directory.GetFiles(ExternalMusicPath, "*.mp3", SearchOption.AllDirectories);
            foreach (string file in files)
            {
                string fileName = Path.GetFileNameWithoutExtension(file);
                ids.Add(fileName);
            }

            return ids;
        }
    }
}