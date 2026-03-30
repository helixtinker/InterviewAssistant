using JobTracker.Application.Dtos;

namespace JobTracker.Application.Services;

public interface IInterviewGenerationService
{
    Task<IEnumerable<GeneratedQuestionDto>> GenerateFromUrlAsync(string url);
    Task<IEnumerable<GeneratedQuestionDto>> GenerateFromTextAsync(string text);
    Task<IEnumerable<GeneratedQuestionDto>> GenerateForApplicationAsync(int applicationId);
}
