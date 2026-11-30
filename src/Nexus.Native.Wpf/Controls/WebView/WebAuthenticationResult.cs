namespace Nexus.Controls.WebView;

public sealed class WebAuthenticationResult
{
    public WebAuthenticationResult(
        string responseData,
        WebAuthenticationStatus responseStatus,
        uint responseErrorDetail
    )
    {
        ResponseData = responseData;
        ResponseStatus = responseStatus;
        ResponseErrorDetail = responseErrorDetail;
    }

    public string ResponseData { get; }
    public WebAuthenticationStatus ResponseStatus { get; }
    public uint ResponseErrorDetail { get; }
}
