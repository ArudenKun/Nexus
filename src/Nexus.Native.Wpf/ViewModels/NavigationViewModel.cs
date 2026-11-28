using LiteObservableRegions;
using LiteObservableRegions.Abstractions;

namespace Nexus.ViewModels;

public abstract class NavigationViewModel
    : ViewModel,
        INavigationAware,
        Wpf.Ui.Abstractions.Controls.INavigationAware
{
    public virtual void OnNavigatedFrom(NavigationContext context) { }

    public virtual void OnNavigatedTo(NavigationContext context) { }

    public Task OnNavigatedToAsync()
    {
        throw new NotImplementedException();
    }

    public Task OnNavigatedFromAsync()
    {
        throw new NotImplementedException();
    }
}
