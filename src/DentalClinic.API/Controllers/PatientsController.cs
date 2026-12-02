using DentalClinic.Application.Common;
using DentalClinic.Application.DTOs;
using DentalClinic.Application.Features;
using DentalClinic.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DentalClinic.API.Controllers;

[ApiController]
[Route("api/patients")]
[Authorize]
public sealed class PatientsController : ControllerBase
{
    private readonly IPatientService _patientService;
    private readonly IPatientAttachmentService _attachmentService;
    private readonly IPatientTimelineService _timelineService;

    public PatientsController(
        IPatientService patientService,
        IPatientAttachmentService attachmentService,
        IPatientTimelineService timelineService)
    {
        _patientService = patientService;
        _attachmentService = attachmentService;
        _timelineService = timelineService;
    }

    [HttpGet]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Receptionist},{ClinicRoles.Doctor},{ClinicRoles.Accountant}")]
    public async Task<ActionResult<PagedResult<PatientListItemDto>>> GetAll(
        [FromQuery] PaginationParams pagination,
        [FromQuery] Gender? gender,
        CancellationToken ct) =>
        Ok(await _patientService.GetAllAsync(pagination, gender, ct));

    [HttpGet("{id:guid}")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Receptionist},{ClinicRoles.Doctor},{ClinicRoles.Accountant}")]
    public async Task<ActionResult<PatientDetailDto>> GetById(Guid id, CancellationToken ct) =>
        Ok(await _patientService.GetByIdAsync(id, ct));

    [HttpPost]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Receptionist},{ClinicRoles.Doctor}")]
    public async Task<ActionResult<PatientDetailDto>> Create([FromBody] CreatePatientRequestDto request, CancellationToken ct)
    {
        var created = await _patientService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Receptionist},{ClinicRoles.Doctor}")]
    public async Task<ActionResult<PatientDetailDto>> Update(Guid id, [FromBody] UpdatePatientRequestDto request, CancellationToken ct) =>
        Ok(await _patientService.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = ClinicRoles.Admin)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _patientService.SoftDeleteAsync(id, ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/attachments")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Doctor}")]
    public async Task<ActionResult<IReadOnlyList<PatientAttachmentDto>>> GetAttachments(Guid id, CancellationToken ct) =>
        Ok(await _attachmentService.GetByPatientAsync(id, ct));

    [HttpPost("{id:guid}/attachments")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Doctor}")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<ActionResult<PatientAttachmentDto>> UploadAttachment(
        Guid id,
        IFormFile file,
        [FromForm] AttachmentCategory category = AttachmentCategory.XRay,
        [FromForm] Guid? medicalRecordId = null,
        [FromForm] string? notes = null,
        CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new ProblemDetails { Title = "No file uploaded", Detail = "Please provide a non-empty file." });
        }

        await using var stream = file.OpenReadStream();
        var created = await _attachmentService.UploadAsync(
            id, medicalRecordId, category, notes, stream, file.FileName, file.ContentType, file.Length, ct);

        return CreatedAtAction(nameof(GetAttachments), new { id }, created);
    }

    [HttpGet("{id:guid}/attachments/{attachmentId:guid}/download")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Doctor}")]
    public async Task<IActionResult> DownloadAttachment(Guid id, Guid attachmentId, CancellationToken ct)
    {
        var (stream, contentType, originalName) = await _attachmentService.DownloadAsync(id, attachmentId, ct);
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(stream, contentType, originalName);
    }

    [HttpGet("{id:guid}/timeline")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Receptionist},{ClinicRoles.Doctor},{ClinicRoles.Accountant}")]
    public async Task<ActionResult<IReadOnlyList<PatientTimelineEventDto>>> GetTimeline(Guid id, CancellationToken ct) =>
        Ok(await _timelineService.GetTimelineAsync(id, ct));

    [HttpDelete("{id:guid}/attachments/{attachmentId:guid}")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Doctor}")]
    public async Task<IActionResult> DeleteAttachment(Guid id, Guid attachmentId, CancellationToken ct)
    {
        await _attachmentService.SoftDeleteAsync(id, attachmentId, ct);
        return NoContent();
    }
}
