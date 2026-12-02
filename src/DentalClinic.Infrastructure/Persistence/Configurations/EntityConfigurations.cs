using DentalClinic.Domain.Entities;
using DentalClinic.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DentalClinic.Infrastructure.Persistence.Configurations;

internal sealed class IdentityConfigurations :
    IEntityTypeConfiguration<ApplicationUser>,
    IEntityTypeConfiguration<RefreshToken>,
    IEntityTypeConfiguration<ClinicSettings>,
    IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(x => x.FullName).HasMaxLength(150).IsRequired();
    }

    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
        builder.Property(x => x.ReplacedByTokenHash).HasMaxLength(128);
        builder.Property(x => x.CreatedByIp).HasMaxLength(45);
        builder.Property(x => x.RevokedByIp).HasMaxLength(45);
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => x.UserId);
        builder.HasOne(x => x.User)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<ClinicSettings> builder)
    {
        builder.ToTable("ClinicSettings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ClinicName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(30);
        builder.Property(x => x.Email).HasMaxLength(150);
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsUnicode(false).IsRequired();
        builder.Property(x => x.TaxRatePercent).HasPrecision(5, 2);
    }

    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.UserEmail).HasMaxLength(150);
        builder.Property(x => x.Action).HasMaxLength(80).IsRequired();
        builder.Property(x => x.EntityName).HasMaxLength(80).IsRequired();
        builder.Property(x => x.EntityId).HasMaxLength(80);
        builder.Property(x => x.IpAddress).HasMaxLength(45);
        builder.HasIndex(x => x.OccurredAtUtc);
        builder.HasIndex(x => new { x.EntityName, x.EntityId });
    }
}

internal sealed class StaffConfigurations :
    IEntityTypeConfiguration<Doctor>,
    IEntityTypeConfiguration<Employee>,
    IEntityTypeConfiguration<DoctorSchedule>,
    IEntityTypeConfiguration<DoctorTimeOff>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.ToTable("Doctors", t => t.HasCheckConstraint("CK_Doctors_ConsultationFee", "[ConsultationFee] >= 0"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Specialization).HasMaxLength(100).IsRequired();
        builder.Property(x => x.LicenseNumber).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(30);
        builder.Property(x => x.ConsultationFee).HasPrecision(18, 2);
        builder.Property(x => x.Bio).HasMaxLength(1000);
        builder.HasIndex(x => x.UserId).IsUnique();
        builder.HasIndex(x => x.LicenseNumber).IsUnique();
        builder.HasOne<ApplicationUser>()
            .WithOne()
            .HasForeignKey<Doctor>(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees", t => t.HasCheckConstraint("CK_Employees_BaseSalary", "[BaseSalary] >= 0"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.JobTitle).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Department).HasMaxLength(100);
        builder.Property(x => x.BaseSalary).HasPrecision(18, 2);
        builder.Property(x => x.Phone).HasMaxLength(30);
        builder.HasIndex(x => x.UserId).IsUnique();
        builder.HasOne<ApplicationUser>()
            .WithOne()
            .HasForeignKey<Employee>(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<DoctorSchedule> builder)
    {
        builder.ToTable("DoctorSchedules", t =>
        {
            t.HasCheckConstraint("CK_DoctorSchedules_TimeRange", "[EndTime] > [StartTime]");
            t.HasCheckConstraint("CK_DoctorSchedules_SlotDuration", "[SlotDurationMinutes] BETWEEN 10 AND 120");
        });
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.DoctorId, x.DayOfWeek });
        builder.HasOne(x => x.Doctor)
            .WithMany(d => d.Schedules)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<DoctorTimeOff> builder)
    {
        builder.ToTable("DoctorTimeOffs", t => t.HasCheckConstraint("CK_DoctorTimeOffs_Range", "[EndDateTimeUtc] > [StartDateTimeUtc]"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Reason).HasMaxLength(300);
        builder.HasIndex(x => new { x.DoctorId, x.StartDateTimeUtc, x.EndDateTimeUtc });
        builder.HasOne(x => x.Doctor)
            .WithMany(d => d.TimeOffs)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PatientAndAppointmentConfigurations :
    IEntityTypeConfiguration<Patient>,
    IEntityTypeConfiguration<PatientAttachment>,
    IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable("Patients");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PatientCode).HasMaxLength(20).IsRequired();
        builder.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(150);
        builder.Property(x => x.NationalId).HasMaxLength(30);
        builder.Property(x => x.BloodType).HasMaxLength(5).IsUnicode(false);
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.Property(x => x.EmergencyContactName).HasMaxLength(150);
        builder.Property(x => x.EmergencyContactPhone).HasMaxLength(30);
        builder.Property(x => x.Allergies).HasMaxLength(1000);
        builder.Property(x => x.ChronicConditions).HasMaxLength(1000);
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.HasIndex(x => x.PatientCode).IsUnique();
        builder.HasIndex(x => x.Phone);
        builder.HasIndex(x => x.FullName);
        builder.HasIndex(x => x.NationalId)
            .IsUnique()
            .HasFilter("[NationalId] IS NOT NULL AND [IsDeleted] = 0");
        builder.HasQueryFilter(x => !x.IsDeleted);
    }

    public void Configure(EntityTypeBuilder<PatientAttachment> builder)
    {
        builder.ToTable("PatientAttachments", t => t.HasCheckConstraint("CK_PatientAttachments_Size", "[FileSizeBytes] > 0"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
        builder.Property(x => x.StoredFileName).HasMaxLength(255).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.HasIndex(x => x.StoredFileName).IsUnique();
        builder.HasIndex(x => x.PatientId);
        builder.HasOne(x => x.Patient)
            .WithMany(p => p.Attachments)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.MedicalRecord)
            .WithMany(m => m.Attachments)
            .HasForeignKey(x => x.MedicalRecordId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasQueryFilter(x => !x.IsDeleted);
    }

    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments", t =>
        {
            t.HasCheckConstraint("CK_Appointments_Range", "[EndTimeUtc] > [StartTimeUtc]");
            t.HasCheckConstraint("CK_Appointments_Duration", "[DurationMinutes] BETWEEN 10 AND 240");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Reason).HasMaxLength(300);
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.Property(x => x.CancellationReason).HasMaxLength(300);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => new { x.DoctorId, x.StartTimeUtc, x.EndTimeUtc });
        builder.HasIndex(x => new { x.PatientId, x.StartTimeUtc });
        builder.HasOne(x => x.Patient)
            .WithMany(p => p.Appointments)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Doctor)
            .WithMany(d => d.Appointments)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasQueryFilter(x => !x.Patient.IsDeleted);
    }
}

internal sealed class ClinicalAndOdontogramConfigurations :
    IEntityTypeConfiguration<MedicalRecord>,
    IEntityTypeConfiguration<MedicalRecordAddendum>,
    IEntityTypeConfiguration<Diagnosis>,
    IEntityTypeConfiguration<ToothCatalog>,
    IEntityTypeConfiguration<SurfaceCatalog>,
    IEntityTypeConfiguration<PatientToothStatus>,
    IEntityTypeConfiguration<ToothCondition>
{
    public void Configure(EntityTypeBuilder<MedicalRecord> builder)
    {
        builder.ToTable("MedicalRecords");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ChiefComplaint).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ExaminationFindings).HasMaxLength(2000);
        builder.Property(x => x.ClinicalNotes).HasMaxLength(4000);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => new { x.PatientId, x.CreatedAtUtc });
        builder.HasIndex(x => x.AppointmentId)
            .IsUnique()
            .HasFilter("[AppointmentId] IS NOT NULL");
        builder.HasOne(x => x.Patient)
            .WithMany(p => p.MedicalRecords)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Doctor)
            .WithMany(d => d.MedicalRecords)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Appointment)
            .WithOne(a => a.MedicalRecord)
            .HasForeignKey<MedicalRecord>(x => x.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasQueryFilter(x => !x.Patient.IsDeleted);
    }

    public void Configure(EntityTypeBuilder<MedicalRecordAddendum> builder)
    {
        builder.ToTable("MedicalRecordAddenda");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Note).HasMaxLength(2000).IsRequired();
        builder.HasOne(x => x.MedicalRecord)
            .WithMany(m => m.Addenda)
            .HasForeignKey(x => x.MedicalRecordId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Doctor)
            .WithMany()
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasQueryFilter(x => !x.MedicalRecord.Patient.IsDeleted);
    }

    public void Configure(EntityTypeBuilder<Diagnosis> builder)
    {
        builder.ToTable("Diagnoses");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(20);
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.Property(x => x.SurfaceCode).HasMaxLength(2).IsUnicode(false);
        builder.HasOne(x => x.MedicalRecord)
            .WithMany(m => m.Diagnoses)
            .HasForeignKey(x => x.MedicalRecordId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Tooth)
            .WithMany()
            .HasForeignKey(x => x.FdiToothCode)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Surface)
            .WithMany()
            .HasForeignKey(x => x.SurfaceCode)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasQueryFilter(x => !x.MedicalRecord.Patient.IsDeleted);
    }

    public void Configure(EntityTypeBuilder<ToothCatalog> builder)
    {
        builder.ToTable("ToothCatalog");
        builder.HasKey(x => x.FdiCode);
        builder.Property(x => x.FdiCode).ValueGeneratedNever();
        builder.Property(x => x.ToothName).HasMaxLength(80).IsRequired();
    }

    public void Configure(EntityTypeBuilder<SurfaceCatalog> builder)
    {
        builder.ToTable("SurfaceCatalog");
        builder.HasKey(x => x.SurfaceCode);
        builder.Property(x => x.SurfaceCode).HasMaxLength(2).IsUnicode(false);
        builder.Property(x => x.SurfaceName).HasMaxLength(30).IsRequired();
    }

    public void Configure(EntityTypeBuilder<PatientToothStatus> builder)
    {
        builder.ToTable("PatientToothStatuses");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.PatientId, x.FdiCode }).IsUnique();
        builder.HasOne(x => x.Patient)
            .WithMany(p => p.ToothStatuses)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Tooth)
            .WithMany()
            .HasForeignKey(x => x.FdiCode)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.UpdatedByDoctor)
            .WithMany()
            .HasForeignKey(x => x.UpdatedByDoctorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasQueryFilter(x => !x.Patient.IsDeleted);
    }

    public void Configure(EntityTypeBuilder<ToothCondition> builder)
    {
        builder.ToTable("ToothConditions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.SurfaceCode).HasMaxLength(2).IsUnicode(false);
        builder.Property(x => x.Material).HasMaxLength(60);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.HasIndex(x => new { x.PatientId, x.FdiCode, x.RecordedAtUtc });
        builder.HasOne(x => x.Patient)
            .WithMany(p => p.ToothConditions)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Tooth)
            .WithMany()
            .HasForeignKey(x => x.FdiCode)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Surface)
            .WithMany()
            .HasForeignKey(x => x.SurfaceCode)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Doctor)
            .WithMany()
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.MedicalRecord)
            .WithMany(m => m.ToothConditions)
            .HasForeignKey(x => x.MedicalRecordId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.TreatmentItem)
            .WithMany()
            .HasForeignKey(x => x.TreatmentItemId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasQueryFilter(x => !x.Patient.IsDeleted);
    }
}

internal sealed class TreatmentAndBillingConfigurations :
    IEntityTypeConfiguration<Procedure>,
    IEntityTypeConfiguration<TreatmentPlan>,
    IEntityTypeConfiguration<TreatmentItem>,
    IEntityTypeConfiguration<Prescription>,
    IEntityTypeConfiguration<PrescriptionItem>,
    IEntityTypeConfiguration<Invoice>,
    IEntityTypeConfiguration<InvoiceItem>,
    IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Procedure> builder)
    {
        builder.ToTable("Procedures", t =>
        {
            t.HasCheckConstraint("CK_Procedures_Price", "[DefaultPrice] >= 0");
            t.HasCheckConstraint("CK_Procedures_Minutes", "[EstimatedMinutes] > 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Category).HasMaxLength(80).IsRequired();
        builder.Property(x => x.DefaultPrice).HasPrecision(18, 2);
        builder.HasIndex(x => x.Code).IsUnique();
    }

    public void Configure(EntityTypeBuilder<TreatmentPlan> builder)
    {
        builder.ToTable("TreatmentPlans");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => new { x.PatientId, x.Status });
        builder.HasOne(x => x.Patient)
            .WithMany(p => p.TreatmentPlans)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Doctor)
            .WithMany(d => d.TreatmentPlans)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasQueryFilter(x => !x.Patient.IsDeleted);
    }

    public void Configure(EntityTypeBuilder<TreatmentItem> builder)
    {
        builder.ToTable("TreatmentItems", t =>
        {
            t.HasCheckConstraint("CK_TreatmentItems_Price", "[UnitPriceSnapshot] >= 0");
            t.HasCheckConstraint("CK_TreatmentItems_Qty", "[Quantity] >= 1");
            t.HasCheckConstraint("CK_TreatmentItems_Discount", "[DiscountAmount] >= 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.SurfaceCode).HasMaxLength(2).IsUnicode(false);
        builder.Property(x => x.UnitPriceSnapshot).HasPrecision(18, 2);
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 2);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.HasOne(x => x.TreatmentPlan)
            .WithMany(p => p.Items)
            .HasForeignKey(x => x.TreatmentPlanId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Procedure)
            .WithMany()
            .HasForeignKey(x => x.ProcedureId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Tooth)
            .WithMany()
            .HasForeignKey(x => x.FdiCode)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Surface)
            .WithMany()
            .HasForeignKey(x => x.SurfaceCode)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Appointment)
            .WithMany()
            .HasForeignKey(x => x.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasQueryFilter(x => !x.TreatmentPlan.Patient.IsDeleted);
    }

    public void Configure(EntityTypeBuilder<Prescription> builder)
    {
        builder.ToTable("Prescriptions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.HasIndex(x => new { x.PatientId, x.IssuedAtUtc });
        builder.HasOne(x => x.Patient)
            .WithMany(p => p.Prescriptions)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Doctor)
            .WithMany(d => d.Prescriptions)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Appointment)
            .WithMany()
            .HasForeignKey(x => x.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.MedicalRecord)
            .WithMany()
            .HasForeignKey(x => x.MedicalRecordId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasQueryFilter(x => !x.Patient.IsDeleted);
    }

    public void Configure(EntityTypeBuilder<PrescriptionItem> builder)
    {
        builder.ToTable("PrescriptionItems");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.MedicationName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Dosage).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Frequency).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Duration).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Instructions).HasMaxLength(300);
        builder.HasOne(x => x.Prescription)
            .WithMany(p => p.Items)
            .HasForeignKey(x => x.PrescriptionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasQueryFilter(x => !x.Prescription.Patient.IsDeleted);
    }

    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices", t =>
        {
            t.HasCheckConstraint("CK_Invoices_Amounts", "[TotalAmount] >= 0 AND [PaidAmount] >= 0 AND [PaidAmount] <= [TotalAmount]");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.InvoiceNumber).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Subtotal).HasPrecision(18, 2);
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 2);
        builder.Property(x => x.TaxAmount).HasPrecision(18, 2);
        builder.Property(x => x.TotalAmount).HasPrecision(18, 2);
        builder.Property(x => x.PaidAmount).HasPrecision(18, 2);
        builder.Property(x => x.VoidReason).HasMaxLength(300);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => x.InvoiceNumber).IsUnique();
        builder.HasIndex(x => new { x.PatientId, x.Status });
        builder.HasIndex(x => x.IssuedAtUtc);
        builder.HasOne(x => x.Patient)
            .WithMany(p => p.Invoices)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.TreatmentPlan)
            .WithMany(tp => tp.Invoices)
            .HasForeignKey(x => x.TreatmentPlanId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasQueryFilter(x => !x.Patient.IsDeleted);
    }

    public void Configure(EntityTypeBuilder<InvoiceItem> builder)
    {
        builder.ToTable("InvoiceItems", t =>
        {
            t.HasCheckConstraint("CK_InvoiceItems_LineTotal", "[LineTotal] >= 0 AND [UnitPrice] >= 0 AND [Quantity] >= 1");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Description).HasMaxLength(200).IsRequired();
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 2);
        builder.Property(x => x.LineTotal).HasPrecision(18, 2);
        builder.HasIndex(x => x.TreatmentItemId)
            .IsUnique()
            .HasFilter("[TreatmentItemId] IS NOT NULL");
        builder.HasOne(x => x.Invoice)
            .WithMany(i => i.Items)
            .HasForeignKey(x => x.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.TreatmentItem)
            .WithOne(ti => ti.InvoiceItem)
            .HasForeignKey<InvoiceItem>(x => x.TreatmentItemId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Procedure)
            .WithMany()
            .HasForeignKey(x => x.ProcedureId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasQueryFilter(x => !x.Invoice.Patient.IsDeleted);
    }

    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments", t => t.HasCheckConstraint("CK_Payments_Amount", "[Amount] > 0"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.ReferenceNumber).HasMaxLength(100);
        builder.Property(x => x.Notes).HasMaxLength(300);
        builder.HasIndex(x => new { x.InvoiceId, x.PaidAtUtc });
        builder.HasOne(x => x.Invoice)
            .WithMany(i => i.Payments)
            .HasForeignKey(x => x.InvoiceId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasQueryFilter(x => !x.Invoice.Patient.IsDeleted);
    }
}
