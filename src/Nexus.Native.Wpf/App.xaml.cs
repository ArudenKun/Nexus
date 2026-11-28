using System.Diagnostics;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexus.Options;
using R3;
using Volo.Abp.DependencyInjection;
using Wpf.Ui.Violeta.Appearance;
using Wpf.Ui.Violeta.Win32;

namespace Nexus;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App
{
    static App()
    {
        DpiAware.DisableDpiAwareness();

        Debug.WriteLine(
            DpiAware.SetProcessDpiAwarenessContext()
                ? $"[DpiAware] SetProcessDpiAwarenessContext: {DPI_AWARENESS_CONTEXT.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2} ({(int)DPI_AWARENESS_CONTEXT.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2})"
                : $"[DpiAware] Failed to call SetProcessDpiAwarenessContext"
        );

        Debug.WriteLine(
            DpiAware.GetProcessDpiAwareness(out int awareness)
                ? $"[DpiAware] GetProcessDpiAwareness: {(PROCESS_DPI_AWARENESS)awareness} ({awareness})"
                : $"[DpiAware] Failed to call GetProcessDpiAwareness"
        );

        Debug.WriteLine(
            DpiAware.GetProcessDpiAwarenessContext(out int dpiContext)
                ? $"[DpiAware] GetProcessDpiAwarenessContext: {(DPI_AWARENESS_CONTEXT)dpiContext} ({dpiContext})"
                : $"[DpiAware] Failed to call GetProcessDpiAwarenessContext"
        );
    }

    public App()
    {
        InitializeComponent();

        SystemMenuThemeManager.Apply();
    }

    public required ITransientCachedServiceProvider LazyServiceProvider { protected get; init; }

    protected ILoggerFactory LoggerFactory =>
        LazyServiceProvider.GetRequiredService<ILoggerFactory>();

    protected ILogger Logger =>
        LazyServiceProvider.GetService<ILogger>(_ => LoggerFactory.CreateLogger(GetType()));

    protected IOptions<ApplicationOptions> ApplicationOptions =>
        LazyServiceProvider.GetRequiredService<IOptions<ApplicationOptions>>();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ThemeManager.Apply(ApplicationOptions.Value.Theme);

        WpfProviderInitializer.SetDefaultObservableSystem(ex =>
            LazyServiceProvider
                .GetService<ILogger>(_ => LoggerFactory.CreateLogger("R3"))
                .LogError(ex, "Unhandled Exception")
        );
    }
}
