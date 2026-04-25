using LibVLCSharp.Shared;
using M3uChecker.Models;

namespace M3uChecker.Services;

/// <summary>
/// 媒体播放服务（基于 LibVLCSharp），管理 LibVLC 实例和 MediaPlayer
/// </summary>
public class PlaybackTester : IDisposable
{
    private LibVLC? _libVlc;
    private MediaPlayer? _mediaPlayer;
    private Media? _currentMedia;
    private bool _disposed;

    /// <summary>
    /// LibVLC 实例（供 VideoView 等控件使用）
    /// </summary>
    public LibVLC? LibVlc => _libVlc;

    /// <summary>
    /// MediaPlayer 实例（供 VideoView 绑定）
    /// </summary>
    public MediaPlayer? MediaPlayer => _mediaPlayer;

    /// <summary>
    /// 是否已初始化
    /// </summary>
    public bool IsInitialized => _libVlc != null && _mediaPlayer != null;

    /// <summary>
    /// 初始化 LibVLC 和 MediaPlayer
    /// </summary>
    public void Initialize(params string[] libVlcOptions)
    {
        if (_disposed) return;

        Core.Initialize();
        _libVlc = new LibVLC(enableDebugLogs: false, options: libVlcOptions ?? Array.Empty<string>());
        _mediaPlayer = new MediaPlayer(_libVlc);
    }

    /// <summary>
    /// 播放指定频道（使用持久化 MediaPlayer，可在 VideoView 中显示）
    /// </summary>
    public bool Play(M3uChannel channel)
    {
        if (_libVlc == null || _mediaPlayer == null)
            return false;

        if (string.IsNullOrWhiteSpace(channel.Url))
            return false;

        _mediaPlayer.Stop();

        // 释放旧 Media
        _currentMedia?.Dispose();

        var fromType = IsNetworkUrl(channel.Url) ? FromType.FromLocation : FromType.FromPath;
        _currentMedia = new Media(_libVlc, channel.Url, fromType);
        _mediaPlayer.Media = _currentMedia;

        return _mediaPlayer.Play();
    }

    /// <summary>
    /// 停止播放
    /// </summary>
    public void Stop()
    {
        _mediaPlayer?.Stop();
    }

    /// <summary>
    /// 判断是否为网络 URL
    /// </summary>
    private static bool IsNetworkUrl(string url) =>
        url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
        url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
        url.StartsWith("rtsp://", StringComparison.OrdinalIgnoreCase) ||
        url.StartsWith("rtp://", StringComparison.OrdinalIgnoreCase) ||
        url.StartsWith("udp://", StringComparison.OrdinalIgnoreCase) ||
        url.StartsWith("mms://", StringComparison.OrdinalIgnoreCase);

    public void Dispose()
    {
        if (_disposed) return;

        _mediaPlayer?.Stop();
        _currentMedia?.Dispose();
        _mediaPlayer?.Dispose();
        _libVlc?.Dispose();

        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
