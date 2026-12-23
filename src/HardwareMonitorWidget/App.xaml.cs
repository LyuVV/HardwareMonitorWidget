using System.CommandLine;
using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Threading;
using HardwareMonitorWidget.Composition;
using HardwareMonitorWidget.Services;
using HardwareMonitorWidget.Updating;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Application = System.Windows.Application;

namespace HardwareMonitorWidget;

[ExcludeFromCodeCoverage]
public partial class App : Application
{
    private ServiceProvider? _services;
    private ILogger<App>? _logger;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        RootCommand helperCommand = UpdaterCommandLine.Create();
        ParseResult parseResult = helperCommand.Parse(e.Args);
        if (!string.IsNullOrWhiteSpace(parseResult.GetValue(UpdaterCommandLine.UpdateFileOption)))
        {
            int exitCode = await parseResult.InvokeAsync();
            Shutdown(exitCode);
            return;
        }

        try
        {
            string configPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            _services = ApplicationServices.Build(configPath);
            _logger = _services.GetRequiredService<ILogger<App>>();
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            LegacyInstallationCleaner.Cleanup(AppContext.BaseDirectory, _logger);
            UpdateHelperDirectory.CleanupStale(
                Path.GetTempPath(),
                TimeSpan.FromMinutes(10),
                keepDirectory: null,
                _logger);

            var window = _services.GetRequiredService<Views.MainWindow>();
            MainWindow = window;
            window.Show();
        }
        catch (Exception exception)
        {
            _logger?.LogCritical(exception, "Hardware Monitor Widget failed to start.");
            MessageBox.Show(
                $"Hardware Monitor Widget failed to start.{Environment.NewLine}{Environment.NewLine}{exception.Message}",
                "Hardware Monitor Widget",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _logger?.LogError(e.Exception, "Unhandled UI exception.");
        e.Handled = true;
    }
}
