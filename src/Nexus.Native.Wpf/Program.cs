using System.IO;
using System.Windows;
using Autofac;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Nexus.Shared;
using Nexus.Shared.IO;
using ReactiveMarbles.Extensions.Hosting.Wpf;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Volo.Abp.Autofac;
using Volo.Abp.Threading;

namespace Nexus;

public static class Program
{
    private const bool IsDebug
#if DEBUG
    = true;
#else
    = false;
#endif

    [STAThread]
    public static void Main(string[] args)
    {
        var isPortable = File.Exists(".portable") || IsDebug;
        var appPaths = isPortable
            ? AppPaths.Portable(AppContext.BaseDirectory)
            : AppPaths.For(NexusConsts.AppName);
        Environment.SetEnvironmentVariable(
            "LOG_BASE_PATH",
            appPaths.Logs,
            EnvironmentVariableTarget.Process
        );

        Log.Logger = new LoggerConfiguration()
            .WriteTo.Async(c => c.File(Path.Combine(appPaths.Logs, "logs.txt")))
            .WriteTo.Async(c =>
                c.File(Path.Combine(appPaths.Logs, "debug.txt"), LogEventLevel.Debug)
            )
            .WriteTo.Async(c => c.Console())
            .CreateBootstrapLogger();

        try
        {
            var builder = Host.CreateApplicationBuilder(args);

            builder.Services.AddSingleton(appPaths);
            builder.Services.AddSerilog(
                (sp, loggerConfiguration) =>
                    loggerConfiguration
                        .ReadFrom.Configuration(builder.Configuration)
                        .ReadFrom.Services(sp)
                        .WriteTo.Async(c =>
                            c.File(Path.Combine(appPaths.Logs, "debug.txt"), LogEventLevel.Debug)
                        )
            );

            var containerBuilder = new ContainerBuilder();
            builder.ConfigureContainer(new AbpAutofacServiceProviderFactory(containerBuilder));
            builder.Services.AddObjectAccessor(containerBuilder);

            builder
                .ConfigureWpf(wpfBuilder =>
                    wpfBuilder.UseApplication(typeof(App)).UseWindow(typeof(MainWindow))
                )
                .UseWpfLifetime(ShutdownMode.OnMainWindowClose);

            builder.Services.AddApplication<NexusNativeWpfModule>();

            var host = builder.Build();
            AsyncHelper.RunSync(host.InitializeAsync);
            host.Run();
        }
        catch (Exception ex)
        {
            Log.ForContext(Constants.SourceContextPropertyName, "Nexus")
                .Fatal(ex, "Host terminated unexpectedly");
            throw;
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}
