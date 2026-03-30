using System.Text;
using System.Text.Json;
using JobTracker.Application.Services;
using Microsoft.Extensions.Configuration;

namespace JobTracker.Infrastructure.AI;

public class ClaudeAIService : IAIService
{
    private readonly HttpClient _httpClient;
    private readonly string _model;

    public ClaudeAIService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        var apiKey = configuration["AI:ApiKey"]
            ?? throw new InvalidOperationException("AI:ApiKey is not configured.");
        _model = configuration["AI:Model"] ?? "claude-haiku-4-5-20251001";

        _httpClient.BaseAddress = new Uri("https://api.anthropic.com");
        _httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
    }

    public async Task<string> GenerateAsync(string systemPrompt, string userMessage)
    {
        var requestBody = new
        {
            model = _model,
            max_tokens = 4096,
            system = systemPrompt,
            messages = new[]
            {
                new { role = "user", content = userMessage }
            }
        };

        var response = await PostAsync(requestBody);
        return ExtractText(response);
    }

    public async Task<string> GenerateFromImageAsync(string systemPrompt, string base64Image, string mediaType)
    {
        var requestBody = new
        {
            model = _model,
            max_tokens = 2048,
            system = systemPrompt,
            messages = new[]
            {
                new
                {
                    role = "user",
                    content = new object[]
                    {
                        new
                        {
                            type = "image",
                            source = new
                            {
                                type = "base64",
                                media_type = mediaType,
                                data = base64Image
                            }
                        },
                        new
                        {
                            type = "text",
                            text = "This is a screenshot of a job description. Generate interview questions based on the visible content."
                        }
                    }
                }
            }
        };

        var response = await PostAsync(requestBody);
        return ExtractText(response);
    }

    private async Task<string> PostAsync(object requestBody)
    {
        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await _httpClient.PostAsync("/v1/messages", content);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    private static string ExtractText(string responseJson)
    {
        using var doc = JsonDocument.Parse(responseJson);
        return doc.RootElement
            .GetProperty("content")[0]
            .GetProperty("text")
            .GetString() ?? string.Empty;
    }
}
