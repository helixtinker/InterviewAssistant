namespace JobTracker.Application.Dtos;

public class GenerateQuestionsRequestDto
{
    public string? Url { get; set; }
    public string? Text { get; set; }
}

public class GeneratedQuestionDto
{
    public string QuestionText { get; set; } = string.Empty;
    public string? AnswerText { get; set; }
    public string SuggestedType { get; set; } = string.Empty;
    public IEnumerable<string> SuggestedTechTags { get; set; } = [];
}
