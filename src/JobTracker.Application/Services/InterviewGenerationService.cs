using System.Text.Json;
using JobTracker.Application.Dtos;
using JobTracker.Application.Repositories;

namespace JobTracker.Application.Services;

public class InterviewGenerationService : IInterviewGenerationService
{
    private readonly IAIService _aiService;
    private readonly IJobDescriptionExtractor _extractor;
    private readonly IApplicationRepository _applicationRepository;

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private const string SystemPrompt = """
        You are an expert technical interviewer. Given a job description, generate 10-15 likely technical interview questions with strong example answers.
        Focus exclusively on technical questions — do not include behavioral or experience-based questions.
        Return ONLY a JSON array with no additional text or markdown formatting. Each element must have these exact fields:
        - "questionText": the interview question as a string
        - "answerText": a strong, concise example answer a candidate could give (2-4 sentences)
        - "suggestedType": always "Technical"
        - "suggestedTechTags": an array of relevant technology strings (e.g., ["React", "TypeScript"]) — empty array if none

        Example output:
        [
          {
            "questionText": "How does React's virtual DOM work and why does it improve performance?",
            "answerText": "React maintains a lightweight in-memory representation of the real DOM. When state changes, React diffs the new virtual DOM against the previous one and only applies the minimal set of real DOM updates needed. This batching and diffing avoids costly full-page re-renders.",
            "suggestedType": "Technical",
            "suggestedTechTags": ["React"]
          },
          {
            "questionText": "What is the difference between SQL JOIN types and when would you use each?",
            "answerText": "INNER JOIN returns only rows with matching keys in both tables. LEFT JOIN returns all rows from the left table plus matches from the right. RIGHT and FULL OUTER JOINs extend this to include unmatched rows from the right or both tables respectively. I use LEFT JOIN most often when the related data is optional.",
            "suggestedType": "Technical",
            "suggestedTechTags": ["SQL"]
          }
        ]
        """;

    public InterviewGenerationService(
        IAIService aiService,
        IJobDescriptionExtractor extractor,
        IApplicationRepository applicationRepository)
    {
        _aiService = aiService;
        _extractor = extractor;
        _applicationRepository = applicationRepository;
    }

    public async Task<IEnumerable<GeneratedQuestionDto>> GenerateFromUrlAsync(string url)
    {
        var text = await _extractor.ExtractAsync(url)
            ?? throw new InvalidOperationException(
                "Could not extract content from the provided URL. The page may require login or be unavailable. " +
                "Please paste the job description text instead.");

        return await GenerateFromTextAsync(text);
    }

    public async Task<IEnumerable<GeneratedQuestionDto>> GenerateFromTextAsync(string text)
    {
        var json = await _aiService.GenerateAsync(SystemPrompt, $"Job description:\n\n{text}");
        return ParseResponse(json);
    }

    public async Task<IEnumerable<GeneratedQuestionDto>> GenerateForApplicationAsync(int applicationId)
    {
        var application = await _applicationRepository.GetByIdAsync(applicationId)
            ?? throw new KeyNotFoundException($"Application {applicationId} not found.");

        if (string.IsNullOrWhiteSpace(application.JobPostUrl))
            throw new InvalidOperationException(
                "This application has no job post URL stored. " +
                "Please provide a URL or paste the job description text.");

        return await GenerateFromUrlAsync(application.JobPostUrl);
    }

    private static IEnumerable<GeneratedQuestionDto> ParseResponse(string json)
    {
        var start = json.IndexOf('[');
        var end = json.LastIndexOf(']');

        if (start == -1 || end == -1 || end <= start)
            throw new InvalidOperationException("AI response did not contain a valid JSON array. The response may have been truncated.");

        var arrayJson = json[start..(end + 1)];

        try
        {
            return JsonSerializer.Deserialize<IEnumerable<GeneratedQuestionDto>>(arrayJson, JsonOptions) ?? [];
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                "AI response JSON was malformed or truncated. Try a shorter job description or reduce the number of requested questions.",
                ex);
        }
    }
}
