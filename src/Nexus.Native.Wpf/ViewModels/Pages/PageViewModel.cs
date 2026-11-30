using System.Windows;
using AutoInterfaceAttributes;
using Humanizer;
using Volo.Abp.DynamicProxy;
using Wpf.Ui.Violeta.Controls.Compat;

namespace Nexus.ViewModels.Pages;

[AutoInterface(Inheritance = [typeof(INavigationViewModel)])]
public abstract class PageViewModel : NavigationViewModel, IPageViewModel
{
    protected PageViewModel()
    {
        var type = ProxyHelper.GetUnProxiedType(this);
        Name = type.Name.Replace("PageViewModel", string.Empty).Humanize(LetterCasing.Title);
    }

    /// <summary>
    /// The Order of the page.
    /// </summary>
    public int Order { get; protected set; } = int.MaxValue;

    /// <summary>
    /// The display name of the page.
    /// </summary>
    public string Name { get; protected set; }

    /// <summary>
    /// Is the Page in the footer
    /// </summary>
    public bool IsFooter { get; protected set; }

    /// <summary>
    /// Is the Page Visible
    /// </summary>
    public Visibility Visibility { get; protected set; } = Visibility.Visible;

    /// <summary>
    /// The icon of the page.
    /// </summary>
    public virtual Symbol IconSymbol { get; } = Symbol.Home;
}
