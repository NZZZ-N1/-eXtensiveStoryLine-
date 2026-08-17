using OverallTK.Generic;

public static class INFO
{
    #region 插件相关
    public const string MOD_GUI = "eXtensiveStoryLine";
    public const string MOD_NAME = "eXtensiveStoryLine";
    public const string MOD_VERSION = "1.0.0";
    #endregion

    #region 存档相关
    public const string SaveFileName = "StoryLine";
    public const string SaveKey = "Value";
    public const string SaveFolderName = "eXtensiveStoryLineSaving";
    public const string SaveFileExtension = "rsd";
    #endregion

    #region 时间阈值
    public const float TimeThreshold_1_1 = 3f;
    #endregion

    #region 心率设置
    public const int BaseHeartRate = 60;
    #endregion

    /// <summary>
    /// 所有剧情段的文件后缀（包括.）
    /// </summary>
    public const string kStoryLineFileExt = ".txt";

    public static string PlayerName
    {
        get
        {
            var playerData = SingletonMono<DataMgr>.GetInstance().LoadPlayerData();
            if (playerData.variableArrayTable.ToDicTable().stringVariables.TryGetValue("name", out var name))
                return name ?? "&ERROR&";
            return "PLAYER";
        }
    }
}