using DentalClinic.Application.Common;
using DentalClinic.Application.DTOs;
using DentalClinic.Application.Interfaces;
using DentalClinic.Domain.Common;
using DentalClinic.Domain.Entities;
using DentalClinic.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Application.Features;

public interface IMedicalRecordService
{
    Task<PagedResult<MedicalRecordDto>> GetAllAsync(PaginationParams pagination, Guid? patientId, Guid? doctorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MedicalRecordDto>> GetByPatientAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<MedicalRecordDto> CreateAsync(CreateMedicalRecordRequestDto request, CancellationToken cancellationToken = default);
    Task<MedicalRecordDto> UpdateDraftAsync(Guid id, UpdateMedicalRecordRequestDto request, CancellationToken cancellationToken = default);
    Task<MedicalRecordDto> FinalizeAsync(Guid id, CancellationToken cancellationToken = default);
    Task<MedicalRecordDto> AddAddendumAsync(Guid id, AddMedicalRecordAddendumRequestDto request, CancellationToken cancellationToken = default);
}

public interface IDentalChartService
{
    Task<DentalCatalogDto> GetCatalogAsync(CancellationToken cancellationToken = default);
    Task<PatientDentalChartDto> GetPatientChartAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<PatientToothChartItemDto> UpdateToothStatusAsync(Guid patientId, int fdiCode, UpdateToothStatusRequestDto request, CancellationToken cancellationToken = default);
    Task<ToothConditionDto> RecordConditionAsync(Guid patientId, RecordToothConditionRequestDto request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ToothConditionDto>> GetToothHistoryAsync(Guid patientId, int fdiCode, CancellationToken cancellationToken = default);
}

internal static class DentalValidationHelper
{
    public static async Task ValidateToothAndSurfaceAsync(
        IApplicationDbContext db,
        int? fdiCode,
        string? surfaceCode,
        CancellationToken cancellationToken)
    {
        if (!fdiCode.HasValue)
        {
            if (!string.IsNullOrWhiteSpace(surfaceCode))
            {
                throw new BusinessRuleException("SurfaceCode cannot be specified without an FdiToothCode.");
            }
            return;
        }

        var tooth = await db.ToothCatalog.AsNoTracking()
            .FirstOrDefaultAsync(t => t.FdiCode == fdiCode.Value, cancellationToken)
            ?? throw new BusinessRuleException($"Invalid FDI tooth code '{fdiCode.Value}'.", "invalid_fdi_tooth");

        if (!string.IsNullOrWhiteSpace(surfaceCode))
        {
            var code = surfaceCode.Trim().ToUpperInvariant();
            var surfaceExists = await db.SurfaceCatalog.AsNoTracking().AnyAsync(s => s.SurfaceCode == code, cancellationToken);
            if (!surfaceExists)
            {
                throw new BusinessRuleException($"Invalid tooth surface code '{code}'.", "invalid_tooth_surface");
            }

            if (tooth.IsAnterior && code == "O")
            {
                throw new BusinessRuleException("Anterior teeth use 'I' (Incisal) instead of 'O' (Occlusal).", "invalid_anterior_surface");
            }

            if (!tooth.IsAnterior && code == "I")
            {
                throw new BusinessRuleException("Posterior teeth use 'O' (Occlusal) instead of 'I' (Incisal).", "invalid_posterior_surface");
            }
        }
    }
}

public sealed class MedicalRecordService : IMedicalRecordService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IAuditService _audit;

    public MedicalRecordService(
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

    public async Task<PagedResult<MedicalRecordDto>> GetAllAsync(PaginationParams pagination, Guid? patientId, Guid? doctorId, CancellationToken cancellationToken = default)
    {
        var query = _db.MedicalRecords.AsNoTracking()
            .Include(m => m.Patient)
            .Include(m => m.Doctor)
            .Include(m => m.Diagnoses)
            .Include(m => m.Addenda).ThenInclude(a => a.Doctor)
            .AsQueryable();

        if (patientId.HasValue) query = query.Where(m => m.PatientId == patientId.Value);
        if (doctorId.HasValue) query = query.Where(m => m.DoctorId == doctorId.Value);

        if (!string.IsNullOrWhiteSpace(pagination.Search))
        {
            var term = pagination.Search.Trim();
            query = query.Where(m => m.ChiefComplaint.Contains(term) || m.Patient.FullName.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var records = await query
            .OrderByDescending(m => m.CreatedAtUtc)
            .Skip((pagination.NormalizedPageNumber - 1) * pagination.NormalizedPageSize)
            .Take(pagination.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<MedicalRecordDto>(records.Select(MapDto).ToList(), pagination.NormalizedPageNumber, pagination.NormalizedPageSize, totalCount);
    }

    public async Task<IReadOnlyList<MedicalRecordDto>> GetByPatientAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        if (!await _db.Patients.AnyAsync(p => p.Id == patientId, cancellationToken))
        {
            throw new NotFoundException(nameof(Patient), patientId);
        }

        var records = await _db.MedicalRecords.AsNoTracking()
            .Include(m => m.Patient)
            .Include(m => m.Doctor)
            .Include(m => m.Diagnoses)
            .Include(m => m.Addenda).ThenInclude(a => a.Doctor)
            .Where(m => m.PatientId == patientId)
            .OrderByDescending(m => m.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return records.Select(MapDto).ToList();
    }

    public async Task<MedicalRecordDto> CreateAsync(CreateMedicalRecordRequestDto request, CancellationToken cancellationToken = default)
    {
        var doctorId = _currentUser.DoctorId
            ?? throw new ForbiddenAccessException("Only authenticated Doctors may author medical records.");

        if (!await _db.Patients.AnyAsync(p => p.Id == request.PatientId, cancellationToken))
        {
            throw new NotFoundException(nameof(Patient), request.PatientId);
        }

        if (request.AppointmentId.HasValue)
        {
            var apt = await _db.Appointments.AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == request.AppointmentId.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(Appointment), request.AppointmentId.Value);

            if (apt.PatientId != request.PatientId || apt.DoctorId != doctorId)
            {
                throw new BusinessRuleException("Appointment must belong to the same patient and authoring doctor.");
            }

            if (await _db.MedicalRecords.AnyAsync(m => m.AppointmentId == request.AppointmentId.Value, cancellationToken))
            {
                throw new ConflictException("A medical record already exists for this appointment.");
            }
        }

        var record = new MedicalRecord
        {
            PatientId = request.PatientId,
            DoctorId = doctorId,
            AppointmentId = request.AppointmentId,
            ChiefComplaint = request.ChiefComplaint.Trim(),
            ExaminationFindings = request.ExaminationFindings?.Trim(),
            ClinicalNotes = request.ClinicalNotes?.Trim(),
            CreatedAtUtc = _clock.UtcNow,
            CreatedByUserId = _currentUser.UserId
        };

        if (request.Diagnoses is not null)
        {
            foreach (var d in request.Diagnoses)
            {
                await DentalValidationHelper.ValidateToothAndSurfaceAsync(_db, d.FdiToothCode, d.SurfaceCode, cancellationToken);
                record.Diagnoses.Add(new Diagnosis
                {
                    Code = d.Code?.Trim(),
                    Title = d.Title.Trim(),
                    Description = d.Description?.Trim(),
                    FdiToothCode = d.FdiToothCode,
                    SurfaceCode = d.SurfaceCode?.Trim().ToUpperInvariant()
                });
            }
        }

        if (request.FinalizeNow)
        {
            record.FinalizeRecord(_clock.UtcNow);
        }

        _db.MedicalRecords.Add(record);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("MedicalRecordCreated", nameof(MedicalRecord), record.Id.ToString(), null, new { record.PatientId, record.IsFinalized }, cancellationToken: cancellationToken);

        return await LoadRecordDtoAsync(record.Id, cancellationToken);
    }

    public async Task<MedicalRecordDto> UpdateDraftAsync(Guid id, UpdateMedicalRecordRequestDto request, CancellationToken cancellationToken = default)
    {
        var doctorId = _currentUser.DoctorId
            ?? throw new ForbiddenAccessException("Only Doctors may update medical records.");

        var record = await _db.MedicalRecords
            .Include(m => m.Diagnoses)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(MedicalRecord), id);

        if (record.DoctorId != doctorId)
        {
            throw new ForbiddenAccessException("Only the authoring doctor may modify a draft medical record.");
        }

        if (request.RowVersion.Length > 0 && record.RowVersion.Length > 0 && !record.RowVersion.SequenceEqual(request.RowVersion))
        {
            throw new ConflictException("Medical record was modified concurrently. Please refresh and retry.");
        }

        record.UpdateDraft(request.ChiefComplaint.Trim(), request.ExaminationFindings?.Trim(), request.ClinicalNotes?.Trim());
        record.UpdatedAtUtc = _clock.UtcNow;
        record.UpdatedByUserId = _currentUser.UserId;

        if (request.Diagnoses is not null)
        {
            _db.Diagnoses.RemoveRange(record.Diagnoses);
            record.Diagnoses.Clear();

            foreach (var d in request.Diagnoses)
            {
                await DentalValidationHelper.ValidateToothAndSurfaceAsync(_db, d.FdiToothCode, d.SurfaceCode, cancellationToken);
                var diag = new Diagnosis
                {
                    MedicalRecordId = record.Id,
                    Code = d.Code?.Trim(),
                    Title = d.Title.Trim(),
                    Description = d.Description?.Trim(),
                    FdiToothCode = d.FdiToothCode,
                    SurfaceCode = d.SurfaceCode?.Trim().ToUpperInvariant()
                };
                record.Diagnoses.Add(diag);
                _db.Diagnoses.Add(diag);
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return await LoadRecordDtoAsync(record.Id, cancellationToken);
    }

    public async Task<MedicalRecordDto> FinalizeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var doctorId = _currentUser.DoctorId
            ?? throw new ForbiddenAccessException("Only Doctors may finalize medical records.");

        var record = await _db.MedicalRecords.FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(MedicalRecord), id);

        if (record.DoctorId != doctorId)
        {
            throw new ForbiddenAccessException("Only the authoring doctor may finalize this medical record.");
        }

        record.FinalizeRecord(_clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("MedicalRecordFinalized", nameof(MedicalRecord), record.Id.ToString(), null, new { record.FinalizedAtUtc }, cancellationToken: cancellationToken);

        return await LoadRecordDtoAsync(record.Id, cancellationToken);
    }

    public async Task<MedicalRecordDto> AddAddendumAsync(Guid id, AddMedicalRecordAddendumRequestDto request, CancellationToken cancellationToken = default)
    {
        var doctorId = _currentUser.DoctorId
            ?? throw new ForbiddenAccessException("Only Doctors may append clinical addenda.");

        var record = await _db.MedicalRecords.FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(MedicalRecord), id);

        var addendum = new MedicalRecordAddendum
        {
            MedicalRecordId = record.Id,
            DoctorId = doctorId,
            Note = request.Note.Trim(),
            CreatedAtUtc = _clock.UtcNow
        };

        _db.MedicalRecordAddenda.Add(addendum);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("MedicalRecordAddendumAdded", nameof(MedicalRecordAddendum), addendum.Id.ToString(), null, new { recordId = id }, cancellationToken: cancellationToken);

        return await LoadRecordDtoAsync(record.Id, cancellationToken);
    }

    private async Task<MedicalRecordDto> LoadRecordDtoAsync(Guid id, CancellationToken cancellationToken)
    {
        var record = await _db.MedicalRecords.AsNoTracking()
            .Include(m => m.Patient)
            .Include(m => m.Doctor)
            .Include(m => m.Diagnoses)
            .Include(m => m.Addenda).ThenInclude(a => a.Doctor)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(MedicalRecord), id);

        return MapDto(record);
    }

    private static MedicalRecordDto MapDto(MedicalRecord m) => new(
        m.Id, m.PatientId, m.Patient.FullName, m.DoctorId, m.Doctor.FullName, m.AppointmentId,
        m.ChiefComplaint, m.ExaminationFindings, m.ClinicalNotes, m.IsFinalized, m.FinalizedAtUtc, m.CreatedAtUtc, m.RowVersion,
        m.Diagnoses.Select(d => new DiagnosisDto(d.Id, d.Code, d.Title, d.Description, d.FdiToothCode, d.SurfaceCode)).ToList(),
        m.Addenda.OrderBy(a => a.CreatedAtUtc).Select(a => new MedicalRecordAddendumDto(a.Id, a.DoctorId, a.Doctor.FullName, a.Note, a.CreatedAtUtc)).ToList());
}

public sealed class DentalChartService : IDentalChartService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IAuditService _audit;

    public DentalChartService(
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

    public async Task<DentalCatalogDto> GetCatalogAsync(CancellationToken cancellationToken = default)
    {
        var teeth = await _db.ToothCatalog.AsNoTracking()
            .OrderBy(t => t.FdiCode)
            .Select(t => new ToothCatalogDto(t.FdiCode, t.DentitionType, t.Quadrant, t.Arch, t.ToothName, t.IsAnterior))
            .ToListAsync(cancellationToken);

        var surfaces = await _db.SurfaceCatalog.AsNoTracking()
            .OrderBy(s => s.SurfaceCode)
            .Select(s => new SurfaceCatalogDto(s.SurfaceCode, s.SurfaceName))
            .ToListAsync(cancellationToken);

        return new DentalCatalogDto(teeth, surfaces);
    }

    public async Task<PatientDentalChartDto> GetPatientChartAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        var patient = await _db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken)
            ?? throw new NotFoundException(nameof(Patient), patientId);

        var catalog = await _db.ToothCatalog.AsNoTracking().OrderBy(t => t.FdiCode).ToListAsync(cancellationToken);
        var statuses = await _db.PatientToothStatuses.AsNoTracking()
            .Where(s => s.PatientId == patientId)
            .ToDictionaryAsync(s => s.FdiCode, cancellationToken);

        var conditions = await _db.ToothConditions.AsNoTracking()
            .Include(c => c.Doctor)
            .Where(c => c.PatientId == patientId)
            .OrderByDescending(c => c.RecordedAtUtc)
            .ToListAsync(cancellationToken);

        var conditionsByTooth = conditions
            .GroupBy(c => c.FdiCode)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<ToothConditionDto>)g.Select(MapCondition).ToList());

        var teethDtos = catalog.Select(t =>
        {
            statuses.TryGetValue(t.FdiCode, out var st);
            conditionsByTooth.TryGetValue(t.FdiCode, out var toothConds);
            return new PatientToothChartItemDto(
                t.FdiCode,
                t.DentitionType,
                t.Quadrant,
                t.Arch,
                t.ToothName,
                t.IsAnterior,
                st?.StructuralStatus ?? ToothStructuralStatus.Present,
                st?.UpdatedAtUtc,
                toothConds ?? []);
        }).ToList();

        return new PatientDentalChartDto(patient.Id, patient.FullName, teethDtos);
    }

    public async Task<PatientToothChartItemDto> UpdateToothStatusAsync(Guid patientId, int fdiCode, UpdateToothStatusRequestDto request, CancellationToken cancellationToken = default)
    {
        var doctorId = _currentUser.DoctorId
            ?? throw new ForbiddenAccessException("Only Doctors may update patient dental chart statuses.");

        if (!await _db.Patients.AnyAsync(p => p.Id == patientId, cancellationToken))
        {
            throw new NotFoundException(nameof(Patient), patientId);
        }

        var tooth = await _db.ToothCatalog.AsNoTracking().FirstOrDefaultAsync(t => t.FdiCode == fdiCode, cancellationToken)
            ?? throw new BusinessRuleException($"Invalid FDI tooth code '{fdiCode}'.");

        var now = _clock.UtcNow;
        var existing = await _db.PatientToothStatuses
            .FirstOrDefaultAsync(s => s.PatientId == patientId && s.FdiCode == fdiCode, cancellationToken);

        if (existing is null)
        {
            existing = new PatientToothStatus
            {
                PatientId = patientId,
                FdiCode = fdiCode,
                StructuralStatus = request.StructuralStatus,
                UpdatedByDoctorId = doctorId,
                UpdatedAtUtc = now
            };
            _db.PatientToothStatuses.Add(existing);
        }
        else
        {
            existing.StructuralStatus = request.StructuralStatus;
            existing.UpdatedByDoctorId = doctorId;
            existing.UpdatedAtUtc = now;
        }

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("ToothStatusUpdated", nameof(PatientToothStatus), existing.Id.ToString(), null, new { patientId, fdiCode, request.StructuralStatus }, cancellationToken: cancellationToken);

        var conditions = await GetToothHistoryAsync(patientId, fdiCode, cancellationToken);
        return new PatientToothChartItemDto(
            tooth.FdiCode, tooth.DentitionType, tooth.Quadrant, tooth.Arch, tooth.ToothName, tooth.IsAnterior,
            existing.StructuralStatus, existing.UpdatedAtUtc, conditions);
    }

    public async Task<ToothConditionDto> RecordConditionAsync(Guid patientId, RecordToothConditionRequestDto request, CancellationToken cancellationToken = default)
    {
        var doctorId = _currentUser.DoctorId
            ?? throw new ForbiddenAccessException("Only Doctors may record tooth conditions.");

        if (!await _db.Patients.AnyAsync(p => p.Id == patientId, cancellationToken))
        {
            throw new NotFoundException(nameof(Patient), patientId);
        }

        await DentalValidationHelper.ValidateToothAndSurfaceAsync(_db, request.FdiToothCode, request.SurfaceCode, cancellationToken);

        var condition = new ToothCondition
        {
            PatientId = patientId,
            FdiCode = request.FdiToothCode,
            SurfaceCode = request.SurfaceCode?.Trim().ToUpperInvariant(),
            DoctorId = doctorId,
            MedicalRecordId = request.MedicalRecordId,
            TreatmentItemId = request.TreatmentItemId,
            ConditionType = request.ConditionType,
            ConditionStatus = request.ConditionStatus,
            Material = request.Material?.Trim(),
            Notes = request.Notes?.Trim(),
            RecordedAtUtc = _clock.UtcNow
        };

        _db.ToothConditions.Add(condition);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("ToothConditionRecorded", nameof(ToothCondition), condition.Id.ToString(), null, new { patientId, request.FdiToothCode, request.SurfaceCode, request.ConditionType, request.ConditionStatus }, cancellationToken: cancellationToken);

        var saved = await _db.ToothConditions.AsNoTracking()
            .Include(c => c.Doctor)
            .FirstAsync(c => c.Id == condition.Id, cancellationToken);

        return MapCondition(saved);
    }

    public async Task<IReadOnlyList<ToothConditionDto>> GetToothHistoryAsync(Guid patientId, int fdiCode, CancellationToken cancellationToken = default)
    {
        if (!await _db.Patients.AnyAsync(p => p.Id == patientId, cancellationToken))
        {
            throw new NotFoundException(nameof(Patient), patientId);
        }

        var history = await _db.ToothConditions.AsNoTracking()
            .Include(c => c.Doctor)
            .Where(c => c.PatientId == patientId && c.FdiCode == fdiCode)
            .OrderByDescending(c => c.RecordedAtUtc)
            .ToListAsync(cancellationToken);

        return history.Select(MapCondition).ToList();
    }

    private static ToothConditionDto MapCondition(ToothCondition c) => new(
        c.Id, c.FdiCode, c.SurfaceCode, c.DoctorId, c.Doctor.FullName,
        c.MedicalRecordId, c.TreatmentItemId, c.ConditionType, c.ConditionStatus,
        c.Material, c.Notes, c.RecordedAtUtc);
}
