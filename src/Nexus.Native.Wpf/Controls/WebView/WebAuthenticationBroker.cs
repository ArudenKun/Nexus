using System.IO;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Wpf.Ui.Violeta.Controls;

namespace Nexus.Controls.WebView;

public static class WebAuthenticationBroker
{
    /// <summary>
    /// Optional factory to customize the CoreWebView2Environment (e.g., custom UserDataFolder).
    /// </summary>
    public static Func<Task<CoreWebView2Environment>>? EnvironmentFactory { get; set; }

    public static Task<WebAuthenticationResult> AuthenticateAsync(
        Uri requestUri,
        Uri callbackUri,
        CancellationToken cancellationToken = default
    ) =>
        AuthenticateAsync(
            WebAuthenticationOptions.None,
            requestUri,
            callbackUri,
            cancellationToken
        );

    public static Task<WebAuthenticationResult> AuthenticateAsync(
        Uri requestUri,
        Uri callbackUri,
        WebAuthenticationOptions options,
        CancellationToken cancellationToken = default
    ) => AuthenticateAsync(options, requestUri, callbackUri, cancellationToken);

    public static Task<WebAuthenticationResult> AuthenticateAsync(
        WebAuthenticationOptions options,
        Uri requestUri,
        Uri callbackUri,
        CancellationToken cancellationToken = default
    )
    {
        if (requestUri is null)
            throw new ArgumentNullException(nameof(requestUri));
        if (callbackUri is null)
            throw new ArgumentNullException(nameof(callbackUri));

        var dispatcher = Application.Current?.Dispatcher
            ?? throw new InvalidOperationException(
                "A running WPF Application with a valid Dispatcher is required."
            );

        return dispatcher
            .InvokeAsync(() =>
                RunAuthenticationDialogAsync(options, requestUri, callbackUri, cancellationToken)
            )
            .Task.Unwrap();
    }

    private static async Task<WebAuthenticationResult> RunAuthenticationDialogAsync(
        WebAuthenticationOptions options,
        Uri requestUri,
        Uri callbackUri,
        CancellationToken cancellationToken
    )
    {
        var tcs = new TaskCompletionSource<WebAuthenticationResult>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );

        bool isSilent = options.HasFlag(WebAuthenticationOptions.SilentMode);
        bool useTitle = options.HasFlag(WebAuthenticationOptions.UseTitle);

        var owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
            ?? Application.Current.MainWindow;

        var webView = new WebView2();
        var window = new ContentWindow()
        {
            Control = new ContentWindowControl { Title = "Sign In", Content = webView },
            Title = "Sign In",
            Width = 480,
            Height = 680,
            WindowStartupLocation =
                owner != null
                    ? WindowStartupLocation.CenterOwner
                    : WindowStartupLocation.CenterScreen,
            ResizeMode = ResizeMode.CanResize,
            ShowInTaskbar = !isSilent,
        };

        if (owner != null && owner != window && owner.IsLoaded)
        {
            window.Owner = owner;
        }

        await using var ctr = cancellationToken.Register(() =>
        {
            window.Dispatcher.InvokeAsync(() =>
            {
                if (
                    tcs.TrySetResult(
                        new WebAuthenticationResult(
                            string.Empty,
                            WebAuthenticationStatus.UserCancel,
                            0
                        )
                    )
                )
                {
                    window.Close();
                }
            });
        });

        window.Closed += (_, _) =>
        {
            tcs.TrySetResult(
                new WebAuthenticationResult(string.Empty, WebAuthenticationStatus.UserCancel, 0)
            );
            webView.Dispose();
        };

        try
        {
            if (isSilent)
            {
                // WebView2 requires a Win32 HWND to initialize CoreWebView2 without calling Show()
                new WindowInteropHelper(window).EnsureHandle();
            }
            else
            {
                window.Show();
            }

            var environment = EnvironmentFactory != null ? await EnvironmentFactory() : null;

            await webView.EnsureCoreWebView2Async(environment);

            var coreWebView = webView.CoreWebView2;

            if (useTitle)
            {
                coreWebView.DocumentTitleChanged += (_, _) =>
                {
                    if (!string.IsNullOrWhiteSpace(coreWebView.DocumentTitle))
                    {
                        window.Title = coreWebView.DocumentTitle;
                    }
                };
            }

            // Keep OAuth federated popups inside the broker window
            coreWebView.NewWindowRequested += (_, e) =>
            {
                e.Handled = true;
                if (!string.IsNullOrEmpty(e.Uri))
                {
                    coreWebView.Navigate(e.Uri);
                }
            };

            coreWebView.NavigationStarting += (_, e) =>
            {
                if (IsCallbackUri(e.Uri, callbackUri))
                {
                    e.Cancel = true;
                    if (
                        tcs.TrySetResult(
                            new WebAuthenticationResult(e.Uri, WebAuthenticationStatus.Success, 0)
                        )
                    )
                    {
                        window.Close();
                    }
                }
            };

            coreWebView.NavigationCompleted += (_, e) =>
            {
                if (tcs.Task.IsCompleted)
                {
                    return;
                }

                if (!e.IsSuccess)
                {
                    // Ignore ConnectionAborted triggered when we cancel navigation on callback match
                    if (e.WebErrorStatus == CoreWebView2WebErrorStatus.ConnectionAborted)
                    {
                        return;
                    }

                    uint errorDetail =
                        e.HttpStatusCode > 0 ? (uint)e.HttpStatusCode : (uint)e.WebErrorStatus;

                    if (
                        tcs.TrySetResult(
                            new WebAuthenticationResult(
                                string.Empty,
                                WebAuthenticationStatus.ErrorHttp,
                                errorDetail
                            )
                        )
                    )
                    {
                        window.Close();
                    }

                    return;
                }

                // In SilentMode, if initial/redirect navigation finishes without hitting callbackUri,
                // interactive login is required and silent auth fails.
                if (isSilent)
                {
                    if (
                        tcs.TrySetResult(
                            new WebAuthenticationResult(
                                string.Empty,
                                WebAuthenticationStatus.UserCancel,
                                0
                            )
                        )
                    )
                    {
                        window.Close();
                    }
                }
            };

            if (options.HasFlag(WebAuthenticationOptions.UseHttpPost))
            {
                var request = coreWebView.Environment.CreateWebResourceRequest(
                    requestUri.AbsoluteUri,
                    "POST",
                    Stream.Null,
                    "Content-Type: application/x-www-form-urlencoded"
                );
                coreWebView.NavigateWithWebResourceRequest(request);
            }
            else
            {
                coreWebView.Navigate(requestUri.AbsoluteUri);
            }

            return await tcs.Task;
        }
        catch
        {
            window.Close();
            throw;
        }
    }

    private static bool IsCallbackUri(string? candidateUriString, Uri callbackUri)
    {
        if (string.IsNullOrEmpty(candidateUriString))
        {
            return false;
        }

        string expected = callbackUri.AbsoluteUri;

        if (!candidateUriString.StartsWith(expected, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        // Ensure boundary safety (e.g., https://app/cb matches https://app/cb?code=1 but not https://app/cb2)
        if (candidateUriString.Length == expected.Length)
        {
            return true;
        }

        char nextChar = candidateUriString[expected.Length];
        return expected.EndsWith('/') || nextChar is '?' or '#' or '/';
    }
}
