using System.Windows;
using System.Windows.Input;
using Kinetix.App.ViewModels;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;

namespace Kinetix.App;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;

    public MainWindow(MainWindowViewModel viewModel, INotificationService notificationService)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        ToastHost.Bind(notificationService);
        _viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainWindowViewModel.CurrentStage)) ResizeForStage();
        };
        ResizeForStage();

        StateChanged += (_, _) =>
        {
            RootBorder.Margin = WindowState == WindowState.Maximized
                ? new Thickness(6)
                : new Thickness(0);
        };

        Loaded += async (_, _) =>
        {
            ClampToWorkArea();
            await _viewModel.StartAsync(App.IsSafeModeLaunch);
        };
    }

    private void ResizeForStage()
    {
        WindowState = WindowState.Normal;
        bool shell = _viewModel.CurrentStage == AppStage.MainShell;
        MinWidth = shell ? 1000 : 520;
        MinHeight = shell ? 650 : 420;
        Width = shell ? 1360 : 600;
        Height = shell ? 860 : _viewModel.CurrentStage == AppStage.Auth ? 780 : 460;
        var area = SystemParameters.WorkArea;
        Width = Math.Min(Width, area.Width);
        Height = Math.Min(Height, area.Height);
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + (area.Height - Height) / 2;
    }

    private void ClampToWorkArea()
    {
        var work = SystemParameters.WorkArea;
        if (Width > work.Width) Width = Math.Max(MinWidth, work.Width - 24);
        if (Height > work.Height) Height = Math.Max(MinHeight, work.Height - 24);
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximizeRestoreClick(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.K && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            if (_viewModel.CurrentStage == AppStage.MainShell)
            {
                _viewModel.ShellVm.RequestFocusSearchCommand.Execute(null);
                e.Handled = true;
            }
        }
        else if (e.Key == Key.Escape)
        {
            if (_viewModel.TryCloseTopOverlay())
            {
                e.Handled = true;
            }
            else if (_viewModel.CurrentStage == AppStage.MainShell &&
                     !string.IsNullOrEmpty(_viewModel.ShellVm.GlobalSearchQuery))
            {
                _viewModel.ShellVm.ClearSearchCommand.Execute(null);
                e.Handled = true;
            }
        }
    }
}
