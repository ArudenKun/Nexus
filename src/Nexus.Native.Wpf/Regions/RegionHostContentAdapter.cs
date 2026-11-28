using System.Windows;
using LiteObservableRegions;
using Volo.Abp.DependencyInjection;
using Wpf.Ui.Violeta.Controls.Compat;

namespace Nexus.Regions;

/// <inheritdoc />
public class RegionHostContentAdapter : DefaultRegionHostContentAdapter, ISingletonDependency
{
    /// <inheritdoc />
    public override void SetContent(DependencyObject host, object content)
    {
        if (host is Frame frame)
        {
            frame.Navigate(content);
        }
        else
        {
            base.SetContent(host, content);
        }
    }
}
