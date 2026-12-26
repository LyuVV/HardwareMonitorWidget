using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using HardwareMonitorWidget.Domain;
using HardwareMonitorWidget.Options;
using HardwareMonitorWidget.Services;
using HardwareMonitorWidget.ViewModels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace HardwareMonitorWidget.Views;

[ExcludeFromCodeCoverage]
public partial class MainWindow : Window
{
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoMove = 0x0002;
    private static readonly IntPtr HwndTopmost = new(-1);

    private readonly MainViewModel _viewModel;
    private readonly ILogger<MainWindow> _logger;
    private readonly WindowOptions _windowOptions;
    private readonly TaskbarDockingService _taskbarDocking;
    private DispatcherTimer? _topmostTimer;
    private Forms.NotifyIcon? _notifyIcon;
    private Forms.ContextMenuStrip? _trayMenu;
    private double _widgetScale = TaskbarWidgetScale.DefaultScale;
    private bool _isExiting;

    public MainWindow(
        MainViewModel viewModel,
        TaskbarDockingService taskbarDocking,
        IOptions<WindowOptions> windowOptions,
        ILogger<MainWindow> logger)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        _taskbarDocking = taskbarDocking ?? throw new ArgumentNullException(nameof(taskbarDocking));
        _windowOptions = windowOptions?.Value ?? throw new ArgumentNullException(nameof(windowOptions));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        InitializeComponent();
        DataContext = _viewModel;

        MouseLeftButtonDown += OnMouseLeftButtonDown;
        Loaded += OnWindowLoaded;
        Closing += OnWindowClosing;
        Deactivated += OnDeactivated;
        SizeChanged += OnWindowSizeChanged;
        SourceInitialized += OnSourceInitialized;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.UpdateReadyToRestart += OnUpdateReadyToRestart;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        IntPtr hWnd,
        IntPtr hWndInsertAfter,
        int x,
        int y,
        int cx,
        int cy,
        uint uFlags);

    private void AssertTopmost()
    {
        IntPtr handle = new WindowInteropHelper(this).Handle;
        if (handle != IntPtr.Zero)
        {
            SetWindowPos(handle, HwndTopmost, 0, 0, 0, 0, SwpNoMove | SwpNoSize);
        }
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        if (_isExiting || _viewModel.DockToTaskbar)
        {
            return;
        }

        Dispatcher.BeginInvoke(new Action(AssertTopmost));
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _taskbarDocking.Initialize(new WindowInteropHelper(this).Handle);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.DockToTaskbar))
        {
            Dispatcher.BeginInvoke(new Action(ApplyDockMode));
        }
        else if (e.PropertyName == nameof(MainViewModel.HasAlert) && !_viewModel.HasAlert)
        {
            AlertPopup.IsOpen = false;
        }
    }

    private void OnWindowSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (IsLoaded && _viewModel.DockToTaskbar)
        {
            RefreshTaskbarDock();
        }
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        DependencyObject? source = e.OriginalSource as DependencyObject;
        if (FindAncestor<ButtonBase>(source) is not null ||
            FindAncestor<TextBox>(source) is not null ||
            FindAncestor<ComboBox>(source) is not null)
        {
            return;
        }

        if (e.ButtonState != MouseButtonState.Pressed)
        {
            return;
        }

        if (_viewModel.DockToTaskbar)
        {
            return;
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            return;
        }

        _viewModel.SaveWindowPosition(Left, Top);
    }

    private void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        _taskbarDocking.Initialize(new WindowInteropHelper(this).Handle);
        UpdateWidgetScale();
        if (_viewModel.DockToTaskbar)
        {
            ApplyDockMode();
        }
        else if (_viewModel.WindowLeft is { } left && _viewModel.WindowTop is { } top)
        {
            Left = left;
            Top = top;
        }
        else
        {
            Left = 100;
            Top = 100;
        }

        if (!_viewModel.DockToTaskbar)
        {
            AssertTopmost();
        }

        _topmostTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1),
        };
        _topmostTimer.Tick += OnTopmostTimerTick;
        _topmostTimer.Start();

        SetupNotifyIcon();
        _viewModel.Start();
    }

    private void DockToTaskbar()
    {
        if (!_taskbarDocking.TryDock(ActualWidth, ActualHeight, _windowOptions.DockMargin))
        {
            _logger.LogWarning("The widget could not be docked inside the taskbar; keeping it in the work area.");
            RestoreFreePlacement();
        }
    }

    private void RefreshTaskbarDock()
    {
        _taskbarDocking.Refresh(
            IsVisible,
            ActualWidth,
            ActualHeight,
            _windowOptions.DockMargin);
    }

    private void ApplyDockMode()
    {
        if (!IsLoaded)
        {
            return;
        }

        if (_viewModel.DockToTaskbar)
        {
            DockToTaskbar();
        }
        else
        {
            _taskbarDocking.Undock();
            RestoreFreePlacement();
            AssertTopmost();
        }
    }

    private void RestoreFreePlacement()
    {
        if (_viewModel.WindowLeft is { } left && _viewModel.WindowTop is { } top)
        {
            Left = left;
            Top = top;
            return;
        }

        Point location = WindowDockPlacement.GetBottomRight(
            SystemParameters.WorkArea,
            new Size(ActualWidth, ActualHeight),
            _windowOptions.DockMargin);
        Left = location.X;
        Top = location.Y;
    }

    private void OnTopmostTimerTick(object? sender, EventArgs e)
    {
        UpdateWidgetScale();
        if (_viewModel.DockToTaskbar)
        {
            RefreshTaskbarDock();
        }
        else
        {
            AssertTopmost();
        }
    }

    private void UpdateWidgetScale()
    {
        double scale = TaskbarWidgetScale.Calculate(_taskbarDocking.GetTaskbarSize());
        if (_widgetScale == scale)
        {
            return;
        }

        _widgetScale = scale;
        WidgetSurface.LayoutTransform = scale == TaskbarWidgetScale.DefaultScale
            ? Transform.Identity
            : new ScaleTransform(scale, scale);
        UpdateLayout();
    }

    private void OnAlertButtonClick(object sender, RoutedEventArgs e)
    {
        AlertPopup.IsOpen = !AlertPopup.IsOpen;
    }

    private void SetupNotifyIcon()
    {
        Drawing.Icon icon = Drawing.SystemIcons.Application;
        string? processPath = Environment.ProcessPath;
        if (!string.IsNullOrEmpty(processPath))
        {
            try
            {
                icon = Drawing.Icon.ExtractAssociatedIcon(processPath) ?? icon;
            }
            catch (ArgumentException exception)
            {
                _logger.LogWarning(exception, "Could not extract the application icon for the tray.");
            }
        }

        _trayMenu = new Forms.ContextMenuStrip();
        _trayMenu.Items.Add("Show", null, (_, _) => RestoreFromTray());
        _trayMenu.Items.Add(new Forms.ToolStripSeparator());
        _trayMenu.Items.Add("Exit", null, (_, _) => ExitApplication());

        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = icon,
            Visible = true,
            Text = "Hardware Monitor Widget",
            ContextMenuStrip = _trayMenu,
        };
        _notifyIcon.MouseClick += OnNotifyIconMouseClick;
    }

    private void OnNotifyIconMouseClick(object? sender, Forms.MouseEventArgs e)
    {
        if (e.Button == Forms.MouseButtons.Left)
        {
            RestoreFromTray();
        }
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        if (_viewModel.DockToTaskbar)
        {
            RefreshTaskbarDock();
        }
        else
        {
            Activate();
            AssertTopmost();
        }
    }

    private void ExitApplication()
    {
        _isExiting = true;
        Application.Current.Shutdown();
    }

    private void OnUpdateReadyToRestart(object? sender, EventArgs e)
    {
        _isExiting = true;
        Dispatcher.BeginInvoke(new Action(() => Application.Current.Shutdown()));
    }

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        if (!_viewModel.DockToTaskbar)
        {
            _viewModel.SaveWindowPosition(Left, Top);
        }

        if (!_isExiting)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        _topmostTimer?.Stop();
        if (_notifyIcon is not null)
        {
            _notifyIcon.MouseClick -= OnNotifyIconMouseClick;
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _notifyIcon = null;
        }

        _trayMenu?.Dispose();
        _trayMenu = null;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _viewModel.UpdateReadyToRestart -= OnUpdateReadyToRestart;
    }

    private static T? FindAncestor<T>(DependencyObject? current)
        where T : DependencyObject
    {
        while (current is not null)
        {
            if (current is T match)
            {
                return match;
            }

            current = current is Visual or Visual3D
                ? VisualTreeHelper.GetParent(current)
                : LogicalTreeHelper.GetParent(current);
        }

        return null;
    }
}
