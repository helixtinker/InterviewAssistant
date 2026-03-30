using FluentAssertions;
using JobTracker.Application.Repositories;
using JobTracker.Application.Services;
using JobTracker.Domain;
using Moq;
using Xunit;

namespace JobTracker.Tests.Services;

public class InterviewGenerationServiceTests
{
    private readonly Mock<IAIService> _mockAI;
    private readonly Mock<IJobDescriptionExtractor> _mockExtractor;
    private readonly Mock<IApplicationRepository> _mockRepo;
    private readonly InterviewGenerationService _service;

    private const string ValidJson = """
        [
          {
            "questionText": "How does the .NET GC work?",
            "answerText": "The GC uses a generational model with three generations.",
            "suggestedType": "Technical",
            "suggestedTechTags": [".NET", "C#"]
          },
          {
            "questionText": "What is dependency injection?",
            "answerText": "DI is a pattern where dependencies are provided to a class rather than created by it.",
            "suggestedType": "Technical",
            "suggestedTechTags": []
          }
        ]
        """;

    public InterviewGenerationServiceTests()
    {
        _mockAI = new Mock<IAIService>();
        _mockExtractor = new Mock<IJobDescriptionExtractor>();
        _mockRepo = new Mock<IApplicationRepository>();
        _service = new InterviewGenerationService(_mockAI.Object, _mockExtractor.Object, _mockRepo.Object);
    }

    // ── GenerateFromTextAsync ────────────────────────────────────────────────

    [Fact]
    public async Task GenerateFromTextAsync_ReturnsQuestions_WhenAIResponseIsValid()
    {
        _mockAI.Setup(ai => ai.GenerateAsync(It.IsAny<string>(), It.IsAny<string>()))
               .ReturnsAsync(ValidJson);

        var result = await _service.GenerateFromTextAsync("some job description text");

        result.Should().HaveCount(2);
        result.Should().ContainSingle(q => q.QuestionText == "How does the .NET GC work?");
        result.Should().ContainSingle(q => q.SuggestedTechTags.Contains(".NET"));
    }

    [Fact]
    public async Task GenerateFromTextAsync_PassesTextToAIService()
    {
        _mockAI.Setup(ai => ai.GenerateAsync(It.IsAny<string>(), It.IsAny<string>()))
               .ReturnsAsync(ValidJson);

        await _service.GenerateFromTextAsync("C# developer role");

        _mockAI.Verify(
            ai => ai.GenerateAsync(It.IsAny<string>(), It.Is<string>(s => s.Contains("C# developer role"))),
            Times.Once);
    }

    [Fact]
    public async Task GenerateFromTextAsync_ThrowsInvalidOperationException_WhenAIReturnsNoJsonArray()
    {
        _mockAI.Setup(ai => ai.GenerateAsync(It.IsAny<string>(), It.IsAny<string>()))
               .ReturnsAsync("Sorry, I cannot help with that.");

        var act = () => _service.GenerateFromTextAsync("job description");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*valid JSON array*");
    }

    [Fact]
    public async Task GenerateFromTextAsync_ThrowsInvalidOperationException_WhenAIReturnsMalformedJson()
    {
        // Has a ']' (from the empty suggestedTechTags array) so the extractor finds start/end,
        // but the resulting substring is still invalid JSON (missing closing } and outer ]).
        _mockAI.Setup(ai => ai.GenerateAsync(It.IsAny<string>(), It.IsAny<string>()))
               .ReturnsAsync("""[ { "questionText": "truncated", "suggestedTechTags": [] """);

        var act = () => _service.GenerateFromTextAsync("job description");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*malformed or truncated*");
    }

    // ── GenerateFromUrlAsync ─────────────────────────────────────────────────

    [Fact]
    public async Task GenerateFromUrlAsync_ReturnsQuestions_WhenExtractorSucceeds()
    {
        _mockExtractor.Setup(e => e.ExtractAsync(It.IsAny<string>()))
                      .ReturnsAsync("extracted job description text");
        _mockAI.Setup(ai => ai.GenerateAsync(It.IsAny<string>(), It.IsAny<string>()))
               .ReturnsAsync(ValidJson);

        var result = await _service.GenerateFromUrlAsync("https://example.com/job");

        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task GenerateFromUrlAsync_ThrowsInvalidOperationException_WhenExtractorReturnsNull()
    {
        _mockExtractor.Setup(e => e.ExtractAsync(It.IsAny<string>()))
                      .ReturnsAsync((string?)null);

        var act = () => _service.GenerateFromUrlAsync("https://example.com/job");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Could not extract content*");
    }

    // ── GenerateForApplicationAsync ──────────────────────────────────────────

    [Fact]
    public async Task GenerateForApplicationAsync_ThrowsKeyNotFoundException_WhenApplicationNotFound()
    {
        _mockRepo.Setup(r => r.GetByIdAsync(It.IsAny<int>()))
                 .ReturnsAsync((JobApplication?)null);

        var act = () => _service.GenerateForApplicationAsync(99);

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*99*");
    }

    [Fact]
    public async Task GenerateForApplicationAsync_ThrowsInvalidOperationException_WhenApplicationHasNoUrl()
    {
        _mockRepo.Setup(r => r.GetByIdAsync(1))
                 .ReturnsAsync(new JobApplication { ApplicationId = 1, JobPostUrl = null });

        var act = () => _service.GenerateForApplicationAsync(1);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*no job post URL*");
    }

    [Fact]
    public async Task GenerateForApplicationAsync_ReturnsQuestions_WhenApplicationHasUrl()
    {
        _mockRepo.Setup(r => r.GetByIdAsync(1))
                 .ReturnsAsync(new JobApplication { ApplicationId = 1, JobPostUrl = "https://example.com/job" });
        _mockExtractor.Setup(e => e.ExtractAsync("https://example.com/job"))
                      .ReturnsAsync("extracted job description");
        _mockAI.Setup(ai => ai.GenerateAsync(It.IsAny<string>(), It.IsAny<string>()))
               .ReturnsAsync(ValidJson);

        var result = await _service.GenerateForApplicationAsync(1);

        result.Should().HaveCount(2);
    }
}
