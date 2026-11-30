using AsyncNavigation;
using AsyncNavigation.Abstractions;
using Wpf.Ui.Violeta.Controls.Compat;

namespace Nexus.Regions;

public class FrameRegionAdapter : RegionAdapterBase<Frame>
{
    public override IRegion CreateRegion(
        string name,
        Frame control,
        IServiceProvider serviceProvider,
        bool? useCache
    ) => new FrameRegion(name, control, serviceProvider, useCache);
}
