using DentalClinic.Application.Common;
using DentalClinic.Application.DTOs;
using DentalClinic.Application.Interfaces;
using DentalClinic.Domain.Common;
using DentalClinic.Domain.Entities;
using DentalClinic.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Application.Features;

public interface IProcedureService
{
    Task<PagedResult<ProcedureDto>> GetAllAsync(PaginationParams pagination, string? category, bool? isActive, CancellationToken cancellationToken = default);
    Task<ProcedureDto> CreateAsync(CreateProcedureRequestDto request, CancellationToken cancellationToken = default);
    Task<ProcedureDto> UpdateAsync(Guid id, UpdateProcedureRequestDto request, CancellationToken cancellationToken = default);
}

public interface ITreatmentPlanService
{
    Task<PagedResult<TreatmentPlanDto>> GetAllAsync(PaginationParams pagination, Guid? patientId, Guid? doctorId, TreatmentPlanStatus? status, CancellationToken cancellationToken = default);
    Task<TreatmentPlanDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TreatmentPlanDto> CreateAsync(CreateTreatmentPlanRequestDto request, CancellationToken cancellationToken = default);
    Task<TreatmentPlanDto> UpdateAsync(Guid id, UpdateTreatmentPlanRequestDto request, CancellationToken cancellationToken = default);
    Task<TreatmentPlanDto> UpdateItemStatusAsync(Guid planId, Guid itemId, UpdateTreatmentItemStatusRequestDto request, CancellationToken cancellationToken = default);
}

public interface IPrescriptionService
{
    Task<IReadOnlyList<PrescriptionDto>> GetByPatientAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<PrescriptionDto> CreateAsync(CreatePrescriptionRequestDto request, CancellationToken cancellationToken = default);
}

public sealed class ProcedureService : IProcedureService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IAuditService _audit;

    public ProcedureService(IApplicationDbContext db, ICurrentUserService currentUser, IDateTimeProvider clock, IAuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
    }

    public async Task<PagedResult<ProcedureDto>> GetAllAsync(PaginationParams pagination, string? category, bool? isActive, CancellationToken cancellationToken = default)
    {
        var query = _db.Procedures.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(pagination.Search))
        {
            var term = pagination.Search.Trim();
            query = query.Where(p => p.Code.Contains(term) || p.Name.Contains(term) || p.Category.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            var cat = category.Trim();
            query = query.Where(p => p.Category == cat);
        }

        if (isActive.HasValue)
        {
            query = query.Where(p => p.IsActive == isActive.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(p => p.Category).ThenBy(p => p.Name)
            .Skip((pagination.NormalizedPageNumber - 1) * pagination.NormalizedPageSize)
            .Take(pagination.NormalizedPageSize)
            .Select(p => new ProcedureDto(p.Id, p.Code, p.Name, p.Category, p.DefaultPrice, p.EstimatedMinutes, p.RequiresTooth, p.IsActive))
            .ToListAsync(cancellationToken);

        return new PagedResult<ProcedureDto>(items, pagination.NormalizedPageNumber, pagination.NormalizedPageSize, totalCount);
    }

    public async Task<ProcedureDto> CreateAsync(CreateProcedureRequestDto request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.Procedures.AnyAsync(p => p.Code == code, cancellationToken))
        {
            throw new ConflictException($"Procedure code '{code}' already exists.");
        }

        var procedure = new Procedure
        {
            Code = code,
            Name = request.Name.Trim(),
            Category = request.Category.Trim(),
            DefaultPrice = decimal.Round(request.DefaultPrice, 2, MidpointRounding.AwayFromZero),
            EstimatedMinutes = request.EstimatedMinutes,
            RequiresTooth = request.RequiresTooth,
            IsActive = true,
            CreatedAtUtc = _clock.UtcNow,
            CreatedByUserId = _currentUser.UserId
        };

        _db.Procedures.Add(procedure);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("ProcedureCreated", nameof(Procedure), procedure.Id.ToString(), null, new { procedure.Code, procedure.DefaultPrice }, cancellationToken: cancellationToken);

        return new ProcedureDto(procedure.Id, procedure.Code, procedure.Name, procedure.Category, procedure.DefaultPrice, procedure.EstimatedMinutes, procedure.RequiresTooth, procedure.IsActive);
    }

    public async Task<ProcedureDto> UpdateAsync(Guid id, UpdateProcedureRequestDto request, CancellationToken cancellationToken = default)
    {
        var procedure = await _db.Procedures.FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Procedure), id);

        procedure.Name = request.Name.Trim();
        procedure.Category = request.Category.Trim();
        procedure.DefaultPrice = decimal.Round(request.DefaultPrice, 2, MidpointRounding.AwayFromZero);
        procedure.EstimatedMinutes = request.EstimatedMinutes;
        procedure.RequiresTooth = request.RequiresTooth;
        procedure.IsActive = request.IsActive;
        procedure.UpdatedAtUtc = _clock.UtcNow;
        procedure.UpdatedByUserId = _currentUser.UserId;

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("ProcedureUpdated", nameof(Procedure), procedure.Id.ToString(), null, new { procedure.Code, procedure.DefaultPrice, procedure.IsActive }, cancellationToken: cancellationToken);

        return new ProcedureDto(procedure.Id, procedure.Code, procedure.Name, procedure.Category, procedure.DefaultPrice, procedure.EstimatedMinutes, procedure.RequiresTooth, procedure.IsActive);
    }
}

public sealed class TreatmentPlanService : ITreatmentPlanService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IAuditService _audit;

    public TreatmentPlanService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock,
        IAuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
    }

    public async Task<PagedResult<TreatmentPlanDto>> GetAllAsync(PaginationParams pagination, Guid? patientId, Guid? doctorId, TreatmentPlanStatus? status, CancellationToken cancellationToken = default)
    {
        var query = _db.TreatmentPlans.AsNoTracking()
            .Include(tp => tp.Patient)
            .Include(tp => tp.Doctor)
            .Include(tp => tp.Items).ThenInclude(i => i.Procedure)
            .Include(tp => tp.Items).ThenInclude(i => i.InvoiceItem)
            .AsQueryable();

        if (patientId.HasValue) query = query.Where(tp => tp.PatientId == patientId.Value);
        if (doctorId.HasValue) query = query.Where(tp => tp.DoctorId == doctorId.Value);
        if (status.HasValue) query = query.Where(tp => tp.Status == status.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var plans = await query
            .OrderByDescending(tp => tp.CreatedAtUtc)
            .Skip((pagination.NormalizedPageNumber - 1) * pagination.NormalizedPageSize)
            .Take(pagination.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<TreatmentPlanDto>(plans.Select(MapDto).ToList(), pagination.NormalizedPageNumber, pagination.NormalizedPageSize, totalCount);
    }

    public async Task<TreatmentPlanDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var plan = await _db.TreatmentPlans.AsNoTracking()
            .Include(tp => tp.Patient)
            .Include(tp => tp.Doctor)
            .Include(tp => tp.Items).ThenInclude(i => i.Procedure)
            .Include(tp => tp.Items).ThenInclude(i => i.InvoiceItem)
            .FirstOrDefaultAsync(tp => tp.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(TreatmentPlan), id);

        return MapDto(plan);
    }

    public async Task<TreatmentPlanDto> CreateAsync(CreateTreatmentPlanRequestDto request, CancellationToken cancellationToken = default)
    {
        var doctorId = _currentUser.DoctorId
            ?? throw new ForbiddenAccessException("Only Doctors may create treatment plans.");

        if (!await _db.Patients.AnyAsync(p => p.Id == request.PatientId, cancellationToken))
        {
            throw new NotFoundException(nameof(Patient), request.PatientId);
        }

        if (request.Items.Count == 0)
        {
            throw new BusinessRuleException("A treatment plan must include at least one procedure item.");
        }

        var procedureIds = request.Items.Select(i => i.ProcedureId).Distinct().ToList();
        var procedures = await _db.Procedures.AsNoTracking()
            .Where(p => procedureIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var plan = new TreatmentPlan
        {
            PatientId = request.PatientId,
            DoctorId = doctorId,
            Title = request.Title.Trim(),
            Notes = request.Notes?.Trim(),
            Status = request.InitialStatus == TreatmentPlanStatus.Completed ? TreatmentPlanStatus.Proposed : request.InitialStatus,
            CreatedAtUtc = _clock.UtcNow,
            CreatedByUserId = _currentUser.UserId
        };

        foreach (var itemReq in request.Items)
        {
            if (!procedures.TryGetValue(itemReq.ProcedureId, out var proc) || !proc.IsActive)
            {
                throw new NotFoundException(nameof(Procedure), itemReq.ProcedureId);
            }

            if (proc.RequiresTooth && !itemReq.FdiCode.HasValue)
            {
                throw new BusinessRuleException($"Procedure '{proc.Name}' requires specifying an FDI tooth code.", "tooth_required");
            }

            await DentalValidationHelper.ValidateToothAndSurfaceAsync(_db, itemReq.FdiCode, itemReq.SurfaceCode, cancellationToken);

            var unitPrice = itemReq.OverrideUnitPrice.HasValue
                ? decimal.Round(itemReq.OverrideUnitPrice.Value, 2, MidpointRounding.AwayFromZero)
                : proc.DefaultPrice;

            if (unitPrice < 0m || itemReq.Quantity < 1 || itemReq.DiscountAmount < 0m)
            {
                throw new BusinessRuleException("Invalid price, quantity, or discount on treatment item.");
            }

            var item = new TreatmentItem
            {
                ProcedureId = proc.Id,
                FdiCode = itemReq.FdiCode,
                SurfaceCode = itemReq.SurfaceCode?.Trim().ToUpperInvariant(),
                UnitPriceSnapshot = unitPrice,
                Quantity = itemReq.Quantity,
                DiscountAmount = decimal.Round(itemReq.DiscountAmount, 2, MidpointRounding.AwayFromZero),
                AppointmentId = itemReq.AppointmentId,
                Notes = itemReq.Notes?.Trim()
            };

            plan.Items.Add(item);

            if (item.FdiCode.HasValue)
            {
                _db.ToothConditions.Add(new ToothCondition
                {
                    PatientId = request.PatientId,
                    FdiCode = item.FdiCode.Value,
                    SurfaceCode = item.SurfaceCode,
                    DoctorId = doctorId,
                    TreatmentItemId = item.Id,
                    ConditionType = ToothConditionType.Other,
                    ConditionStatus = ToothConditionStatus.Planned,
                    Notes = $"Planned: {proc.Name}",
                    RecordedAtUtc = _clock.UtcNow
                });
            }
        }

        _db.TreatmentPlans.Add(plan);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("TreatmentPlanCreated", nameof(TreatmentPlan), plan.Id.ToString(), null, new { plan.PatientId, ItemCount = plan.Items.Count }, cancellationToken: cancellationToken);

        return await GetByIdAsync(plan.Id, cancellationToken);
    }

    public async Task<TreatmentPlanDto> UpdateAsync(Guid id, UpdateTreatmentPlanRequestDto request, CancellationToken cancellationToken = default)
    {
        var doctorId = _currentUser.DoctorId
            ?? throw new ForbiddenAccessException("Only Doctors may update treatment plans.");

        var plan = await _db.TreatmentPlans
            .Include(tp => tp.Items)
            .FirstOrDefaultAsync(tp => tp.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(TreatmentPlan), id);

        if (plan.DoctorId != doctorId)
        {
            throw new ForbiddenAccessException("Only the owning doctor may update this treatment plan.");
        }

        if (plan.Status is TreatmentPlanStatus.Completed or TreatmentPlanStatus.Cancelled)
        {
            throw new ConflictException($"Cannot modify a treatment plan in '{plan.Status}' status.");
        }

        if (request.RowVersion.Length > 0 && plan.RowVersion.Length > 0 && !plan.RowVersion.SequenceEqual(request.RowVersion))
        {
            throw new ConflictException("Treatment plan was modified concurrently.");
        }

        plan.Title = request.Title.Trim();
        plan.Notes = request.Notes?.Trim();
        if (request.Status == TreatmentPlanStatus.Completed)
        {
            plan.MarkCompleted();
        }
        else
        {
            plan.Status = request.Status;
        }

        plan.UpdatedAtUtc = _clock.UtcNow;
        plan.UpdatedByUserId = _currentUser.UserId;

        await _db.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(plan.Id, cancellationToken);
    }

    public async Task<TreatmentPlanDto> UpdateItemStatusAsync(Guid planId, Guid itemId, UpdateTreatmentItemStatusRequestDto request, CancellationToken cancellationToken = default)
    {
        var doctorId = _currentUser.DoctorId
            ?? throw new ForbiddenAccessException("Only Doctors may update treatment item progress.");

        var plan = await _db.TreatmentPlans
            .Include(tp => tp.Items).ThenInclude(i => i.Procedure)
            .FirstOrDefaultAsync(tp => tp.Id == planId, cancellationToken)
            ?? throw new NotFoundException(nameof(TreatmentPlan), planId);

        if (plan.DoctorId != doctorId)
        {
            throw new ForbiddenAccessException("Only the owning doctor may update treatment items.");
        }

        var item = plan.Items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new NotFoundException(nameof(TreatmentItem), itemId);

        var now = _clock.UtcNow;
        item.Status = request.Status;
        item.CompletedAtUtc = request.Status == TreatmentItemStatus.Completed ? now : null;

        if (request.Status == TreatmentItemStatus.InProgress && plan.Status is TreatmentPlanStatus.Draft or TreatmentPlanStatus.Proposed or TreatmentPlanStatus.Approved)
        {
            plan.Status = TreatmentPlanStatus.InProgress;
        }
        else if (request.Status == TreatmentItemStatus.Completed &&
                 plan.Items.All(i => i.Status is TreatmentItemStatus.Completed or TreatmentItemStatus.Cancelled))
        {
            plan.Status = TreatmentPlanStatus.Completed;
        }

        if (request.UpdateDentalChartOnCompletion && request.Status == TreatmentItemStatus.Completed && item.FdiCode.HasValue)
        {
            _db.ToothConditions.Add(new ToothCondition
            {
                PatientId = plan.PatientId,
                FdiCode = item.FdiCode.Value,
                SurfaceCode = item.SurfaceCode,
                DoctorId = doctorId,
                TreatmentItemId = item.Id,
                ConditionType = ToothConditionType.Filling,
                ConditionStatus = ToothConditionStatus.Completed,
                Notes = $"Completed: {item.Procedure.Name}",
                RecordedAtUtc = now
            });
        }

        plan.UpdatedAtUtc = now;
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("TreatmentItemStatusUpdated", nameof(TreatmentItem), item.Id.ToString(), null, new { request.Status }, cancellationToken: cancellationToken);

        return await GetByIdAsync(plan.Id, cancellationToken);
    }

    private static TreatmentPlanDto MapDto(TreatmentPlan tp) => new(
        tp.Id, tp.PatientId, tp.Patient.FullName, tp.DoctorId, tp.Doctor.FullName,
        tp.Title, tp.Notes, tp.Status, tp.EstimatedTotal, tp.CompletionPercentage, tp.CreatedAtUtc, tp.RowVersion,
        tp.Items.Select(i => new TreatmentItemDto(
            i.Id, i.ProcedureId, i.Procedure.Code, i.Procedure.Name,
            i.FdiCode, i.SurfaceCode, i.UnitPriceSnapshot, i.Quantity, i.DiscountAmount,
            i.NetAmount, i.Status, i.CompletedAtUtc, i.AppointmentId, i.Notes, i.InvoiceItem is not null)).ToList());
}

public sealed class PrescriptionService : IPrescriptionService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IAuditService _audit;

    public PrescriptionService(IApplicationDbContext db, ICurrentUserService currentUser, IDateTimeProvider clock, IAuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
    }

    public async Task<IReadOnlyList<PrescriptionDto>> GetByPatientAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        if (!await _db.Patients.AnyAsync(p => p.Id == patientId, cancellationToken))
        {
            throw new NotFoundException(nameof(Patient), patientId);
        }

        var prescriptions = await _db.Prescriptions.AsNoTracking()
            .Include(p => p.Patient)
            .Include(p => p.Doctor)
            .Include(p => p.Items)
            .Where(p => p.PatientId == patientId)
            .OrderByDescending(p => p.IssuedAtUtc)
            .ToListAsync(cancellationToken);

        return prescriptions.Select(MapDto).ToList();
    }

    public async Task<PrescriptionDto> CreateAsync(CreatePrescriptionRequestDto request, CancellationToken cancellationToken = default)
    {
        var doctorId = _currentUser.DoctorId
            ?? throw new ForbiddenAccessException("Only Doctors may issue prescriptions.");

        if (!await _db.Patients.AnyAsync(p => p.Id == request.PatientId, cancellationToken))
        {
            throw new NotFoundException(nameof(Patient), request.PatientId);
        }

        if (request.Items.Count == 0)
        {
            throw new BusinessRuleException("A prescription must contain at least one medication.");
        }

        if (request.AppointmentId.HasValue)
        {
            var validApt = await _db.Appointments.AnyAsync(
                a => a.Id == request.AppointmentId.Value && a.PatientId == request.PatientId && a.DoctorId == doctorId,
                cancellationToken);
            if (!validApt) throw new BusinessRuleException("Appointment does not match patient and doctor.");
        }

        var prescription = new Prescription
        {
            PatientId = request.PatientId,
            DoctorId = doctorId,
            AppointmentId = request.AppointmentId,
            MedicalRecordId = request.MedicalRecordId,
            Notes = request.Notes?.Trim(),
            IssuedAtUtc = _clock.UtcNow,
            Items = request.Items.Select(i => new PrescriptionItem
            {
                MedicationName = i.MedicationName.Trim(),
                Dosage = i.Dosage.Trim(),
                Frequency = i.Frequency.Trim(),
                Duration = i.Duration.Trim(),
                Instructions = i.Instructions?.Trim()
            }).ToList()
        };

        _db.Prescriptions.Add(prescription);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("PrescriptionIssued", nameof(Prescription), prescription.Id.ToString(), null, new { prescription.PatientId, Count = prescription.Items.Count }, cancellationToken: cancellationToken);

        var saved = await _db.Prescriptions.AsNoTracking()
            .Include(p => p.Patient)
            .Include(p => p.Doctor)
            .Include(p => p.Items)
            .FirstAsync(p => p.Id == prescription.Id, cancellationToken);

        return MapDto(saved);
    }

    private static PrescriptionDto MapDto(Prescription p) => new(
        p.Id, p.PatientId, p.Patient.FullName, p.DoctorId, p.Doctor.FullName,
        p.AppointmentId, p.MedicalRecordId, p.Notes, p.IssuedAtUtc,
        p.Items.Select(i => new PrescriptionItemDto(i.Id, i.MedicationName, i.Dosage, i.Frequency, i.Duration, i.Instructions)).ToList());
}
