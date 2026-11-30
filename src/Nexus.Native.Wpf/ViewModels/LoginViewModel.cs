using System.Collections;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EasyValidate.Abstractions;
using EasyValidate.Attributes;
using Nexus.Events;
using Nexus.Regions;
using Nexus.Services.Auth;
using Nexus.Views;
using R3;
using R3.ObservableEvents;
using Wpf.Ui.Violeta.Controls;

namespace Nexus.ViewModels;

public partial class LoginViewModel : NavigationViewModel, IGenerate, INotifyDataErrorInfo
{
    public LoginViewModel(AuthService authService)
    {
        AuthService = authService;

        this.Events().PropertyChanged.Subscribe(_ => Validate());
    }

    protected AuthService AuthService { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    [NotEmpty(ConditionalMethod = nameof(IsCredentialsLogin))]
    public partial string UserId { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    [NotEmpty(ConditionalMethod = nameof(IsCredentialsLogin))]
    [MinLength(8, ConditionalMethod = nameof(IsCredentialsLogin))]
    public partial string Password { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    [Range(0, 1)]
    public partial int AuthSelectionIndex { get; set; } = 0;

    public IEnumerable GetErrors(string? propertyName)
    {
        var result = Validate("");
    }

    [ObservableProperty]
    public partial bool HasErrors { get; set; }

    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = string.Empty;

    private bool IsCredentialsLogin(IChainResult? result = null) => AuthSelectionIndex is 0;

    private bool CanLogin() =>
        !IsCredentialsLogin() || (!UserId.IsNullOrEmpty() && !Password.IsNullOrEmpty());

    [RelayCommand(CanExecute = nameof(CanLogin))]
    private async Task LoginAsync()
    {
        ErrorMessage = string.Empty;

        var validation = Validate();
        if (validation.HasErrors())
        {
            HasErrors = true;
            ErrorMessage = validation
                .Results.SelectMany(p => p.Results.SelectMany(c => c.Errors))
                .Select(e => $"{e.FormattedMessage}")
                .JoinAsString(Environment.NewLine);
            return;
        }

        try
        {
            await LocalEventBus.PublishAsync(new GlobalBusyEvent(true, "Loading"));

            var authResult = IsCredentialsLogin()
                ? await AuthService.LoginAsync(UserId, Password)
                : await AuthService.LoginAsync();

            if (!authResult.Succeeded)
            {
                Growl.Error(authResult.Error ?? "An error occurred while logging in");
                return;
            }

            await RegionManager.RequestNavigateAsync<MainView>(RegionNames.Main);
        }
        finally
        {
            await LocalEventBus.PublishAsync(new GlobalBusyEvent(false));
        }
    }
}
