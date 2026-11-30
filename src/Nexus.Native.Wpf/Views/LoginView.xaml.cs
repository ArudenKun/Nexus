using System.Windows.Controls;
using Nexus.ViewModels;

namespace Nexus.Views;

public partial class LoginView : IView<LoginViewModel>
{
    public LoginView()
    {
        InitializeComponent();
    }
}
