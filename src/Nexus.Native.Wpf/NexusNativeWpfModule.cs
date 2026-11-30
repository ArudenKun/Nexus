using System.Reflection;
using AsyncNavigation;
using AsyncNavigation.Abstractions;
using AsyncNavigation.Core;
using Configuration.Writable;
using Configuration.Writable.FormatProvider;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Nexus.Options;
using Nexus.Regions;
using Nexus.Shared;
using Nexus.Shared.IO;
using Nexus.ViewModels;
using Nexus.Views;
using Volo.Abp.Modularity;
using Volo.Abp.VirtualFileSystem;

namespace Nexus;

[DependsOn(typeof(NexusNativeSharedModule), typeof(NexusHttpApiClientModule))]
public class NexusNativeWpfModule : AbpModule
{
    private static readonly Dictionary<
        Type,
        Func<IServiceProvider, Type, object>
    > AwareInterfaceMappings = new()
    {
        { typeof(INavigationAware), (sp, vmType) => sp.GetRequiredService(vmType) },
    };

    private static readonly Lazy<IRegistrationTracker> Tracker = new(() =>
        (IRegistrationTracker?)
            typeof(RegistrationTracker)
                .GetProperty("Instance", BindingFlags.Static | BindingFlags.NonPublic)
                ?.GetValue(null)
        ?? throw new InvalidOperationException("Could not resolve RegistrationTracker.Instance.")
    );

    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddConventionalRegistrar(new ViewModelConventionalRegistrar());
        context.Services.AddWritableOptions(builder =>
        {
            var appPaths = context.Services.GetSingletonInstance<AppPaths>();
            builder.Add<AuthOptions>(c =>
            {
                c.UseExecutableDirectory().AddFilePath("appsettings.json");
                c.SectionName = AuthOptions.SectionName;
                c.FormatProvider = new JsonAotFormatProvider(
                    AuthOptions.AuthOptionsSerializerContext.Default
                );
                c.UseDataAnnotationsValidation = true;
            });
            builder.Add<ApplicationOptions>(c =>
            {
                c.UseCustomDirectory(appPaths.Config).AddFilePath("settings.json");
                c.SectionName = ApplicationOptions.SectionName;
                c.FormatProvider = new JsonAotFormatProvider(
                    ApplicationOptions.ApplicationSerializerContext.Default
                );
                c.UseDataAnnotationsValidation = true;
            });
        });
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<NexusNativeWpfModule>("Nexus");
        });

        context.Services.AddNavigationSupport().RegisterRegionAdapter<FrameRegionAdapter>();
    }

    public override void PostConfigureServices(ServiceConfigurationContext context)
    {
        RegisterViews(context.Services);
    }

    private static void RegisterViews(IServiceCollection services)
    {
        // Pass 1: Discover unique candidate view types and track if they are self-registered
        var viewTypes = new Dictionary<Type, bool>();

        foreach (var descriptor in services)
        {
            if (descriptor.IsKeyedService)
                continue;

            var viewType = descriptor.ImplementationType
                ?? descriptor.ImplementationInstance?.GetType();

            if (viewType is null || viewType.IsAbstract || viewType.IsGenericTypeDefinition)
                continue;

            var isSelf = descriptor.ServiceType == viewType;
            if (!viewTypes.TryGetValue(viewType, out var alreadySelfRegistered))
            {
                viewTypes[viewType] = isSelf;
            }
            else if (!alreadySelfRegistered && isSelf)
            {
                viewTypes[viewType] = true;
            }
        }

        // Pass 2: Register keyed views, aware interfaces, and tracker entries
        foreach (var (viewType, isSelfRegistered) in viewTypes)
        {
            var viewForInterface = viewType
                .GetTypeInfo()
                .ImplementedInterfaces.FirstOrDefault(x =>
                    x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IView<>)
                );

            if (viewForInterface is null)
                continue;

            if (!isSelfRegistered)
            {
                services.TryAddTransient(viewType);
            }

            var viewModelType = viewForInterface.GetGenericArguments()[0];
            var name = viewType.GetFullNameWithAssemblyName();

            services.AddKeyedTransient<IView>(name, (sp, _) =>
            {
                var view = (IView)sp.GetRequiredService(viewType);
                view.DataContext = sp.GetRequiredService(viewModelType);
                return view;
            });

            RegisterAwareInterfaces(services, viewType, viewModelType, name);

            var tracker = Tracker.Value;
            tracker.Register(RegistryCategory.View, name);
            tracker.Register(RegistryCategory.Navigation, name);
            tracker.Register(RegistryCategory.Dialog, name);
        }

        static void RegisterAwareInterfaces(
            IServiceCollection services,
            Type viewType,
            Type viewModelType,
            string name
        )
        {
            var hasMapping = false;

            foreach (var (awareInterface, factory) in AwareInterfaceMappings)
            {
                if (!awareInterface.IsAssignableFrom(viewModelType))
                    continue;

                hasMapping = true;
                services.AddKeyedTransient(awareInterface, name, (sp, _) =>
                    factory(sp, viewModelType)
                );
            }

            if (!hasMapping)
            {
                throw new InvalidOperationException(
                    $"ViewModel type '{viewModelType.Name}' (for View '{viewType.Name}') must implement at least one of the following interfaces: {string.Join(", ", AwareInterfaceMappings.Keys.Select(t => t.Name))}"
                );
            }
        }
    }
}
