using HardwareMonitorWidget.ViewModels;

using System;
using System.Windows;
using System.Windows.Input;

namespace HardwareMonitorWidget.Views
{
    public partial class MainWindow : Window
    {
        private readonly MainWindowViewModel _viewModel;

        public MainWindow()
        {
            InitializeComponent();
            _viewModel = new MainWindowViewModel();
            DataContext = _viewModel;
            MouseLeftButtonDown += OnMouseLeftButtonDown;
            LocationChanged += OnLocationChanged;
            Loaded += OnWindowLoaded;
            Closing += OnWindowClosing;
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
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _viewModel.SaveWindowPosition(Left, Top);
        }
    }
}
