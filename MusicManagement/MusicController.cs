using OverallTK.Generic;
using UnityEngine;

namespace eXtensiveStoryLine.MusicManagement
{
    public static class MusicController
    {
        private static AudioMgr audioMgr => SingletonMono<AudioMgr>.GetInstance();

        public static string CurrentBGMusicId
        {
            get
            {
                if (audioMgr != null)
                {
                    return audioMgr.NowBGMusicId;
                }
                Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法获取当前背景音乐ID");
                return null;
            }
        }

        public static float BGMVolume
        {
            get
            {
                if (audioMgr != null)
                {
                    return audioMgr.BGMVolume;
                }
                Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法获取背景音乐音量");
                return 0f;
            }
            set
            {
                if (audioMgr != null)
                {
                    audioMgr.BGMVolume = Mathf.Clamp01(value);
                }
                else
                {
                    Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法设置背景音乐音量");
                }
            }
        }

        public static float RadioVolume
        {
            get
            {
                if (audioMgr != null)
                {
                    return audioMgr.RadioVolume;
                }
                Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法获取收音机音量");
                return 0f;
            }
            set
            {
                if (audioMgr != null)
                {
                    audioMgr.RadioVolume = Mathf.Clamp01(value);
                }
                else
                {
                    Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法设置收音机音量");
                }
            }
        }

        public static float SoundVolume
        {
            get
            {
                if (audioMgr != null)
                {
                    return audioMgr.SoundVolume;
                }
                Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法获取音效音量");
                return 0f;
            }
            set
            {
                if (audioMgr != null)
                {
                    audioMgr.SoundVolume = Mathf.Clamp01(value);
                }
                else
                {
                    Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法设置音效音量");
                }
            }
        }

        public static bool BGMusicPlayingInBack
        {
            set
            {
                if (audioMgr != null)
                {
                    audioMgr.ChangeIsBgmPlayingInBack(value);
                }
                else
                {
                    Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法设置后台播放");
                }
            }
        }

        public static float BGMAudioModifyVolumePercent
        {
            get
            {
                if (audioMgr != null)
                {
                    return audioMgr.BGMAudioModifyVolumePercent;
                }
                Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法获取背景音乐音量修饰百分比");
                return 0f;
            }
            set
            {
                if (audioMgr != null)
                {
                    audioMgr.BGMAudioModifyVolumePercent = Mathf.Clamp01(value);
                }
                else
                {
                    Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法设置背景音乐音量修饰百分比");
                }
            }
        }

        public static float RadioNoiseModifyVolumePercent
        {
            get
            {
                if (audioMgr != null)
                {
                    return audioMgr.RadioNoiseModifyVolumePercent;
                }
                Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法获取收音机噪音音量修饰百分比");
                return 0f;
            }
            set
            {
                if (audioMgr != null)
                {
                    audioMgr.RadioNoiseModifyVolumePercent = Mathf.Clamp01(value);
                }
                else
                {
                    Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法设置收音机噪音音量修饰百分比");
                }
            }
        }

        public static float RadioMusicModifyVolumePercent
        {
            get
            {
                if (audioMgr != null)
                {
                    return audioMgr.RadioMusicModifyVolumePercent;
                }
                Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法获取收音机音乐音量修饰百分比");
                return 0f;
            }
            set
            {
                if (audioMgr != null)
                {
                    audioMgr.RadioMusicModifyVolumePercent = Mathf.Clamp01(value);
                }
                else
                {
                    Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法设置收音机音乐音量修饰百分比");
                }
            }
        }

        public static float AllRadioAudioModifyVolumePercent
        {
            get
            {
                if (audioMgr != null)
                {
                    return audioMgr.AllRadioAudioModifyVolumePercent;
                }
                Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法获取所有收音机音频音量修饰百分比");
                return 0f;
            }
            set
            {
                if (audioMgr != null)
                {
                    audioMgr.AllRadioAudioModifyVolumePercent = Mathf.Clamp01(value);
                }
                else
                {
                    Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法设置所有收音机音频音量修饰百分比");
                }
            }
        }

        static string lastMusicID = null;

        public static void ChangeBGMusic(string musicId)
        {
            if (musicId == lastMusicID)
                return;
            lastMusicID = musicId;

            if (audioMgr == null)
            {
                Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法切换背景音乐");
                return;
            }

            QLog.Info("切换音乐：" +  musicId);
            bool isOriginalMusic = IsOriginalMusic(musicId);
            if (isOriginalMusic)
            {
                QLog.Info($"[MusicController] 播放原游戏音乐: {musicId}", "Music");
                audioMgr.ChangeBGMusic(musicId);
            }
            else
            {
                bool hasExternalMusic = ExternalMusicManager.HasExternalMusic(musicId);
                if (hasExternalMusic)
                {
                    QLog.Info($"[MusicController] 播放外部音乐: {musicId}", "Music");
                    PlayExternalMusic(musicId);
                }
                else
                {
                    QLog.Warning($"[MusicController] 未找到音乐: {musicId}（原游戏和外部均不存在）", "Music");
                }
            }
        }

        private static bool IsOriginalMusic(string musicId)
        {
            AudioClip clip = ResMgr.Load<AudioClip>(ResourcesPathConfig.MusicPathPrefix + musicId);
            return clip != null;
        }

        private static void PlayExternalMusic(string musicId)
        {
            if (audioMgr == null)
                return;

            AudioClip clip = ExternalMusicManager.LoadMusic(musicId);
            if (clip == null)
                return;

            ExternalMusicManager.PlayMusicDirect(clip);
        }

        public static void PlayBtnClickSound()
        {
            if (audioMgr != null)
            {
                audioMgr.PlayBtnClickSound();
            }
            else
            {
                Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法播放按钮点击音效");
            }
        }

        public static void PlayToggleClickSound()
        {
            if (audioMgr != null)
            {
                audioMgr.PlayToggleClickSound();
            }
            else
            {
                Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法播放开关点击音效");
            }
        }

        public static void PlayMsgSentSound()
        {
            if (audioMgr != null)
            {
                audioMgr.PlayMsgSentSound();
            }
            else
            {
                Debug.LogWarning("[MusicController] AudioMgr实例不存在，无法播放消息发送音效");
            }
        }

        public static void RefreshExternalMusicCache()
        {
            ExternalMusicManager.ClearCache();
            QLog.Info("[MusicController] 已刷新外部音乐缓存", "Music");
        }

        public static System.Collections.Generic.List<string> GetAvailableMusicIds()
        {
            System.Collections.Generic.List<string> ids = new System.Collections.Generic.List<string>();

            string[] originalMusicIds = { "背景", "追逐", "结局", "沙滩", "休憩", "八音盒", "金唱片" };
            foreach (string id in originalMusicIds)
            {
                if (IsOriginalMusic(id))
                    ids.Add(id);
            }

            System.Collections.Generic.List<string> externalIds = ExternalMusicManager.GetAllExternalMusicIds();
            ids.AddRange(externalIds);

            return ids;
        }
    }
}