using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Forms;
using HardwareMonitorWidget.ViewModels;

namespace HardwareMonitorWidget.Views
{
    public partial class MainWindow : Window
    {
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private static readonly IntPtr HWND_TOPMOST = (IntPtr)(-1);

        private readonly MainWindowViewModel _viewModel;
        private System.Windows.Threading.DispatcherTimer _topmostTimer;
        private NotifyIcon _notifyIcon;
        private bool _isExiting;

        [DllImport("user32.dll")]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        public MainWindow()
        {
            InitializeComponent();
            _viewModel = new MainWindowViewModel();
            DataContext = _viewModel;
            MouseLeftButtonDown += OnMouseLeftButtonDown;
            LocationChanged += OnLocationChanged;
            Loaded += OnWindowLoaded;
            Closing += OnWindowClosing;
            Deactivated += OnDeactivated;
        }

        private void AssertTopmost()
        {
            var handle = new WindowInteropHelper(this).Handle;
            SetWindowPos(handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE);
        }

        private void OnDeactivated(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(AssertTopmost));
        }

        private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            DragMove();
        }

        private void OnLocationChanged(object sender, EventArgs e)
        {
            _viewModel.SaveWindowPosition(Left, Top);
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            if (_viewModel.WindowLeft >= 0 && _viewModel.WindowTop >= 0)
            {
                Left = _viewModel.WindowLeft;
                Top = _viewModel.WindowTop;
            }
            else
            {
                Left = 100;
                Top = 100;
            }

            AssertTopmost();

            _topmostTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _topmostTimer.Tick += (s, args) => AssertTopmost();
            _topmostTimer.Start();

            SetupNotifyIcon();
        }

        private void SetupNotifyIcon()
        {
            _notifyIcon = new NotifyIcon
            {
                Icon = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location),
                Visible = true,
                Text = "Hardware Monitor Widget"
            };
            _notifyIcon.MouseClick += OnNotifyIconMouseClick;

            var contextMenu = new ContextMenuStrip();
            contextMenu.Items.Add("Show", null, (s, e) => RestoreFromTray());
            contextMenu.Items.Add(new ToolStripSeparator());
            contextMenu.Items.Add("Exit", null, OnExitClick);
            _notifyIcon.ContextMenuStrip = contextMenu;
        }

        private void OnNotifyIconMouseClick(object sender, System.Windows.Forms.MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
                RestoreFromTray();
        }

        private void RestoreFromTray()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
            AssertTopmost();
        }

        private void OnExitClick(object sender, EventArgs e)
        {
            _isExiting = true;
            _notifyIcon?.Dispose();
            System.Windows.Application.Current.Shutdown();
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!_isExiting)
            {
                e.Cancel = true;
                _viewModel.SaveWindowPosition(Left, Top);
                Hide();
            }
            else
            {
                _topmostTimer?.Stop();
                _notifyIcon?.Dispose();
                _viewModel.SaveWindowPosition(Left, Top);
            }
        }
    }
}
