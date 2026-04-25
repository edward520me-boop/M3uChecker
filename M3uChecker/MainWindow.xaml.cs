using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using M3uChecker.ViewModels;

namespace M3uChecker;

public partial class MainWindow : Window
{
    private MainViewModel? _viewModel;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainViewModel();
        DataContext = _viewModel;

        Loaded += OnLoaded;
        Closed += OnClosed;

        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.TotalCount))
                ChannelGrid.ScrollIntoView(ChannelGrid.Items.Count > 0 ? ChannelGrid.Items[0] : null);
        };
    }

    // ── 初始化 ────────────────────────────────────────────────
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _viewModel?.InitializeLibVlc();
        VideoView.MediaPlayer = _viewModel?.MediaPlayer;
    }

    private void OnClosed(object? sender, EventArgs e) =>
        (_viewModel as IDisposable)?.Dispose();

    // ── 状态过滤 RadioButton ──────────────────────────────────
    private void OnStatusFilterChanged(object sender, RoutedEventArgs e)
    {
        if (_viewModel == null) return;
        if (sender is RadioButton rb && rb.IsChecked == true)
            _viewModel.StatusFilter = rb.Tag?.ToString() ?? "All";
    }

    // ── 全选/反选 Header CheckBox ─────────────────────────────
    private void OnHeaderCheckBoxClick(object sender, RoutedEventArgs e)
    {
        if (_viewModel == null) return;
        if (sender is CheckBox cb)
        {
            if (cb.IsChecked == true) _viewModel.SelectAllCommand.Execute(null);
            else                      _viewModel.SelectNoneCommand.Execute(null);
        }
    }


    // ── 拖拽排序 ──────────────────────────────────────────────
    private Point _dragStartPoint;
    private bool  _isDragging;
    // Only true when mouse went down inside a DataGridRow (not header / scrollbar)
    private bool  _canDrag;

    private void OnGridMouseDown(object sender, MouseButtonEventArgs e)
    {
        _dragStartPoint = e.GetPosition(null);
        // Restrict drag to row cells — prevents hijacking column-header sort clicks
        // and scrollbar thumb drags.
        _canDrag = FindAncestor<DataGridRow>((DependencyObject)e.OriginalSource) != null;
    }

    private void OnGridMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _isDragging || !_canDrag) return;

        var pos = e.GetPosition(null);
        if (Math.Abs(pos.X - _dragStartPoint.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(pos.Y - _dragStartPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;

        if (ChannelGrid.SelectedItem is ChannelItemViewModel item)
        {
            _isDragging = true;
            DragDrop.DoDragDrop(ChannelGrid, item, DragDropEffects.Move);
            _isDragging = false;
        }
    }

    private void OnGridDrop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(typeof(ChannelItemViewModel))) return;
        var dragged = e.Data.GetData(typeof(ChannelItemViewModel)) as ChannelItemViewModel;

        var row    = FindAncestor<DataGridRow>((DependencyObject)e.OriginalSource);
        var target = row?.Item as ChannelItemViewModel;

        if (dragged != null && target != null && dragged != target)
            _viewModel?.MoveChannel(dragged, target);
    }

    private static T? FindAncestor<T>(DependencyObject? obj) where T : DependencyObject
    {
        while (obj != null)
        {
            if (obj is T match) return match;
            obj = VisualTreeHelper.GetParent(obj);
        }
        return null;
    }
}