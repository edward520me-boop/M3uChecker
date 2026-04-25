using System.IO;
using System.Net.Http;
using System.Net.Sockets;
using M3uChecker.Models;

namespace M3uChecker.Services;

/// <summary>
/// 播放列表验证服务 — 使用 HTTP GET（读取响应头即可）+ TCP fallback
/// 超时、并发、重试均可在每次调用时指定。
/// </summary>
public class PlaylistValidator : IDisposable
{
    private readonly HttpClient _httpClient;

    public PlaylistValidator()
    {
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = true,
            MaxAutomaticRedirections = 3,
            ServerCertificateCustomValidationCallback = (_, _, _, _) => true
        };
        // Use infinite timeout on HttpClient; actual timeout is controlled
        // per-request via a linked CancellationTokenSource.
        _httpClient = new HttpClient(handler) { Timeout = System.Threading.Timeout.InfiniteTimeSpan };
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation(
            "User-Agent", "VLC/3.0.21 LibVLC/3.0.21");
    }

    /// <summary>
    /// 并发验证一组频道，通过 IProgress 实时回报进度。
    /// </summary>
    /// <param name="timeoutSeconds">单次连接超时（秒），默认 2</param>
    /// <param name="maxConcurrency">最大并发线程数，默认 20</param>
    /// <param name="retryCount">失败后重试次数（总尝试 = retryCount），默认 1</param>
    public async Task ValidateChannelsAsync(
        IList<M3uChannel> channels,
        IProgress<ValidationResult>? progress = null,
        CancellationToken cancellationToken = default,
        int timeoutSeconds = 2,
        int maxConcurrency = 20,
        int retryCount = 1)
    {
        var semaphore = new SemaphoreSlim(maxConcurrency, maxConcurrency);

        var tasks = channels.Select(async channel =>
        {
            await semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var result = await ValidateChannelAsync(channel, cancellationToken, timeoutSeconds, retryCount)
                    .ConfigureAwait(false);
                progress?.Report(result);
                return result;
            }
            finally
            {
                semaphore.Release();
            }
        }).ToList();

        await Task.WhenAll(tasks).ConfigureAwait(false);
    }

    public async Task<ValidationResult> ValidateChannelAsync(
        M3uChannel channel,
        CancellationToken cancellationToken = default,
        int timeoutSeconds = 2,
        int retryCount = 1)
    {
        var result = new ValidationResult
        {
            Channel = channel,
            Status  = ValidationStatus.Unknown,
            Message = "检查中..."
        };

        if (string.IsNullOrWhiteSpace(channel.Url))
        {
            result.Status  = ValidationStatus.Invalid;
            result.Message = "URL 为空";
            result.Error   = "URL 为空";
            return result;
        }

        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            if (!Uri.TryCreate(channel.Url, UriKind.Absolute, out var uri))
            {
                result.Status  = ValidationStatus.Invalid;
                result.Message = "无效 URL 格式";
                result.Error   = "无效 URL";
            }
            else if (uri.IsFile)
            {
                result.Status = File.Exists(uri.LocalPath)
                    ? ValidationStatus.Valid : ValidationStatus.Invalid;
                result.Message = result.Status == ValidationStatus.Valid
                    ? "本地文件存在" : "本地文件不存在";
                result.HttpStatusCode = result.Status == ValidationStatus.Valid ? 200 : 404;
            }
            else if (uri.Scheme is "http" or "https")
            {
                await ValidateHttpAsync(channel.Url, result, cancellationToken, timeoutSeconds, retryCount)
                    .ConfigureAwait(false);
            }
            else
            {
                int port = uri.Port > 0 ? uri.Port : GetDefaultPort(uri.Scheme);
                await ValidateTcpAsync(uri.Host, port, result, cancellationToken, timeoutSeconds, retryCount)
                    .ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            result.Status  = ValidationStatus.Unknown;
            result.Message = "已取消";
        }
        catch (Exception ex)
        {
            result.Status  = ValidationStatus.Unknown;
            result.Message = $"检查失败: {ex.Message}";
            result.Error   = ex.Message;
        }

        sw.Stop();
        result.ResponseTimeMs = sw.ElapsedMilliseconds;
        return result;
    }

    // ── HTTP 验证 (with retry) ────────────────────────────────
    private async Task ValidateHttpAsync(
        string url, ValidationResult result, CancellationToken cancellationToken,
        int timeoutSeconds, int retryCount)
    {
        for (int attempt = 0; attempt < retryCount; attempt++)
        {
            if (cancellationToken.IsCancellationRequested) break;

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

            try
            {
                using var request  = new HttpRequestMessage(HttpMethod.Get, url);
                using var response = await _httpClient
                    .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cts.Token)
                    .ConfigureAwait(false);

                int code = (int)response.StatusCode;
                result.HttpStatusCode = code;

                if (code is >= 200 and < 300)
                {
                    result.Status  = ValidationStatus.Valid;
                    result.Message = $"在线 ({code})";
                    return;
                }
                else if (code is >= 300 and < 400)
                {
                    result.Status  = ValidationStatus.Valid;
                    result.Message = $"重定向 ({code})";
                    return;
                }
                else if (code is 401 or 403)
                {
                    result.Status  = ValidationStatus.Valid;
                    result.Message = $"需要认证 ({code})";
                    return;
                }
                else
                {
                    result.Status  = ValidationStatus.Invalid;
                    result.Message = $"离线 ({code})";
                    result.Error   = response.ReasonPhrase;
                    return; // Definitive server error — no retry
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                result.Status  = ValidationStatus.Timeout;
                result.Message = $"超时 ({timeoutSeconds}s)";
            }
            catch (OperationCanceledException)
            {
                result.Status  = ValidationStatus.Unknown;
                result.Message = "已取消";
                return;
            }
            catch (HttpRequestException ex)
            {
                result.Status  = ValidationStatus.Unreachable;
                result.Message = $"无法连接: {ex.Message}";
                result.Error   = ex.Message;
            }

            // Delay before retry
            if (attempt < retryCount - 1 && !cancellationToken.IsCancellationRequested)
            {
                try { await Task.Delay(300, cancellationToken).ConfigureAwait(false); }
                catch (OperationCanceledException) { break; }
            }
        }
    }

    // ── TCP 端口检测 (with retry) ─────────────────────────────
    private async Task ValidateTcpAsync(
        string host, int port, ValidationResult result, CancellationToken cancellationToken,
        int timeoutSeconds, int retryCount)
    {
        for (int attempt = 0; attempt < retryCount; attempt++)
        {
            if (cancellationToken.IsCancellationRequested) break;

            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
                using var client = new TcpClient();
                await client.ConnectAsync(host, port, cts.Token).ConfigureAwait(false);
                result.Status  = ValidationStatus.Valid;
                result.Message = "端口可达";
                return;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                result.Status  = ValidationStatus.Timeout;
                result.Message = $"超时 ({timeoutSeconds}s)";
            }
            catch (OperationCanceledException)
            {
                result.Status  = ValidationStatus.Unknown;
                result.Message = "已取消";
                return;
            }
            catch (Exception ex)
            {
                result.Status  = ValidationStatus.Unreachable;
                result.Message = $"无法连接: {ex.Message}";
                result.Error   = ex.Message;
            }

            if (attempt < retryCount - 1 && !cancellationToken.IsCancellationRequested)
            {
                try { await Task.Delay(300, cancellationToken).ConfigureAwait(false); }
                catch (OperationCanceledException) { break; }
            }
        }
    }

    private static int GetDefaultPort(string scheme) => scheme switch
    {
        "rtsp" => 554,
        "rtmp" => 1935,
        "rtp"  => 5004,
        _      => 80
    };

    public void Dispose() => _httpClient.Dispose();
}