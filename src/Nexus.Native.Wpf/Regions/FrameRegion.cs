using AsyncNavigation;
using AsyncNavigation.Core;
using Wpf.Ui.Violeta.Controls.Compat;

namespace Nexus.Regions;

public class FrameRegion : RegionBase<FrameRegion, Frame>
{
    public FrameRegion(string name, Frame control, IServiceProvider serviceProvider, bool? useCache)
        : base(name, control, serviceProvider)
    {
        EnableViewCache = useCache ?? true;
        IsSinglePageRegion = true;
    }

    public override NavigationPipelineMode NavigationPipelineMode =>
        NavigationPipelineMode.RenderFirst;

    protected override void InitializeOnRegionCreated(Frame control)
    {
        control.Tag = this;
    }

    public override Task ProcessActivateAsync(NavigationContext navigationContext)
    {
        _context.Selected = navigationContext;
        RegionControlAccessor.ExecuteOn(frame =>
            frame.Navigate(
                navigationContext.IndicatorHost.Value!.Host,
                new SlideNavigationTransitionInfo()
            )
        );
        return Task.CompletedTask;
    }

    public override Task ProcessDeactivateAsync(NavigationContext? navigationContext)
    {
        _context.Selected = null;
        return Task.CompletedTask;
    }
}
