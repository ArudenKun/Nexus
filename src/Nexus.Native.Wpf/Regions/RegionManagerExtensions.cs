using AsyncNavigation.Abstractions;
using AsyncNavigation.Core;

namespace Nexus.Regions;

public static class RegionManagerExtensions
{
    extension(IRegionManager regionManager)
    {
        public Task<NavigationResult> RequestNavigateAsync<TView>(
            string regionName,
            INavigationParameters? navigationParameters = null,
            bool replay = false,
            CancellationToken cancellationToken = default
        )
            where TView : IView =>
            regionManager.RequestNavigateAsync(
                regionName,
                typeof(TView).GetFullNameWithAssemblyName(),
                navigationParameters,
                replay,
                cancellationToken
            );

        public IRegion GetRegion(string regionName) =>
            regionManager.TryGetRegion(regionName, out var region)
                ? region
                : throw new InvalidOperationException($"{regionManager} is not registered");
    }
}
