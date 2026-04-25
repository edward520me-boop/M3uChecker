namespace M3uChecker.Models;

/// <summary>
/// 表示 M3U 播放列表中的一个频道/流
/// </summary>
public class M3uChannel
{
    /// <summary>
    /// 频道名称
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 流 URL
    /// </summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// 播放列表文件路径
    /// </summary>
    public string PlaylistPath { get; set; } = string.Empty;

    /// <summary>
    /// 行号（在播放列表中的位置）
    /// </summary>
    public int LineNumber { get; set; }

    /// <summary>
    /// 扩展属性（如 tvg-name, tvg-logo, group-title 等）
    /// </summary>
    public Dictionary<string, string> ExtendedAttributes { get; set; } = new();

    /// <summary>频道分组（group-title）</summary>
    public string Group => ExtendedAttributes.GetValueOrDefault("group-title", "");

    /// <summary>台标 URL（tvg-logo）</summary>
    public string Logo => ExtendedAttributes.GetValueOrDefault("tvg-logo", "");

    /// <summary>TVG 名称（tvg-name）</summary>
    public string TvgName => ExtendedAttributes.GetValueOrDefault("tvg-name", "");

    /// <summary>
    /// 是否有效
    /// </summary>
    public bool IsValid { get; set; } = true;

    /// <summary>
    /// 无效原因
    /// </summary>
    public string? InvalidReason { get; set; }
}
