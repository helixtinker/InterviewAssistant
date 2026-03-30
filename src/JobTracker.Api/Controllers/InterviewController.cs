using JobTracker.Application.Dtos;
using JobTracker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.Api.Controllers;

[Authorize]
[ApiController]
[Route("api")]
public class InterviewController : ControllerBase
{
    private readonly IInterviewGenerationService _generationService;

    public InterviewController(IInterviewGenerationService generationService)
    {
        _generationService = generationService;
    }

    /// <summary>
    /// Generates technical interview questions using the job post URL stored on the specified application.
    /// Returns 422 if the application has no URL or if the page cannot be scraped.
    /// </summary>
    [HttpPost("applications/{id}/generate-questions")]
    public async Task<ActionResult<IEnumerable<GeneratedQuestionDto>>> GenerateForApplication(int id)
    {
        try
        {
            var questions = await _generationService.GenerateForApplicationAsync(id);
            return Ok(questions);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return UnprocessableEntity(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Generates technical interview questions from a URL or pasted job description text.
    /// Provide either a <c>url</c> or <c>text</c> field via multipart/form-data — not both.
    /// Text input takes priority if both are supplied.
    /// </summary>
    [HttpPost("interview/generate-questions")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<IEnumerable<GeneratedQuestionDto>>> Generate([FromForm] GenerateQuestionsRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Url) && string.IsNullOrWhiteSpace(request.Text))
            return BadRequest(new { message = "Provide either a 'url' or 'text' field." });

        try
        {
            var questions = !string.IsNullOrWhiteSpace(request.Text)
                ? await _generationService.GenerateFromTextAsync(request.Text)
                : await _generationService.GenerateFromUrlAsync(request.Url!);

            return Ok(questions);
        }
        catch (InvalidOperationException ex)
        {
            return UnprocessableEntity(new { message = ex.Message });
        }
    }
}
