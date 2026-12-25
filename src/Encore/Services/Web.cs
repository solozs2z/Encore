using System.Net.Http;

namespace Encore.Services;

internal static class Web
{
    public static readonly string Agent = $"Encore/{typeof(Web).Assembly.GetName().Version?.ToString(3)} (Windows optimizer)";

    public static HttpClient Create(string address)
    {
        var client = new HttpClient { BaseAddress = new Uri(address), Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(Agent);
        return client;
    }
}
