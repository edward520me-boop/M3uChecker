using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Windows.Data;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using LibVLCSharp.Shared;
using M3uChecker.Helpers;
using M3uChecker.Models;
using M3uChecker.Services;

namespace M3uChecker.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly M3uParser _parser = new();
    private readonly PlaylistValidator _validator = new();
    private readonly PlaybackTester _playbackTester = new();

    private readonly ObservableCollection<ChannelItemViewModel> _allChannels = new();
    private readonly ICollectionView _filteredView;
    private CancellationTokenSource? _validationCts;

    // Fast O(1) lookup avoids per-progress-tick LINQ scans
    private Dictionary<M3uChannel, ChannelItemViewModel> _channelLookup = new();

    public MainViewModel()
    {
        _filteredView = CollectionViewSource.GetDefaultView(_allChannels);
        _filteredView.Filter = FilterChannel;

        BrowseFileCommand    = new RelayCommand(async _ => await BrowseAndLoadAsync());
        LoadFileCommand      = new RelayCommand(async _ => await LoadFileAsync(), _ => CanLoad);
        LoadUrlCommand       = new RelayCommand(async _ => await LoadUrlAsync(), _ => CanLoadUrl);
        CheckAllCommand      = new RelayCommand(async _ => await CheckChannelsAsync(CheckMode.All), _ => CanCheck);
        CheckSelectedCommand = new RelayCommand(async _ => await CheckChannelsAsync(CheckMode.Selected), _ => CanCheckSelected);
        StopCheckCommand     = new RelayCommand(_ => StopCheck());
        PlayCommand          = new RelayCommand(_ => PlaySelected(), _ => CanPlay);
        StopPlayCommand      = new RelayCommand(_ => _playbackTester.Stop());
        SaveCommand          = new RelayCommand(_ => SaveOnlineChannels(), _ => _allChannels.Any());
        SelectAllCommand     = new RelayCommand(_ => SetAllChecked(true));
        SelectNoneCommand    = new RelayCommand(_ => SetAllChecked(false));
        RestoreOrderCommand  = new RelayCommand(_ => RestoreOriginalOrder(), _ => _allChannels.Count > 0);

        StatusMessage = "就绪 — 请打开 M3U/M3U8 文件或输入 URL";
    }

    // ── 绑定属性 ─────────────────────────────────────────────

    public ICollectionView FilteredChannels => _filteredView;

    private string _filePath = string.Empty;
    public string FilePath
    {
        get => _filePath;
        set { if (SetProperty(ref _filePath, value)) OnPropertyChanged(nameof(CanLoad)); }
    }

    private string _urlInput = string.Empty;
    public string UrlInput
    {
        get => _urlInput;
        set { if (SetProperty(ref _urlInput, value)) OnPropertyChanged(nameof(CanLoadUrl)); }
    }

    private string _searchText = string.Empty;
    public string SearchText
    {
        get => _searchText;
        set { if (SetProperty(ref _searchText, value)) _filteredView.Refresh(); }
    }

    private string _statusFilter = "All";
    public string StatusFilter
    {
        get => _statusFilter;
        set { if (SetProperty(ref _statusFilter, value)) _filteredView.Refresh(); }
    }

    private ChannelItemViewModel? _selectedChannel;
    public ChannelItemViewModel? SelectedChannel
    {
        get => _selectedChannel;
        set { if (SetProperty(ref _selectedChannel, value)) OnPropertyChanged(nameof(CanPlay)); }
    }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(CanLoad));
                OnPropertyChanged(nameof(CanLoadUrl));
                OnPropertyChanged(nameof(CanCheck));
                OnPropertyChanged(nameof(CanPlay));
            }
        }
    }

    private bool _isValidating;
    public bool IsValidating
    {
        get => _isValidating;
        set
        {
            if (SetProperty(ref _isValidating, value))
            {
                OnPropertyChanged(nameof(CanCheck));
                OnPropertyChanged(nameof(CanCheckSelected));
                // 直接同步调用，确保按钮状态立即更新（此属性始终在 UI 线程设置）
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    private string _statusMessage = string.Empty;
    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    private double _progressValue;
    public double ProgressValue
    {
        get => _progressValue;
        set => SetProperty(ref _progressValue, value);
    }

    private double _progressMax = 100;
    public double ProgressMax
    {
        get => _progressMax;
        set => SetProperty(ref _progressMax, value);
    }

    // 统计
    private int _totalCount;
    public int TotalCount { get => _totalCount; private set => SetProperty(ref _totalCount, value); }

    private int _onlineCount;
    public int OnlineCount { get => _onlineCount; private set => SetProperty(ref _onlineCount, value); }

    private int _offlineCount;
    public int OfflineCount { get => _offlineCount; private set => SetProperty(ref _offlineCount, value); }

    private int _checkedCount;
    public int CheckedCount { get => _checkedCount; private set => SetProperty(ref _checkedCount, value); }

    // ── 检测配置 ─────────────────────────────────────────────

    private int _timeoutSeconds = 2;
    public int TimeoutSeconds
    {
        get => _timeoutSeconds;
        set => SetProperty(ref _timeoutSeconds, Math.Clamp(value, 1, 60));
    }

    private int _retryCount = 1;
    public int RetryCount
    {
        get => _retryCount;
        set => SetProperty(ref _retryCount, Math.Clamp(value, 1, 5));
    }

    private int _maxConcurrency = 20;
    public int MaxConcurrency
    {
        get => _maxConcurrency;
        set => SetProperty(ref _maxConcurrency, Math.Clamp(value, 1, 100));
    }

    public MediaPlayer? MediaPlayer => _playbackTester.MediaPlayer;

    // ── 计算属性 ─────────────────────────────────────────────
    public bool CanLoad          => !string.IsNullOrWhiteSpace(_filePath) && !IsBusy;
    public bool CanLoadUrl       => !string.IsNullOrWhiteSpace(_urlInput) && !IsBusy;
    public bool CanCheck         => _allChannels.Count > 0 && !IsValidating;
    public bool CanCheckSelected => _allChannels.Any(c => c.IsChecked) && !IsValidating;
    public bool CanPlay          => SelectedChannel != null && _playbackTester.IsInitialized && !IsBusy;

    // ── 命令 ─────────────────────────────────────────────────
    public ICommand BrowseFileCommand    { get; }
    public ICommand LoadFileCommand      { get; }
    public ICommand LoadUrlCommand       { get; }
    public ICommand CheckAllCommand      { get; }
    public ICommand CheckSelectedCommand { get; }
    public ICommand StopCheckCommand     { get; }
    public ICommand PlayCommand          { get; }
    public ICommand StopPlayCommand      { get; }
    public ICommand SaveCommand          { get; }
    public ICommand SelectAllCommand     { get; }
    public ICommand SelectNoneCommand    { get; }
    public ICommand RestoreOrderCommand  { get; }

    // ── LibVLC ───────────────────────────────────────────────
    public void InitializeLibVlc()
    {
        try
        {
            _playbackTester.Initialize();
            OnPropertyChanged(nameof(MediaPlayer));
            OnPropertyChanged(nameof(CanPlay));
        }
        catch (Exception ex) { StatusMessage = $"LibVLC 初始化失败: {ex.Message}"; }
    }

    // ── 载入文件 ─────────────────────────────────────────────
    private async Task BrowseAndLoadAsync()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title  = "选择 M3U/M3U8 文件",
            Filter = "M3U 播放列表 (*.m3u;*.m3u8)|*.m3u;*.m3u8|所有文件 (*.*)|*.*"
        };
        if (dialog.ShowDialog() == true)
        {
            FilePath = dialog.FileName;
            await LoadFileAsync();
        }
    }

    private void BrowseFile()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title  = "选择 M3U/M3U8 文件",
            Filter = "M3U 播放列表 (*.m3u;*.m3u8)|*.m3u;*.m3u8|所有文件 (*.*)|*.*"
        };
        if (dialog.ShowDialog() == true)
            FilePath = dialog.FileName;
    }

    private async Task LoadFileAsync()
    {
        if (string.IsNullOrWhiteSpace(_filePath)) return;
        IsBusy = true;
        StatusMessage = "正在解析播放列表...";
        try
        {
            var playlist = await _parser.ParseFromFileAsync(_filePath);
            LoadChannelItems(playlist);
            StatusMessage = $"已载入 {playlist.ChannelCount} 个频道";
        }
        catch (Exception ex) { StatusMessage = $"载入失败: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private async Task LoadUrlAsync()
    {
        if (string.IsNullOrWhiteSpace(_urlInput)) return;
        IsBusy = true;
        StatusMessage = "正在下载播放列表...";
        try
        {
            var playlist = await _parser.ParseFromUrlAsync(_urlInput);
            LoadChannelItems(playlist);
            StatusMessage = $"已载入 {playlist.ChannelCount} 个频道";
        }
        catch (Exception ex) { StatusMessage = $"载入失败: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private void LoadChannelItems(M3uPlaylist playlist)
    {
        _allChannels.Clear();
        _channelLookup.Clear();

        int idx = 0;
        foreach (var ch in playlist.Channels)
        {
            var vm = new ChannelItemViewModel(ch) { OriginalIndex = idx++ };
            vm.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(ChannelItemViewModel.IsChecked))
                {
                    OnPropertyChanged(nameof(CanCheckSelected));
                    CommandManager.InvalidateRequerySuggested();
                }
            };
            _allChannels.Add(vm);
            _channelLookup[ch] = vm;
        }
        UpdateStatistics();
    }

    // ── 验证频道 ─────────────────────────────────────────────
    private enum CheckMode { All, Selected }

    private async Task CheckChannelsAsync(CheckMode mode)
    {
        var targets = mode == CheckMode.All
            ? _allChannels.ToList()
            : _allChannels.Where(c => c.IsChecked).ToList();

        if (targets.Count == 0) return;

        // 先设置 IsValidating，让 Stop 按钮立即可用，再重置条目状态
        _validationCts = new CancellationTokenSource();
        IsValidating   = true;
        ProgressValue  = 0;
        ProgressMax    = targets.Count;

        foreach (var item in targets) item.ResetStatus();

        // Running counters updated in the Progress callback (UI thread).
        // This avoids O(n) LINQ scans on every result tick.
        int completed = 0, online = 0, offline = 0;

        var snapshot = (TimeoutSeconds, MaxConcurrency, RetryCount);

        var progress = new Progress<ValidationResult>(result =>
        {
            if (!_channelLookup.TryGetValue(result.Channel, out var item)) return;

            item.ApplyResult(result);
            completed++;

            if (result.Status == ValidationStatus.Valid)
                online++;
            else if (result.Status is ValidationStatus.Invalid
                                   or ValidationStatus.Unreachable
                                   or ValidationStatus.Timeout)
                offline++;

            ProgressValue = completed;
            OnlineCount   = online;
            OfflineCount  = offline;
            CheckedCount  = completed;

            // Throttle status text to reduce layout passes
            if (completed % 5 == 0 || completed == targets.Count)
                StatusMessage = $"验证中 ({completed}/{targets.Count}) — 在线: {online}  离线: {offline}";
        });

        try
        {
            StatusMessage = $"开始验证 {targets.Count} 个频道...";

            // 必须用 Task.Run 将验证逻辑推到线程池——
            // ValidateChannelsAsync 内部 .Select(async ...).ToList() 会立即创建所有 Task，
            // 第二次运行时 HTTP 连接池已预热，许多 SendAsync 同步完成，
            // 若不 Task.Run 则整个验证在 UI 线程上执行，导致界面卡死。
            await Task.Run(() => _validator.ValidateChannelsAsync(
                targets.Select(t => t.Channel).ToList(),
                progress,
                _validationCts.Token,
                timeoutSeconds:  snapshot.TimeoutSeconds,
                maxConcurrency:  snapshot.MaxConcurrency,
                retryCount:      snapshot.RetryCount));

            StatusMessage = $"验证完成 — 在线: {OnlineCount}  离线: {OfflineCount}  " +
                $"超时/不可达: {_allChannels.Count(c => c.Status is ValidationStatus.Timeout or ValidationStatus.Unreachable)}";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "验证已停止";
        }
        finally
        {
            IsValidating = false;
            _validationCts?.Dispose();
            _validationCts = null;
            ProgressValue  = ProgressMax;
            TotalCount     = _allChannels.Count;
        }
    }

    private void StopCheck()
    {
        // 在后台线程取消，避免 Cancel() 同步触发大量回调导致 UI 冻结
        var cts = _validationCts;
        if (cts != null) Task.Run(() => cts.Cancel());
    }

    // ── 播放 ──────────────────────────────────────────────────
    public void PlaySelected()
    {
        if (SelectedChannel == null || !_playbackTester.IsInitialized) return;
        Task.Run(() =>
        {
            bool started = _playbackTester.Play(SelectedChannel.Channel);
            System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                StatusMessage = started
                    ? $"正在播放: {SelectedChannel.Name}"
                    : $"无法启动: {SelectedChannel.Name}");
        });
    }

    // ── 排序 ──────────────────────────────────────────────────
    public void MoveChannel(ChannelItemViewModel from, ChannelItemViewModel to)
    {
        int fromIdx = _allChannels.IndexOf(from);
        int toIdx   = _allChannels.IndexOf(to);
        if (fromIdx < 0 || toIdx < 0 || fromIdx == toIdx) return;

        _filteredView.SortDescriptions.Clear();
        _allChannels.Move(fromIdx, toIdx);
    }

    private void RestoreOriginalOrder()
    {
        _filteredView.SortDescriptions.Clear();
        var sorted = _allChannels.OrderBy(c => c.OriginalIndex).ToList();
        for (int i = 0; i < sorted.Count; i++)
        {
            int cur = _allChannels.IndexOf(sorted[i]);
            if (cur != i) _allChannels.Move(cur, i);
        }
    }

    // ── 保存在线频道 ─────────────────────────────────────────
    private void SaveOnlineChannels()
    {
        var online = _allChannels.Where(c => c.Status == ValidationStatus.Valid).ToList();

        if (online.Count == 0)
        {
            StatusMessage = "没有在线频道可保存，请先验证";
            return;
        }

        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title    = "保存在线频道",
            Filter   = "M3U 播放列表 (*.m3u)|*.m3u|M3U8 播放列表 (*.m3u8)|*.m3u8",
            FileName = "online_channels.m3u"
        };
        if (dialog.ShowDialog() != true) return;

        var sb = new StringBuilder("#EXTM3U\n");
        foreach (var item in online)
        {
            sb.Append("#EXTINF:-1");
            if (!string.IsNullOrEmpty(item.Group))
                sb.Append($" group-title=\"{item.Group}\"");
            if (!string.IsNullOrEmpty(item.Logo))
                sb.Append($" tvg-logo=\"{item.Logo}\"");
            sb.AppendLine($",{item.Name}");
            sb.AppendLine(item.Url);
        }
        File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
        StatusMessage = $"已保存 {online.Count} 个在线频道到 {dialog.FileName}";
    }

    // ── 辅助 ─────────────────────────────────────────────────
    private void SetAllChecked(bool value)
    {
        foreach (var item in _allChannels) item.IsChecked = value;
        OnPropertyChanged(nameof(CanCheckSelected));
    }

    private bool FilterChannel(object obj)
    {
        if (obj is not ChannelItemViewModel item) return false;

        bool statusOk = StatusFilter switch
        {
            "Online"    => item.Status == ValidationStatus.Valid,
            "Offline"   => item.Status is ValidationStatus.Invalid
                                       or ValidationStatus.Unreachable
                                       or ValidationStatus.Timeout,
            "Unchecked" => item.Status == ValidationStatus.Unknown,
            _           => true
        };
        if (!statusOk) return false;

        if (!string.IsNullOrWhiteSpace(_searchText))
        {
            var kw = _searchText.ToLower();
            return item.Name.ToLower().Contains(kw)
                || item.Group.ToLower().Contains(kw)
                || item.Url.ToLower().Contains(kw);
        }
        return true;
    }

    private void UpdateStatistics()
    {
        TotalCount   = _allChannels.Count;
        OnlineCount  = _allChannels.Count(c => c.Status == ValidationStatus.Valid);
        OfflineCount = _allChannels.Count(c => c.Status is ValidationStatus.Invalid
                                              or ValidationStatus.Unreachable
                                              or ValidationStatus.Timeout);
        CheckedCount = _allChannels.Count(c => c.Status != ValidationStatus.Unknown);
    }
}