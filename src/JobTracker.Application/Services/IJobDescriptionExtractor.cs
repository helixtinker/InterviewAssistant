namespace JobTracker.Application.Services;

public interface IJobDescriptionExtractor
{
    Task<string?> ExtractAsync(string url);
}
