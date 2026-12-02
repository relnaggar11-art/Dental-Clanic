using System.Data;
using DentalClinic.Application.Interfaces;
using DentalClinic.Domain.Common;
using DentalClinic.Domain.Entities;
using DentalClinic.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Infrastructure.Persistence;

public sealed class DentalClinicDbContext
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>, IApplicationDbContext
{
    public DentalClinicDbContext(DbContextOptions<DentalClinicDbContext> options) : base(options) { }

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<ClinicSettings> ClinicSettings => Set<ClinicSettings>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<DoctorSchedule> DoctorSchedules => Set<DoctorSchedule>();
    public DbSet<DoctorTimeOff> DoctorTimeOffs => Set<DoctorTimeOff>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<PatientAttachment> PatientAttachments => Set<PatientAttachment>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>();
    public DbSet<MedicalRecordAddendum> MedicalRecordAddenda => Set<MedicalRecordAddendum>();
    public DbSet<Diagnosis> Diagnoses => Set<Diagnosis>();
    public DbSet<ToothCatalog> ToothCatalog => Set<ToothCatalog>();
    public DbSet<SurfaceCatalog> SurfaceCatalog => Set<SurfaceCatalog>();
    public DbSet<PatientToothStatus> PatientToothStatuses => Set<PatientToothStatus>();
    public DbSet<ToothCondition> ToothConditions => Set<ToothCondition>();
    public DbSet<Procedure> Procedures => Set<Procedure>();
    public DbSet<TreatmentPlan> TreatmentPlans => Set<TreatmentPlan>();
    public DbSet<TreatmentItem> TreatmentItems => Set<TreatmentItem>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(DentalClinicDbContext).Assembly);
    }

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        string? appLockKey = null,
        CancellationToken cancellationToken = default)
    {
        if (!Database.IsRelational())
        {
            return await operation(cancellationToken);
        }

        await using var transaction = await Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        if (!string.IsNullOrWhiteSpace(appLockKey))
        {
            var lockResult = await Database.SqlQueryRaw<int>(
                "DECLARE @res INT; EXEC @res = sp_getapplock @Resource = {0}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000; SELECT @res AS [Value];",
                appLockKey).FirstAsync(cancellationToken);

            if (lockResult < 0)
            {
                throw new ConflictException("Could not acquire scheduling lock due to high concurrency. Please retry.");
            }
        }

        var result = await operation(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
