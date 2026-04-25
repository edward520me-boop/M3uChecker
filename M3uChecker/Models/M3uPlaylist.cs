namespace M3uChecker.Models;

/// <summary>
/// 表示一个 M3U/M3U8 播放列表
/// </summary>
public class M3uPlaylist
{
    /// <summary>
    /// 播放列表文件路径或 URL
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// 是否为 URL 来源
    /// </summary>
    public bool IsUrl { get; set; }

    /// <summary>
    /// 播放列表标题（从 #EXT-X-PLAYLIST-TYPE 或其他元数据提取）
    /// </summary>
    public string? Title { get; set; }

    /// <summary>
    /// 播放列表长度（频道数量）
    /// </summary>
    public int ChannelCount => Channels.Count;

    /// <summary>
    /// 播放列表中的频道列表
    /// </summary>
    public List<M3uChannel> Channels { get; set; } = new();

    /// <summary>
    /// 是否为 HLS (M3U8) 播放列表
    /// </summary>
    public bool IsHls { get; set; }

    /// <summary>
    /// 解析器原始内容
    /// </summary>
    public string RawContent { get; set; } = string.Empty;
}
