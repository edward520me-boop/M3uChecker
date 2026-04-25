using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;
using M3uChecker.Models;

namespace M3uChecker.Services;

/// <summary>
/// M3U/M3U8 播放列表解析器
/// </summary>
public class M3uParser
{
    /// <summary>
    /// 从本地文件路径解析 M3U/M3U8 播放列表
    /// </summary>
    public async Task<M3uPlaylist> ParseFromFileAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("文件路径不能为空", nameof(filePath));

        if (!File.Exists(filePath))
            throw new FileNotFoundException("播放列表文件不存在", filePath);

        var playlist = new M3uPlaylist
        {
            Path = filePath,
            IsUrl = false
        };

        // 读取文件内容
        var content = await File.ReadAllTextAsync(filePath, System.Text.Encoding.UTF8);
        playlist.RawContent = content;

        return ParsePlaylist(content, playlist);
    }

    /// <summary>
    /// 从 URL 解析 M3U/M3U8 播放列表
    /// </summary>
    public async Task<M3uPlaylist> ParseFromUrlAsync(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw new ArgumentException("URL 不能为空", nameof(url));

        if (!Uri.IsWellFormedUriString(url, UriKind.Absolute))
            throw new UriFormatException("无效的 URL");

        var playlist = new M3uPlaylist
        {
            Path = url,
            IsUrl = true
        };

        // 下载内容
        using var httpClient = new HttpClient();
        httpClient.Timeout = TimeSpan.FromSeconds(30);

        var content = await httpClient.GetStringAsync(url);
        playlist.RawContent = content;

        return ParsePlaylist(content, playlist);
    }

    /// <summary>
    /// 解析播放列表内容
    /// </summary>
    private M3uPlaylist ParsePlaylist(string content, M3uPlaylist playlist)
    {
        var lines = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var channels = new List<M3uChannel>();
        M3uChannel? currentChannel = null;
        int lineNumber = 0;

        // 检测是否为 HLS 类型
        if (content.Contains("#EXT-X-PLAYLIST-TYPE") ||
            content.Contains("#EXT-X-TARGETDURATION") ||
            content.Contains("#EXT-X-MEDIA-SEQUENCE"))
        {
            playlist.IsHls = true;
        }

        foreach (var line in lines)
        {
            lineNumber++;
            var trimmedLine = line.Trim();

            // 跳过空行（包含只有 \r、空格等的行）
            if (string.IsNullOrWhiteSpace(trimmedLine))
                continue;

            // 跳过 #EXTM3U 标记
            if (trimmedLine.Equals("#EXTM3U", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // 处理 #EXTINF 标签
            if (trimmedLine.StartsWith("#EXTINF:", StringComparison.OrdinalIgnoreCase))
            {
                currentChannel = new M3uChannel
                {
                    LineNumber = lineNumber,
                    PlaylistPath = playlist.Path
                };

                // 解析扩展属性
                var extInfContent = trimmedLine.Substring(8); // 移除 "#EXTINF:"
                // 最多分割为2部分，防止频道名称中的逗号被截断
                var commaIndex = extInfContent.IndexOf(',');

                if (commaIndex >= 0)
                {
                    var attributesPart = extInfContent.Substring(0, commaIndex);
                    var namePart = extInfContent.Substring(commaIndex + 1);

                    // 解析属性
                    currentChannel.Name = namePart.Trim();

                    // 解析 tvg-name, tvg-logo, group-title 等属性
                    var attributePatterns = _attributeRegex.Matches(attributesPart);
                    foreach (Match match in attributePatterns)
                    {
                        var key = match.Groups[1].Value;
                        var value = match.Groups[2].Value;
                        currentChannel.ExtendedAttributes[key] = value;
                    }
                }
                else
                {
                    // 只有时长，没有名称
                    currentChannel.Name = "Unknown";
                }

                continue;
            }

            // 处理 #EXTVLCOPT 标签（VLC 扩展选项）
            if (trimmedLine.StartsWith("#EXTVLCOPT:", StringComparison.OrdinalIgnoreCase))
            {
                if (currentChannel != null)
                {
                    var option = trimmedLine.Substring(11);
                    var optionParts = option.Split('=', StringSplitOptions.RemoveEmptyEntries);
                    if (optionParts.Length == 2)
                    {
                        currentChannel.ExtendedAttributes[$"extvlcopt:{optionParts[0]}"] = optionParts[1];
                    }
                }
                continue;
            }

            // 如果是普通行，视为 URL
            if (!trimmedLine.StartsWith("#", StringComparison.OrdinalIgnoreCase))
            {
                if (currentChannel != null)
                {
                    // 检查 URL 非空才添加
                    if (!string.IsNullOrWhiteSpace(trimmedLine))
                    {
                        currentChannel.Url = trimmedLine;
                        channels.Add(currentChannel);
                    }
                    currentChannel = null;
                }
                else if (!string.IsNullOrWhiteSpace(trimmedLine))
                {
                    // 没有 #EXTINF 的 URL，可能是简单的播放列表，用 URL 路径末段作名称
                    var guessedName = Uri.TryCreate(trimmedLine, UriKind.Absolute, out var u)
                        ? System.IO.Path.GetFileNameWithoutExtension(u.AbsolutePath)
                        : trimmedLine;
                    channels.Add(new M3uChannel
                    {
                        Name = string.IsNullOrWhiteSpace(guessedName) ? trimmedLine : guessedName,
                        Url = trimmedLine,
                        LineNumber = lineNumber,
                        PlaylistPath = playlist.Path
                    });
                }
            }
        }

        playlist.Channels = channels;
        return playlist;
    }

    /// <summary>
    /// 验证 M3U 文件格式是否有效
    /// </summary>
    public (bool IsValid, string Message) ValidateFormat(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return (false, "内容为空");

        if (!content.StartsWith("#EXTM3U", StringComparison.OrdinalIgnoreCase))
            return (false, "缺少 #EXTM3U 头部标记");

        var lines = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        int channelCount = 0;
        int extInfCount = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();

            if (line.Equals("#EXTM3U", StringComparison.OrdinalIgnoreCase))
                continue;

            if (line.StartsWith("#EXTINF:", StringComparison.OrdinalIgnoreCase))
            {
                extInfCount++;

                // 检查下一行是否存在 URL
                if (i + 1 >= lines.Length)
                    return (false, $"第 {i + 1} 行: #EXTINF 后缺少 URL");

                var nextLine = lines[i + 1].Trim();
                if (nextLine.StartsWith("#", StringComparison.OrdinalIgnoreCase))
                    return (false, $"第 {i + 1} 行: #EXTINF 后应跟 URL，但找到的是 {nextLine}");

                channelCount++;
                continue;
            }

            if (line.StartsWith("#EXTVLCOPT:", StringComparison.OrdinalIgnoreCase))
                continue;

            // 其他以 # 开头的行视为注释或扩展标签，忽略
            if (line.StartsWith("#", StringComparison.OrdinalIgnoreCase))
                continue;

            // 非注释行，应该是 URL
            if (!Uri.IsWellFormedUriString(line, UriKind.RelativeOrAbsolute))
            {
                // URL 格式可能不标准，不在此处严格检查
            }
        }

        if (channelCount == 0)
            return (false, "未找到任何频道");

        return (true, $"格式有效，共 {channelCount} 个频道");
    }

    // 解析 EXTINF 属性，匹配 key="value" 格式（属性名支持连字符，如 tvg-name）
    private static readonly Regex _attributeRegex = new(@"([\w-]+)=""([^""]*)""", RegexOptions.Compiled | RegexOptions.CultureInvariant);
}
