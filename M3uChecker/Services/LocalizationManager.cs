using System.Globalization;
using System.Windows;

namespace M3uChecker.Services;

/// <summary>
/// 应用程序本地化管理器，支持中英文切换，并根据系统语言自动初始化。
/// </summary>
public class LocalizationManager
{
    public static readonly LocalizationManager Instance = new();

    /// <summary>
    /// 语言切换时触发（UI 线程）。
    /// </summary>
    public static event EventHandler? LanguageChanged;

    public bool IsChinese { get; private set; } = true;

    private static readonly Dictionary<string, (string Zh, string En)> Strings = new()
    {
        // 状态文字
        ["Status_Valid"]         = ("在线",     "Online"),
        ["Status_Invalid"]       = ("离线",     "Offline"),
        ["Status_Timeout"]       = ("超时",     "Timeout"),
        ["Status_Unreachable"]   = ("不可达",   "Unreachable"),
        ["Status_Unknown"]       = ("未检查",   "Unchecked"),

        // 状态消息
        ["Msg_Ready"]            = ("就绪 — 请打开 M3U/M3U8 文件或输入 URL",
                                    "Ready — Open an M3U/M3U8 file or enter a URL"),
        ["Msg_Parsing"]          = ("正在解析播放列表...",   "Parsing playlist..."),
        ["Msg_Downloading"]      = ("正在下载播放列表...",   "Downloading playlist..."),
        ["Msg_Loaded"]           = ("已载入 {0} 个频道",     "Loaded {0} channels"),
        ["Msg_LoadFailed"]       = ("载入失败: {0}",         "Load failed: {0}"),
        ["Msg_StartValidating"]  = ("开始验证 {0} 个频道...", "Starting validation of {0} channels..."),
        ["Msg_Validating"]       = ("验证中 ({0}/{1}) — 在线: {2}  离线: {3}",
                                    "Validating ({0}/{1}) — Online: {2}  Offline: {3}"),
        ["Msg_Done"]             = ("验证完成 — 在线: {0}  离线: {1}  超时/不可达: {2}",
                                    "Done — Online: {0}  Offline: {1}  Timeout/Unreachable: {2}"),
        ["Msg_Stopped"]          = ("验证已停止",            "Validation stopped"),
        ["Msg_Playing"]          = ("正在播放: {0}",         "Playing: {0}"),
        ["Msg_PlayFailed"]       = ("无法启动: {0}",         "Cannot start: {0}"),
        ["Msg_VlcFailed"]        = ("LibVLC 初始化失败: {0}", "LibVLC init failed: {0}"),
        ["Msg_Saved"]            = ("已保存 {0} 个在线频道到 {1}", "Saved {0} online channels to {1}"),
        ["Msg_SaveFailed"]       = ("保存失败: {0}",         "Save failed: {0}"),
        ["Msg_NoOnline"]         = ("没有在线频道可保存，请先验证",
                                    "No online channels to save — please validate first"),

        // 对话框
        ["Dialog_OpenTitle"]     = ("选择 M3U/M3U8 文件",  "Select M3U/M3U8 File"),
        ["Dialog_OpenFilter"]    = ("M3U 播放列表 (*.m3u;*.m3u8)|*.m3u;*.m3u8|所有文件 (*.*)|*.*",
                                    "M3U Playlist (*.m3u;*.m3u8)|*.m3u;*.m3u8|All Files (*.*)|*.*"),
        ["Dialog_SaveTitle"]     = ("保存在线频道", "Save Online Channels"),
        ["Dialog_SaveFilter"]    = ("M3U 播放列表 (*.m3u)|*.m3u|M3U8 播放列表 (*.m3u8)|*.m3u8",
                                    "M3U Playlist (*.m3u)|*.m3u|M3U8 Playlist (*.m3u8)|*.m3u8"),

        // 状态栏格式
        ["Fmt_TotalChannels"]    = ("共 {0} 个频道", "{0} Channels"),
        ["Fmt_OnlineCount"]      = ("在线: {0}",     "Online: {0}"),
        ["Fmt_OfflineCount"]     = ("离线: {0}",     "Offline: {0}"),
        ["Fmt_CheckedCount"]     = ("已检查: {0}",   "Checked: {0}"),
    };

    /// <summary>
    /// 获取指定键的当前语言字符串。
    /// </summary>
    public string Get(string key)
        => Strings.TryGetValue(key, out var v) ? (IsChinese ? v.Zh : v.En) : key;

    /// <summary>
    /// 获取并格式化指定键的字符串。
    /// </summary>
    public string Format(string key, params object[] args)
        => string.Format(Get(key), args);

    /// <summary>
    /// 切换到对立语言。
    /// </summary>
    public void Toggle() => SetLanguage(!IsChinese);

    /// <summary>
    /// 设置语言（true = 中文，false = 英文）并刷新 UI 资源字典。
    /// </summary>
    public void SetLanguage(bool chinese)
    {
        if (IsChinese == chinese) return;
        IsChinese = chinese;
        ApplyResourceDictionary();
        LanguageChanged?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>
    /// 根据系统 UI 语言初始化（不触发 LanguageChanged 事件）。
    /// 应在 App.OnStartup 中、MainWindow 创建之前调用。
    /// </summary>
    public void InitFromSystemLanguage()
    {
        IsChinese = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
        ApplyResourceDictionary();
    }

    private static void ApplyResourceDictionary()
    {
        var uri = new Uri(
            Instance.IsChinese
                ? "Resources/Strings.zh-CN.xaml"
                : "Resources/Strings.en-US.xaml",
            UriKind.Relative);

        var dict   = new ResourceDictionary { Source = uri };
        var merged = Application.Current.Resources.MergedDictionaries;
        if (merged.Count > 0)
            merged[0] = dict;
        else
            merged.Add(dict);
    }
}
