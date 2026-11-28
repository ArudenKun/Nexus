using System.Windows;
using LiteObservableRegions;
using LiteObservableRegions.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Nexus.Views;

public class RegionViewRegistry : IRegionViewRegistry
{
    private readonly IServiceCollection _services;

    private readonly List<ViewRegistration> _entries = [];

    public RegionViewRegistry(IServiceCollection services)
    {
        _services = services;
    }

    /// <inheritdoc />
    public IReadOnlyList<ViewRegistration> GetEntries() => _entries;

    /// <inheritdoc />
    /// <param name="targetName">The target name used in navigation.</param>
    /// <param name="lifetime">Transient, Scoped, or Singleton.</param>
    public void AddView<TView>(string targetName, ServiceLifetime lifetime)
        where TView : class
    {
        if (string.IsNullOrEmpty(targetName))
            throw new ArgumentNullException(nameof(targetName));
        Type type = typeof(TView);
        switch (lifetime)
        {
            case ServiceLifetime.Singleton:
                _services.AddSingleton(type);
                break;

            case ServiceLifetime.Scoped:
                _services.AddScoped(type);
                break;

            case ServiceLifetime.Transient:
                _services.AddTransient(type);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(lifetime));
        }
        _entries.Add(
            new ViewRegistration
            {
                TargetName = targetName,
                ViewType = type,
                Lifetime = lifetime,
            }
        );
    }

    public void AddView<TView, TViewModel>(string targetName)
        where TView : FrameworkElement, IView<TViewModel>
        where TViewModel : class
    {
        if (string.IsNullOrEmpty(targetName))
            throw new ArgumentNullException(nameof(targetName));
        var type = typeof(TView);
        _services.AddTransient(sp =>
        {
            var view = ActivatorUtilities.GetServiceOrCreateInstance<TView>(sp);
            view.DataContext = sp.GetRequiredService<TViewModel>();
            return view;
        });
        _entries.Add(
            new ViewRegistration
            {
                TargetName = targetName,
                ViewType = type,
                Lifetime = ServiceLifetime.Transient,
            }
        );
    }
}
