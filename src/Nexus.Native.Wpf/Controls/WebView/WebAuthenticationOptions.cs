namespace Nexus.Controls.WebView;

[Flags]
public enum WebAuthenticationOptions
{
    None = 0,
    SilentMode = 1,
    UseTitle = 2,
    UseHttpPost = 4,
    UseCorporateNetwork = 8,
}
