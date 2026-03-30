using System.Text.RegularExpressions;
using HtmlAgilityPack;
using JobTracker.Application.Services;

namespace JobTracker.Infrastructure.Scraping;

public class HttpJobDescriptionExtractor : IJobDescriptionExtractor
{
    private readonly HttpClient _httpClient;

    public HttpJobDescriptionExtractor(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation(
            "User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
        _httpClient.Timeout = TimeSpan.FromSeconds(15);
    }

    public async Task<string?> ExtractAsync(string url)
    {
        try
        {
            var html = await _httpClient.GetStringAsync(url);

            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            // Remove boilerplate nodes
            var nodesToRemove = doc.DocumentNode
                .SelectNodes("//script|//style|//nav|//footer|//header|//aside|//noscript");
            foreach (var node in (nodesToRemove ?? Enumerable.Empty<HtmlNode>()).ToList())
                node.Remove();

            var text = doc.DocumentNode.InnerText;

            // Collapse whitespace
            text = Regex.Replace(text, @"\s+", " ").Trim();

            return string.IsNullOrWhiteSpace(text) ? null : text;
        }
        catch
        {
            return null;
        }
    }
}
