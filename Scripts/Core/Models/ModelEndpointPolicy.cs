using System;
namespace SignalFront;
public static class ModelEndpointPolicy
{
    public static Uri CompletionUri(string baseUrl)
    {
        if(!Uri.TryCreate(baseUrl.Trim(),UriKind.Absolute,out var uri)||
            (uri.Scheme!="https"&&!(uri.Scheme=="http"&&uri.IsLoopback))||
            uri.UserInfo!=""||uri.Query!=""||uri.Fragment!="")
            throw new ArgumentException("Use an HTTPS base URL, or HTTP on localhost, without credentials or query parameters.");
        return new Uri(uri.AbsoluteUri.TrimEnd('/')+"/chat/completions");
    }
}
