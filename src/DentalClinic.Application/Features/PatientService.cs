using DentalClinic.Application.Common;
using DentalClinic.Application.DTOs;
using DentalClinic.Application.Interfaces;
using DentalClinic.Domain.Common;
using DentalClinic.Domain.Entities;
using DentalClinic.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Application.Features;

public interface IPatientService
{
    Task<PagedResult<PatientListItemDto>> GetAllAsync(PaginationParams pagination, Gender? gender, CancellationToken cancellationToken = default);
    Task<PatientDetailDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PatientDetailDto> CreateAsync(CreatePatientRequestDto request, CancellationToken cancellationToken = default);
    Task<PatientDetailDto> UpdateAsync(Guid id, UpdatePatientRequestDto request, CancellationToken cancellationToken = default);
    Task SoftDeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IPatientAttachmentService
{
    Task<IReadOnlyList<PatientAttachmentDto>> GetByPatientAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<PatientAttachmentDto> UploadAsync(Guid patientId, Guid? medicalRecordId, AttachmentCategory category, string? notes, Stream content, string originalFileName, string contentType, long fileSizeBytes, CancellationToken cancellationToken = default);
    Task<(Stream Stream, string ContentType, string OriginalFileName)> DownloadAsync(Guid patientId, Guid attachmentId, CancellationToken cancellationToken = default);
    Task SoftDeleteAsync(Guid patientId, Guid attachmentId, CancellationToken cancellationToken = default);
}

public sealed class PatientService : IPatientService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IAuditService _audit;

    public PatientService(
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

    public async Task<PagedResult<PatientListItemDto>> GetAllAsync(PaginationParams pagination, Gender? gender, CancellationToken cancellationToken = default)
    {
        var query = _db.Patients.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(pagination.Search))
        {
            var term = pagination.Search.Trim();
            query = query.Where(p =>
                p.FullName.Contains(term) ||
                p.Phone.Contains(term) ||
                p.PatientCode.Contains(term) ||
                (p.NationalId != null && p.NationalId.Contains(term)));
        }

        if (gender.HasValue)
        {
            query = query.Where(p => p.Gender == gender.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        query = (pagination.SortBy?.ToLowerInvariant(), pagination.IsDescending) switch
        {
            ("createdat", true) => query.OrderByDescending(p => p.CreatedAtUtc),
            ("createdat", false) => query.OrderBy(p => p.CreatedAtUtc),
            ("name", true) => query.OrderByDescending(p => p.FullName),
            _ => query.OrderBy(p => p.FullName)
        };

        var hideClinicalAlerts = _currentUser.IsInRole(ClinicRoles.Accountant);

        var items = await query
            .Skip((pagination.NormalizedPageNumber - 1) * pagination.NormalizedPageSize)
            .Take(pagination.NormalizedPageSize)
            .Select(p => new PatientListItemDto(
                p.Id,
                p.PatientCode,
                p.FullName,
                p.Phone,
                p.DateOfBirth,
                p.Gender,
                !hideClinicalAlerts && (!string.IsNullOrWhiteSpace(p.Allergies) || !string.IsNullOrWhiteSpace(p.ChronicConditions)),
                p.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<PatientListItemDto>(items, pagination.NormalizedPageNumber, pagination.NormalizedPageSize, totalCount);
    }

    public async Task<PatientDetailDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var patient = await _db.Patients.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Patient), id);

        return await BuildDetailDtoAsync(patient, cancellationToken);
    }

    public async Task<PatientDetailDto> CreateAsync(CreatePatientRequestDto request, CancellationToken cancellationToken = default)
    {
        var nationalId = string.IsNullOrWhiteSpace(request.NationalId) ? null : request.NationalId.Trim();
        if (nationalId is not null && await _db.Patients.AnyAsync(p => p.NationalId == nationalId, cancellationToken))
        {
            throw new ConflictException($"A patient with National ID '{nationalId}' already exists.");
        }

        var patient = new Patient
        {
            PatientCode = await GeneratePatientCodeAsync(cancellationToken),
            FullName = request.FullName.Trim(),
            Phone = request.Phone.Trim(),
            Email = request.Email?.Trim(),
            NationalId = nationalId,
            DateOfBirth = request.DateOfBirth,
            Gender = request.Gender,
            BloodType = request.BloodType?.Trim().ToUpperInvariant(),
            Address = request.Address?.Trim(),
            EmergencyContactName = request.EmergencyContactName?.Trim(),
            EmergencyContactPhone = request.EmergencyContactPhone?.Trim(),
            Allergies = request.Allergies?.Trim(),
            ChronicConditions = request.ChronicConditions?.Trim(),
            Notes = request.Notes?.Trim(),
            CreatedAtUtc = _clock.UtcNow,
            CreatedByUserId = _currentUser.UserId
        };

        _db.Patients.Add(patient);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("PatientCreated", nameof(Patient), patient.Id.ToString(), null, new { patient.PatientCode, patient.FullName }, cancellationToken: cancellationToken);

        return await BuildDetailDtoAsync(patient, cancellationToken);
    }

    public async Task<PatientDetailDto> UpdateAsync(Guid id, UpdatePatientRequestDto request, CancellationToken cancellationToken = default)
    {
        var patient = await _db.Patients.FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Patient), id);

        var nationalId = string.IsNullOrWhiteSpace(request.NationalId) ? null : request.NationalId.Trim();
        if (nationalId is not null && await _db.Patients.AnyAsync(p => p.NationalId == nationalId && p.Id != id, cancellationToken))
        {
            throw new ConflictException($"National ID '{nationalId}' belongs to another patient.");
        }

        var canEditClinicalAlerts = _currentUser.IsInRole(ClinicRoles.Admin) || _currentUser.IsInRole(ClinicRoles.Doctor);
        if (!canEditClinicalAlerts &&
            (!string.Equals(patient.Allergies, request.Allergies?.Trim(), StringComparison.Ordinal) ||
             !string.Equals(patient.ChronicConditions, request.ChronicConditions?.Trim(), StringComparison.Ordinal)))
        {
            throw new ForbiddenAccessException("Only Doctors or Administrators may modify patient medical alerts (allergies or chronic conditions).");
        }

        patient.FullName = request.FullName.Trim();
        patient.Phone = request.Phone.Trim();
        patient.Email = request.Email?.Trim();
        patient.NationalId = nationalId;
        patient.DateOfBirth = request.DateOfBirth;
        patient.Gender = request.Gender;
        patient.BloodType = request.BloodType?.Trim().ToUpperInvariant();
        patient.Address = request.Address?.Trim();
        patient.EmergencyContactName = request.EmergencyContactName?.Trim();
        patient.EmergencyContactPhone = request.EmergencyContactPhone?.Trim();
        patient.Notes = request.Notes?.Trim();

        if (canEditClinicalAlerts)
        {
            patient.Allergies = request.Allergies?.Trim();
            patient.ChronicConditions = request.ChronicConditions?.Trim();
        }

        patient.UpdatedAtUtc = _clock.UtcNow;
        patient.UpdatedByUserId = _currentUser.UserId;

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("PatientUpdated", nameof(Patient), patient.Id.ToString(), null, new { patient.PatientCode }, cancellationToken: cancellationToken);

        return await BuildDetailDtoAsync(patient, cancellationToken);
    }

    public async Task SoftDeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var patient = await _db.Patients.FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Patient), id);

        var now = _clock.UtcNow;
        var hasUpcomingAppointments = await _db.Appointments.AnyAsync(
            a => a.PatientId == id
                 && a.StartTimeUtc >= now
                 && (a.Status == AppointmentStatus.Scheduled || a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.CheckedIn),
            cancellationToken);

        if (hasUpcomingAppointments)
        {
            throw new ConflictException("Cannot delete a patient with active upcoming appointments.");
        }

        var hasUnpaidInvoices = await _db.Invoices.AnyAsync(
            i => i.PatientId == id && (i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.PartiallyPaid),
            cancellationToken);

        if (hasUnpaidInvoices)
        {
            throw new ConflictException("Cannot delete a patient with unpaid invoices.");
        }

        patient.IsDeleted = true;
        patient.DeletedAtUtc = now;
        patient.DeletedByUserId = _currentUser.UserId;

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("PatientSoftDeleted", nameof(Patient), patient.Id.ToString(), null, new { patient.PatientCode }, cancellationToken: cancellationToken);
    }

    private async Task<string> GeneratePatientCodeAsync(CancellationToken cancellationToken)
    {
        var count = await _db.Patients.IgnoreQueryFilters().CountAsync(cancellationToken);
        return $"PAT-{(count + 1):D6}";
    }

    private async Task<PatientDetailDto> BuildDetailDtoAsync(Patient p, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var totalAppointments = await _db.Appointments.AsNoTracking().CountAsync(a => a.PatientId == p.Id, cancellationToken);
        var upcomingAppointments = await _db.Appointments.AsNoTracking().CountAsync(
            a => a.PatientId == p.Id && a.StartTimeUtc >= now && a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.NoShow,
            cancellationToken);
        var activePlans = await _db.TreatmentPlans.AsNoTracking().CountAsync(
            tp => tp.PatientId == p.Id && tp.Status != TreatmentPlanStatus.Completed && tp.Status != TreatmentPlanStatus.Cancelled,
            cancellationToken);
        var outstandingBalance = await _db.Invoices.AsNoTracking()
            .Where(i => i.PatientId == p.Id && (i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.PartiallyPaid))
            .SumAsync(i => (decimal?)(i.TotalAmount - i.PaidAmount), cancellationToken) ?? 0m;

        var hideClinical = _currentUser.IsInRole(ClinicRoles.Accountant);
        var today = DateOnly.FromDateTime(now);
        var age = today.Year - p.DateOfBirth.Year;
        if (p.DateOfBirth > today.AddYears(-age)) age--;

        return new PatientDetailDto(
            p.Id,
            p.PatientCode,
            p.FullName,
            p.Phone,
            p.Email,
            p.NationalId,
            p.DateOfBirth,
            Math.Max(0, age),
            p.Gender,
            hideClinical ? null : p.BloodType,
            p.Address,
            p.EmergencyContactName,
            p.EmergencyContactPhone,
            hideClinical ? null : p.Allergies,
            hideClinical ? null : p.ChronicConditions,
            hideClinical ? null : p.Notes,
            totalAppointments,
            upcomingAppointments,
            activePlans,
            decimal.Round(outstandingBalance, 2, MidpointRounding.AwayFromZero),
            p.CreatedAtUtc);
    }
}

public sealed class PatientAttachmentService : IPatientAttachmentService
{
    private readonly IApplicationDbContext _db;
    private readonly IFileStorageService _fileStorage;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IAuditService _audit;

    public PatientAttachmentService(
        IApplicationDbContext db,
        IFileStorageService fileStorage,
        ICurrentUserService currentUser,
        IDateTimeProvider clock,
        IAuditService audit)
    {
        _db = db;
        _fileStorage = fileStorage;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
    }

    public async Task<IReadOnlyList<PatientAttachmentDto>> GetByPatientAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        if (!await _db.Patients.AnyAsync(p => p.Id == patientId, cancellationToken))
        {
            throw new NotFoundException(nameof(Patient), patientId);
        }

        return await _db.PatientAttachments.AsNoTracking()
            .Where(a => a.PatientId == patientId)
            .OrderByDescending(a => a.UploadedAtUtc)
            .Select(a => new PatientAttachmentDto(
                a.Id, a.PatientId, a.MedicalRecordId, a.Category,
                a.OriginalFileName, a.ContentType, a.FileSizeBytes, a.Notes, a.UploadedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<PatientAttachmentDto> UploadAsync(
        Guid patientId,
        Guid? medicalRecordId,
        AttachmentCategory category,
        string? notes,
        Stream content,
        string originalFileName,
        string contentType,
        long fileSizeBytes,
        CancellationToken cancellationToken = default)
    {
        if (!await _db.Patients.AnyAsync(p => p.Id == patientId, cancellationToken))
        {
            throw new NotFoundException(nameof(Patient), patientId);
        }

        if (medicalRecordId.HasValue)
        {
            var validRecord = await _db.MedicalRecords.AnyAsync(m => m.Id == medicalRecordId.Value && m.PatientId == patientId, cancellationToken);
            if (!validRecord)
            {
                throw new BusinessRuleException("Medical record does not belong to the specified patient.");
            }
        }

        var stored = await _fileStorage.SaveValidatedFileAsync(content, originalFileName, contentType, fileSizeBytes, cancellationToken);

        var attachment = new PatientAttachment
        {
            PatientId = patientId,
            MedicalRecordId = medicalRecordId,
            UploadedByUserId = _currentUser.UserId ?? Guid.Empty,
            Category = category,
            OriginalFileName = Path.GetFileName(originalFileName),
            StoredFileName = stored.StoredFileName,
            ContentType = stored.ContentType,
            FileSizeBytes = stored.FileSizeBytes,
            Notes = notes?.Trim(),
            UploadedAtUtc = _clock.UtcNow
        };

        _db.PatientAttachments.Add(attachment);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("AttachmentUploaded", nameof(PatientAttachment), attachment.Id.ToString(), null, new { patientId, category, attachment.OriginalFileName }, cancellationToken: cancellationToken);

        return new PatientAttachmentDto(
            attachment.Id, attachment.PatientId, attachment.MedicalRecordId, attachment.Category,
            attachment.OriginalFileName, attachment.ContentType, attachment.FileSizeBytes, attachment.Notes, attachment.UploadedAtUtc);
    }

    public async Task<(Stream Stream, string ContentType, string OriginalFileName)> DownloadAsync(Guid patientId, Guid attachmentId, CancellationToken cancellationToken = default)
    {
        var attachment = await _db.PatientAttachments.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == attachmentId && a.PatientId == patientId, cancellationToken)
            ?? throw new NotFoundException(nameof(PatientAttachment), attachmentId);

        var stream = await _fileStorage.OpenReadAsync(attachment.StoredFileName, cancellationToken);
        return (stream, attachment.ContentType, attachment.OriginalFileName);
    }

    public async Task SoftDeleteAsync(Guid patientId, Guid attachmentId, CancellationToken cancellationToken = default)
    {
        var attachment = await _db.PatientAttachments
            .FirstOrDefaultAsync(a => a.Id == attachmentId && a.PatientId == patientId, cancellationToken)
            ?? throw new NotFoundException(nameof(PatientAttachment), attachmentId);

        attachment.IsDeleted = true;
        attachment.DeletedAtUtc = _clock.UtcNow;
        attachment.DeletedByUserId = _currentUser.UserId;

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("AttachmentDeleted", nameof(PatientAttachment), attachment.Id.ToString(), null, new { patientId, attachment.OriginalFileName }, cancellationToken: cancellationToken);
    }
}
