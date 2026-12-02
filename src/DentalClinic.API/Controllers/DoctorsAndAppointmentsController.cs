using DentalClinic.Application.Common;
using DentalClinic.Application.DTOs;
using DentalClinic.Application.Features;
using DentalClinic.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DentalClinic.API.Controllers;

[ApiController]
[Route("api/doctors")]
[Authorize]
public sealed class DoctorsController : ControllerBase
{
    private readonly IDoctorService _doctorService;

    public DoctorsController(IDoctorService doctorService) => _doctorService = doctorService;

    [HttpGet]
    public async Task<ActionResult<PagedResult<DoctorDto>>> GetAll(
        [FromQuery] PaginationParams pagination,
        [FromQuery] string? specialization,
        [FromQuery] bool? isActive,
        CancellationToken ct) =>
        Ok(await _doctorService.GetAllAsync(pagination, specialization, isActive, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DoctorDto>> GetById(Guid id, CancellationToken ct) =>
        Ok(await _doctorService.GetByIdAsync(id, ct));

    [HttpPost]
    [Authorize(Roles = ClinicRoles.Admin)]
    public async Task<ActionResult<DoctorDto>> Create([FromBody] CreateDoctorRequestDto request, CancellationToken ct)
    {
        var created = await _doctorService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = ClinicRoles.Admin)]
    public async Task<ActionResult<DoctorDto>> Update(Guid id, [FromBody] UpdateDoctorRequestDto request, CancellationToken ct) =>
        Ok(await _doctorService.UpdateAsync(id, request, ct));

    [HttpPut("{id:guid}/schedules")]
    [Authorize(Roles = ClinicRoles.Admin)]
    public async Task<ActionResult<DoctorDto>> UpdateSchedules(Guid id, [FromBody] UpdateDoctorSchedulesRequestDto request, CancellationToken ct) =>
        Ok(await _doctorService.UpdateSchedulesAsync(id, request, ct));

    [HttpGet("{id:guid}/time-off")]
    public async Task<ActionResult<IReadOnlyList<DoctorTimeOffDto>>> GetTimeOff(Guid id, [FromQuery] DateTime? fromUtc, CancellationToken ct) =>
        Ok(await _doctorService.GetTimeOffsAsync(id, fromUtc, ct));

    [HttpPost("{id:guid}/time-off")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Doctor}")]
    public async Task<ActionResult<DoctorTimeOffDto>> AddTimeOff(Guid id, [FromBody] CreateDoctorTimeOffRequestDto request, CancellationToken ct)
    {
        var created = await _doctorService.AddTimeOffAsync(id, request, ct);
        return CreatedAtAction(nameof(GetTimeOff), new { id }, created);
    }

    [HttpGet("{id:guid}/availability")]
    public async Task<ActionResult<DoctorAvailabilityDto>> GetAvailability(
        Guid id,
        [FromQuery] DateOnly date,
        [FromQuery] int? durationMinutes,
        CancellationToken ct) =>
        Ok(await _doctorService.GetAvailabilityAsync(id, date, durationMinutes, ct));
}

[ApiController]
[Route("api/appointments")]
[Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Receptionist},{ClinicRoles.Doctor}")]
public sealed class AppointmentsController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public AppointmentsController(IAppointmentService appointmentService) => _appointmentService = appointmentService;

    [HttpGet]
    public async Task<ActionResult<PagedResult<AppointmentDto>>> GetAll(
        [FromQuery] PaginationParams pagination,
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] Guid? doctorId,
        [FromQuery] Guid? patientId,
        [FromQuery] AppointmentStatus? status,
        CancellationToken ct) =>
        Ok(await _appointmentService.GetAllAsync(pagination, fromUtc, toUtc, doctorId, patientId, status, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AppointmentDto>> GetById(Guid id, CancellationToken ct) =>
        Ok(await _appointmentService.GetByIdAsync(id, ct));

    [HttpGet("upcoming-reminders")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Receptionist}")]
    public async Task<ActionResult<IReadOnlyList<AppointmentReminderDto>>> GetUpcomingReminders([FromQuery] int hoursAhead = 24, CancellationToken ct = default) =>
        Ok(await _appointmentService.GetUpcomingRemindersAsync(hoursAhead, ct));

    [HttpPost]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Receptionist}")]
    public async Task<ActionResult<AppointmentDto>> Create([FromBody] CreateAppointmentRequestDto request, CancellationToken ct)
    {
        var created = await _appointmentService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Receptionist}")]
    public async Task<ActionResult<AppointmentDto>> Reschedule(Guid id, [FromBody] RescheduleAppointmentRequestDto request, CancellationToken ct) =>
        Ok(await _appointmentService.RescheduleAsync(id, request, ct));

    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<AppointmentDto>> UpdateStatus(Guid id, [FromBody] UpdateAppointmentStatusRequestDto request, CancellationToken ct) =>
        Ok(await _appointmentService.UpdateStatusAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Receptionist}")]
    public async Task<IActionResult> Cancel(Guid id, [FromQuery] string? reason, [FromHeader(Name = "If-Match")] string? rowVersionBase64, CancellationToken ct)
    {
        var rowVersion = string.IsNullOrWhiteSpace(rowVersionBase64) ? [] : Convert.FromBase64String(rowVersionBase64);
        await _appointmentService.CancelAsync(id, reason, rowVersion, ct);
        return NoContent();
    }
}
