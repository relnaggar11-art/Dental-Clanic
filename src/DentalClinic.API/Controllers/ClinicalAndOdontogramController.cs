using DentalClinic.Application.Common;
using DentalClinic.Application.DTOs;
using DentalClinic.Application.Features;
using DentalClinic.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DentalClinic.API.Controllers;

[ApiController]
[Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Doctor}")]
public sealed class MedicalRecordsController : ControllerBase
{
    private readonly IMedicalRecordService _service;

    public MedicalRecordsController(IMedicalRecordService service) => _service = service;

    [HttpGet("api/medical-records")]
    public async Task<ActionResult<PagedResult<MedicalRecordDto>>> GetAll(
        [FromQuery] PaginationParams pagination,
        [FromQuery] Guid? patientId,
        [FromQuery] Guid? doctorId,
        CancellationToken ct) =>
        Ok(await _service.GetAllAsync(pagination, patientId, doctorId, ct));

    [HttpGet("api/patients/{patientId:guid}/medical-records")]
    public async Task<ActionResult<IReadOnlyList<MedicalRecordDto>>> GetByPatient(Guid patientId, CancellationToken ct) =>
        Ok(await _service.GetByPatientAsync(patientId, ct));

    [HttpPost("api/medical-records")]
    [Authorize(Roles = ClinicRoles.Doctor)]
    public async Task<ActionResult<MedicalRecordDto>> Create([FromBody] CreateMedicalRecordRequestDto request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetByPatient), new { patientId = created.PatientId }, created);
    }

    [HttpPut("api/medical-records/{id:guid}")]
    [Authorize(Roles = ClinicRoles.Doctor)]
    public async Task<ActionResult<MedicalRecordDto>> UpdateDraft(Guid id, [FromBody] UpdateMedicalRecordRequestDto request, CancellationToken ct) =>
        Ok(await _service.UpdateDraftAsync(id, request, ct));

    [HttpPost("api/medical-records/{id:guid}/finalize")]
    [Authorize(Roles = ClinicRoles.Doctor)]
    public async Task<ActionResult<MedicalRecordDto>> FinalizeRecord(Guid id, CancellationToken ct) =>
        Ok(await _service.FinalizeAsync(id, ct));

    [HttpPost("api/medical-records/{id:guid}/addenda")]
    [Authorize(Roles = ClinicRoles.Doctor)]
    public async Task<ActionResult<MedicalRecordDto>> AddAddendum(Guid id, [FromBody] AddMedicalRecordAddendumRequestDto request, CancellationToken ct) =>
        Ok(await _service.AddAddendumAsync(id, request, ct));
}

[ApiController]
[Authorize]
public sealed class DentalChartController : ControllerBase
{
    private readonly IDentalChartService _service;

    public DentalChartController(IDentalChartService service) => _service = service;

    [HttpGet("api/dental-chart/catalog")]
    public async Task<ActionResult<DentalCatalogDto>> GetCatalog(CancellationToken ct) =>
        Ok(await _service.GetCatalogAsync(ct));

    [HttpGet("api/patients/{patientId:guid}/dental-chart")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Doctor}")]
    public async Task<ActionResult<PatientDentalChartDto>> GetPatientChart(Guid patientId, CancellationToken ct) =>
        Ok(await _service.GetPatientChartAsync(patientId, ct));

    [HttpPut("api/patients/{patientId:guid}/dental-chart/teeth/{fdiCode:int}/status")]
    [Authorize(Roles = ClinicRoles.Doctor)]
    public async Task<ActionResult<PatientToothChartItemDto>> UpdateToothStatus(
        Guid patientId,
        int fdiCode,
        [FromBody] UpdateToothStatusRequestDto request,
        CancellationToken ct) =>
        Ok(await _service.UpdateToothStatusAsync(patientId, fdiCode, request, ct));

    [HttpPost("api/patients/{patientId:guid}/dental-chart/conditions")]
    [Authorize(Roles = ClinicRoles.Doctor)]
    public async Task<ActionResult<ToothConditionDto>> RecordCondition(
        Guid patientId,
        [FromBody] RecordToothConditionRequestDto request,
        CancellationToken ct)
    {
        var created = await _service.RecordConditionAsync(patientId, request, ct);
        return CreatedAtAction(nameof(GetToothHistory), new { patientId, fdiCode = created.FdiCode }, created);
    }

    [HttpGet("api/patients/{patientId:guid}/dental-chart/teeth/{fdiCode:int}/history")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Doctor}")]
    public async Task<ActionResult<IReadOnlyList<ToothConditionDto>>> GetToothHistory(Guid patientId, int fdiCode, CancellationToken ct) =>
        Ok(await _service.GetToothHistoryAsync(patientId, fdiCode, ct));
}

[ApiController]
[Authorize]
public sealed class TreatmentsAndPrescriptionsController : ControllerBase
{
    private readonly IProcedureService _procedureService;
    private readonly ITreatmentPlanService _planService;
    private readonly IPrescriptionService _prescriptionService;

    public TreatmentsAndPrescriptionsController(
        IProcedureService procedureService,
        ITreatmentPlanService planService,
        IPrescriptionService prescriptionService)
    {
        _procedureService = procedureService;
        _planService = planService;
        _prescriptionService = prescriptionService;
    }

    [HttpGet("api/procedures")]
    public async Task<ActionResult<PagedResult<ProcedureDto>>> GetProcedures(
        [FromQuery] PaginationParams pagination,
        [FromQuery] string? category,
        [FromQuery] bool? isActive,
        CancellationToken ct) =>
        Ok(await _procedureService.GetAllAsync(pagination, category, isActive, ct));

    [HttpPost("api/procedures")]
    [Authorize(Roles = ClinicRoles.Admin)]
    public async Task<ActionResult<ProcedureDto>> CreateProcedure([FromBody] CreateProcedureRequestDto request, CancellationToken ct)
    {
        var created = await _procedureService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetProcedures), new { id = created.Id }, created);
    }

    [HttpPut("api/procedures/{id:guid}")]
    [Authorize(Roles = ClinicRoles.Admin)]
    public async Task<ActionResult<ProcedureDto>> UpdateProcedure(Guid id, [FromBody] UpdateProcedureRequestDto request, CancellationToken ct) =>
        Ok(await _procedureService.UpdateAsync(id, request, ct));

    [HttpGet("api/treatment-plans")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Doctor},{ClinicRoles.Receptionist},{ClinicRoles.Accountant}")]
    public async Task<ActionResult<PagedResult<TreatmentPlanDto>>> GetTreatmentPlans(
        [FromQuery] PaginationParams pagination,
        [FromQuery] Guid? patientId,
        [FromQuery] Guid? doctorId,
        [FromQuery] TreatmentPlanStatus? status,
        CancellationToken ct) =>
        Ok(await _planService.GetAllAsync(pagination, patientId, doctorId, status, ct));

    [HttpGet("api/treatment-plans/{id:guid}")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Doctor},{ClinicRoles.Receptionist},{ClinicRoles.Accountant}")]
    public async Task<ActionResult<TreatmentPlanDto>> GetTreatmentPlanById(Guid id, CancellationToken ct) =>
        Ok(await _planService.GetByIdAsync(id, ct));

    [HttpPost("api/treatment-plans")]
    [Authorize(Roles = ClinicRoles.Doctor)]
    public async Task<ActionResult<TreatmentPlanDto>> CreateTreatmentPlan([FromBody] CreateTreatmentPlanRequestDto request, CancellationToken ct)
    {
        var created = await _planService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetTreatmentPlanById), new { id = created.Id }, created);
    }

    [HttpPut("api/treatment-plans/{id:guid}")]
    [Authorize(Roles = ClinicRoles.Doctor)]
    public async Task<ActionResult<TreatmentPlanDto>> UpdateTreatmentPlan(Guid id, [FromBody] UpdateTreatmentPlanRequestDto request, CancellationToken ct) =>
        Ok(await _planService.UpdateAsync(id, request, ct));

    [HttpPatch("api/treatment-plans/{planId:guid}/items/{itemId:guid}/status")]
    [Authorize(Roles = ClinicRoles.Doctor)]
    public async Task<ActionResult<TreatmentPlanDto>> UpdateTreatmentItemStatus(
        Guid planId,
        Guid itemId,
        [FromBody] UpdateTreatmentItemStatusRequestDto request,
        CancellationToken ct) =>
        Ok(await _planService.UpdateItemStatusAsync(planId, itemId, request, ct));

    [HttpGet("api/patients/{patientId:guid}/prescriptions")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Doctor}")]
    public async Task<ActionResult<IReadOnlyList<PrescriptionDto>>> GetPatientPrescriptions(Guid patientId, CancellationToken ct) =>
        Ok(await _prescriptionService.GetByPatientAsync(patientId, ct));

    [HttpPost("api/prescriptions")]
    [Authorize(Roles = ClinicRoles.Doctor)]
    public async Task<ActionResult<PrescriptionDto>> CreatePrescription([FromBody] CreatePrescriptionRequestDto request, CancellationToken ct)
    {
        var created = await _prescriptionService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetPatientPrescriptions), new { patientId = created.PatientId }, created);
    }
}
