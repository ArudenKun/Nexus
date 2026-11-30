using AsyncNavigation.Abstractions;
using Nexus.ViewModels;
using Volo.Abp.DependencyInjection;

namespace Nexus.Views;

public interface IView<out TViewModel> : IView, ITransientDependency
    where TViewModel : class, IViewModel { }
