namespace JobTracker.Application.Services;

public interface IAIService
{
    Task<string> GenerateAsync(string systemPrompt, string userMessage);
    Task<string> GenerateFromImageAsync(string systemPrompt, string base64Image, string mediaType);
}
