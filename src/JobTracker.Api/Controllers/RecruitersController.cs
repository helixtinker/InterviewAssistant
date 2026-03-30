using JobTracker.Application.Dtos;
using JobTracker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class RecruitersController : ControllerBase
{
    private readonly IRecruiterService _recruiterService;

    public RecruitersController(IRecruiterService recruiterService)
    {
        _recruiterService = recruiterService;
    }

    /// <summary>Returns all recruiters.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<RecruiterDto>>> GetAll()
    {
        var recruiters = await _recruiterService.GetAllAsync();
        return Ok(recruiters);
    }

    /// <summary>Returns a single recruiter by ID.</summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<RecruiterDto>> GetById(int id)
    {
        var recruiter = await _recruiterService.GetByIdAsync(id);
        if (recruiter is null)
            return NotFound();

        return Ok(recruiter);
    }

    /// <summary>Returns all recruiters associated with the specified company name.</summary>
    [HttpGet("by-company/{company}")]
    public async Task<ActionResult<IEnumerable<RecruiterDto>>> GetByCompany(string company)
    {
        var recruiters = await _recruiterService.GetByCompanyAsync(company);
        return Ok(recruiters);
    }

    /// <summary>Creates a new recruiter contact.</summary>
    [HttpPost]
    public async Task<ActionResult<RecruiterDto>> Create(CreateRecruiterDto createDto)
    {
        var recruiter = await _recruiterService.CreateAsync(createDto);
        return CreatedAtAction(nameof(GetById), new { id = recruiter.RecruiterId }, recruiter);
    }

    /// <summary>Updates an existing recruiter contact.</summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<RecruiterDto>> Update(int id, UpdateRecruiterDto updateDto)
    {
        var recruiter = await _recruiterService.UpdateAsync(id, updateDto);
        if (recruiter is null)
            return NotFound();

        return Ok(recruiter);
    }

    /// <summary>Deletes a recruiter contact by ID.</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var found = await _recruiterService.DeleteAsync(id);
        if (!found)
            return NotFound();

        return NoContent();
    }
}
