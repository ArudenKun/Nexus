using AsyncNavigation.Abstractions;
using Nexus.Regions;
using Nexus.ViewModels;
using Nexus.Views;
using ReactiveMarbles.Extensions.Hosting.Wpf;

namespace Nexus;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : IWpfShell
{
    public MainWindow(MainWindowViewModel viewModel, IRegionManager regionManager)
    {
        DataContext = ViewModel = viewModel;
        RegionManager = regionManager;
        InitializeComponent();
    }

    protected MainWindowViewModel ViewModel { get; }
    protected IRegionManager RegionManager { get; }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);

        RegionManager.RequestNavigateAsync<LoginView>(RegionNames.Main);
    }
}
