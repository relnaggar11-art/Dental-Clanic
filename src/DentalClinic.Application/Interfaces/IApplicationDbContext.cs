using DentalClinic.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Application.Interfaces;

public interface IApplicationDbContext
{
    DbSet<ClinicSettings> ClinicSettings { get; }
    DbSet<Doctor> Doctors { get; }
    DbSet<Employee> Employees { get; }
    DbSet<DoctorSchedule> DoctorSchedules { get; }
    DbSet<DoctorTimeOff> DoctorTimeOffs { get; }
    DbSet<Patient> Patients { get; }
    DbSet<PatientAttachment> PatientAttachments { get; }
    DbSet<Appointment> Appointments { get; }
    DbSet<MedicalRecord> MedicalRecords { get; }
    DbSet<MedicalRecordAddendum> MedicalRecordAddenda { get; }
    DbSet<Diagnosis> Diagnoses { get; }
    DbSet<ToothCatalog> ToothCatalog { get; }
    DbSet<SurfaceCatalog> SurfaceCatalog { get; }
    DbSet<PatientToothStatus> PatientToothStatuses { get; }
    DbSet<ToothCondition> ToothConditions { get; }
    DbSet<Procedure> Procedures { get; }
    DbSet<TreatmentPlan> TreatmentPlans { get; }
    DbSet<TreatmentItem> TreatmentItems { get; }
    DbSet<Prescription> Prescriptions { get; }
    DbSet<PrescriptionItem> PrescriptionItems { get; }
    DbSet<Invoice> Invoices { get; }
    DbSet<InvoiceItem> InvoiceItems { get; }
    DbSet<Payment> Payments { get; }
    DbSet<InventoryItem> InventoryItems { get; }
    DbSet<InventoryTransaction> InventoryTransactions { get; }
    DbSet<AuditLog> AuditLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes work inside a database transaction. When lockingKey is provided on relational SQL Server,
    /// acquires a transaction-scoped sp_getapplock to prevent concurrent slot/payment race conditions.
    /// </summary>
    Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        string? appLockKey = null,
        CancellationToken cancellationToken = default);
}
