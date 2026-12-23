using System.Diagnostics.CodeAnalysis;
using AppUp;
using HardwareMonitorWidget.Options;
using HardwareMonitorWidget.Services;
using HardwareMonitorWidget.Updating;
using HardwareMonitorWidget.ViewModels;
using HardwareMonitorWidget.Views;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HardwareMonitorWidget.Composition;

[ExcludeFromCodeCoverage]
public static class ApplicationServices
{
    private const long DefaultMaxLogFileSizeBytes = 5 * 1024 * 1024;

    public static ServiceProvider Build(string configPath, Action<UpdaterOptions>? configureUpdater = null)
    {
        string fullConfigPath = Path.GetFullPath(configPath);
        string baseDirectory = Path.GetDirectoryName(fullConfigPath)
            ?? throw new InvalidOperationException("The configuration directory could not be determined.");
        IConfiguration configuration = new ConfigurationBuilder()
            .SetBasePath(baseDirectory)
            .AddJsonFile(Path.GetFileName(fullConfigPath), optional: false, reloadOnChange: false)
            .AddEnvironmentVariables("HARDWAREMONITOR_")
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton(configuration);
        services.Configure<MonitoringOptions>(configuration.GetSection(MonitoringOptions.SectionName));
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
        services.Configure<UpdateBehaviorOptions>(configuration.GetSection(UpdateBehaviorOptions.SectionName));
        services.Configure<WindowOptions>(configuration.GetSection(WindowOptions.SectionName));

        services.AddLogging(builder =>
        {
            builder.AddConfiguration(configuration.GetSection("Logging"));
            builder.AddDebug();
            string? logPath = configuration["Logging:File:Path"];
            if (!string.IsNullOrWhiteSpace(logPath))
            {
                long maxFileSize = configuration.GetValue<long?>("Logging:File:MaxFileSizeBytes")
                    ?? DefaultMaxLogFileSizeBytes;
                builder.AddProvider(new FileLoggerProvider(Environment.ExpandEnvironmentVariables(logPath), maxFileSize));
            }
        });

        services.AddAppUp(configuration);
        if (configureUpdater is not null)
        {
            services.PostConfigure(configureUpdater);
        }

        services.AddSingleton<SettingsService>();
        services.AddSingleton<UpdateResultStore>();
        services.AddSingleton<IHardwareMonitorService, LibreHardwareMonitorService>();
        services.AddSingleton<ITaskbarNativeApi, Win32TaskbarNativeApi>();
        services.AddSingleton<TaskbarDockingService>();
        services.AddSingleton<IUpdateLauncher, UpdateHelperLauncher>();
        services.AddSingleton<IUpdateCoordinator, UpdateCoordinator>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
    }
}
