using System.Windows;
using LiteObservableRegions;
using LiteObservableRegions.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Nexus.Shared;
using Nexus.Views;
using ServiceScan.SourceGenerator;
using Volo.Abp.Modularity;

namespace Nexus;

[DependsOn(typeof(NexusNativeSharedModule), typeof(NexusHttpApiClientModule))]
public partial class NexusNativeWpfModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddObservableRegions(_ => { });
        var registry = new RegionViewRegistry(context.Services);
        RegisterViews(registry);
        context.Services.Replace(ServiceDescriptor.Singleton<IRegionViewRegistry>(registry));
    }

    [ScanForTypes(AssignableTo = typeof(IView<>), Handler = nameof(RegisterViewHandler))]
    private static partial void RegisterViews(RegionViewRegistry regionViewRegistry);

    private static void RegisterViewHandler<TView, TViewModel>(
        RegionViewRegistry regionViewRegistry
    )
        where TView : FrameworkElement, IView<TViewModel>
        where TViewModel : class =>
        regionViewRegistry.AddView<TView, TViewModel>(typeof(TView).GetFullNameWithAssemblyName());
}
