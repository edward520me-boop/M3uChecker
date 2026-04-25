namespace M3uChecker.Models;

/// <summary>
/// 验证状态枚举
/// </summary>
public enum ValidationStatus
{
    /// <summary>
    /// 有效/成功
    /// </summary>
    Valid,

    /// <summary>
    /// 无效/失败
    /// </summary>
    Invalid,

    /// <summary>
    /// 无法访问
    /// </summary>
    Unreachable,

    /// <summary>
    /// 超时
    /// </summary>
    Timeout,

    /// <summary>
    /// 未知状态
    /// </summary>
    Unknown
}

/// <summary>
/// 验证结果模型
/// </summary>
public class ValidationResult
{
    /// <summary>
    /// 关联的频道
    /// </summary>
    public M3uChannel Channel { get; set; } = null!;

    /// <summary>
    /// 验证状态
    /// </summary>
    public ValidationStatus Status { get; set; }

    /// <summary>
    /// 状态消息
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// 响应时间（毫秒）
    /// </summary>
    public long ResponseTimeMs { get; set; }

    /// <summary>
    /// HTTP 状态码（如果适用）
    /// </summary>
    public int? HttpStatusCode { get; set; }

    /// <summary>
    /// 错误详情
    /// </summary>
    public string? Error { get; set; }

    /// <summary>
    /// 播放测试结果
    /// </summary>
    public bool? IsPlayable { get; set; }

    /// <summary>
    /// 播放测试错误
    /// </summary>
    public string? PlayError { get; set; }

    public override string ToString()
    {
        var statusIcon = Status switch
        {
            ValidationStatus.Valid => "✓",
            ValidationStatus.Invalid => "✗",
            ValidationStatus.Unreachable => "!",
            ValidationStatus.Timeout => "⏱",
            _ => "?"
        };

        return $"{statusIcon} [{Status}] {Channel.Name} - {Message}";
    }
}
