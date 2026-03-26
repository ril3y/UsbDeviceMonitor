using System.Windows;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UsbDeviceMonitor.Application.Services;
using UsbDeviceMonitor.Application.Settings;
using UsbDeviceMonitor.Core.Interfaces;
using UsbDeviceMonitor.Infrastructure.DeviceControl;
using UsbDeviceMonitor.Infrastructure.DeviceMonitoring;
using UsbDeviceMonitor.Infrastructure.Persistence;
using UsbDeviceMonitor.Infrastructure.ProcessManagement;
using UsbDeviceMonitor.Infrastructure.Services;
using UsbDeviceMonitor.Wpf.Services;
using UsbDeviceMonitor.Wpf.ViewModels;
using UsbDeviceMonitor.Wpf.Views;

namespace UsbDeviceMonitor.Wpf;

/// <summary>
/// Application entry point and host configuration.
/// </summary>
public partial class App : System.Windows.Application
{
    private readonly IHost _host;

    /// <summary>
    /// Initializes a new instance of the <see cref="App"/> class.
    /// </summary>
    public App()
    {
        _host = Host.CreateDefaultBuilder()
            .ConfigureAppConfiguration((context, config) =>
            {
                config.SetBasePath(AppContext.BaseDirectory);
                config.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
                config.AddJsonFile($"appsettings.{context.HostingEnvironment.EnvironmentName}.json", optional: true);
            })
            .ConfigureServices((context, services) =>
            {
                ConfigureServices(context.Configuration, services);
            })
            .ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddDebug();
                logging.SetMinimumLevel(LogLevel.Debug);
            })
            .Build();
    }

    private static void ConfigureServices(IConfiguration configuration, IServiceCollection services)
    {
        // Configuration
        services.Configure<MonitorSettings>(
            configuration.GetSection(MonitorSettings.SectionName));

        // Core layer - Repository
        services.AddSingleton<IDeviceRepository, InMemoryDeviceRepository>();

        // Infrastructure layer - Services
        services.AddSingleton<IDeviceEnumerator, WmiDeviceEnumerator>();
        services.AddSingleton<IDeviceWatcher, WmiDeviceWatcher>();
        services.AddSingleton<IEventHistoryService, EventHistoryService>();
        services.AddSingleton<IComPortProcessService, ComPortProcessService>();
        services.AddSingleton<IDeviceControlService, DeviceControlService>();

        // Application layer - Services
        services.AddSingleton<IDeviceMonitorService, DeviceMonitorService>();

        // WPF layer - Services
        services.AddSingleton<IDispatcher, WpfDispatcher>();

        // ViewModels
        services.AddTransient<MainViewModel>();

        // Views
        services.AddTransient<MainWindow>(sp => new MainWindow(
            sp.GetRequiredService<MainViewModel>(),
            sp.GetRequiredService<IComPortProcessService>(),
            sp.GetRequiredService<IDeviceControlService>()));
    }

    /// <inheritdoc />
    protected override async void OnStartup(StartupEventArgs e)
    {
        // Initialize theme before showing any windows
        ThemeManager.Instance.Initialize();

        await _host.StartAsync();

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.Show();

        base.OnStartup(e);
    }

    /// <inheritdoc />
    protected override async void OnExit(ExitEventArgs e)
    {
        using (_host)
        {
            await _host.StopAsync(TimeSpan.FromSeconds(5));
        }

        base.OnExit(e);
    }
}
