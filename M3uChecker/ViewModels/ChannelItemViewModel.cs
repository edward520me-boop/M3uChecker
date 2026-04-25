using System.ComponentModel;
using System.Runtime.CompilerServices;
using M3uChecker.Models;
using M3uChecker.Services;

namespace M3uChecker.ViewModels;

/// <summary>
/// 统一频道行视图模型：包含频道信息 + 实时验证状态，用于 DataGrid 绑定
/// </summary>
public class ChannelItemViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public ChannelItemViewModel(M3uChannel channel)
    {
        Channel = channel;
    }

    public M3uChannel Channel { get; }

    // ── 原始 M3U 序号（用于按文件顺序排序）──
    public int OriginalIndex { get; set; }

    // ── 频道基本信息（从 Channel 透传）──
    public string Name  => Channel.Name;
    public string Url   => Channel.Url;
    public string Group => Channel.Group;
    public string Logo  => Channel.Logo;

    public string Server
    {
        get
        {
            if (Uri.TryCreate(Channel.Url, UriKind.Absolute, out var uri))
                return uri.Port > 0 ? $"{uri.Host}:{uri.Port}" : uri.Host;
            return string.Empty;
        }
    }

    // ── 选中复选框 ──
    private bool _isChecked;
    public bool IsChecked
    {
        get => _isChecked;
        set { _isChecked = value; OnPropertyChanged(); }
    }

    // ── 验证状态 ──
    private ValidationStatus _status = ValidationStatus.Unknown;
    public ValidationStatus Status
    {
        get => _status;
        set
        {
            _status = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(IsOnline));
        }
    }

    public bool IsOnline => _status == ValidationStatus.Valid;

    public string StatusText => _status switch
    {
        ValidationStatus.Valid       => LocalizationManager.Instance.Get("Status_Valid"),
        ValidationStatus.Invalid     => LocalizationManager.Instance.Get("Status_Invalid"),
        ValidationStatus.Timeout     => LocalizationManager.Instance.Get("Status_Timeout"),
        ValidationStatus.Unreachable => LocalizationManager.Instance.Get("Status_Unreachable"),
        ValidationStatus.Unknown     => LocalizationManager.Instance.Get("Status_Unknown"),
        _                            => LocalizationManager.Instance.Get("Status_Unknown")
    };

    /// <summary>当语言切换时由 MainViewModel 调用，以刷新绑定的状态文字。</summary>
    public void NotifyStatusTextChanged() => OnPropertyChanged(nameof(StatusText));

    private string _message = string.Empty;
    public string Message
    {
        get => _message;
        set { _message = value; OnPropertyChanged(); }
    }

    private long _responseTimeMs;
    public long ResponseTimeMs
    {
        get => _responseTimeMs;
        set { _responseTimeMs = value; OnPropertyChanged(); }
    }

    private int? _httpStatusCode;
    public int? HttpStatusCode
    {
        get => _httpStatusCode;
        set { _httpStatusCode = value; OnPropertyChanged(); }
    }

    /// <summary>从 ValidationResult 更新状态字段</summary>
    public void ApplyResult(ValidationResult result)
    {
        Status        = result.Status;
        Message       = result.Message;
        ResponseTimeMs = result.ResponseTimeMs;
        HttpStatusCode = result.HttpStatusCode;
    }

    /// <summary>重置为未检查状态</summary>
    public void ResetStatus()
    {
        Status         = ValidationStatus.Unknown;
        Message        = string.Empty;
        ResponseTimeMs = 0;
        HttpStatusCode = null;
    }
}