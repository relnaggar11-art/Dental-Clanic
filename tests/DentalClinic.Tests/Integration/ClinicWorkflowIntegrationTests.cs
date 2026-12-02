using DentalClinic.Application.Common;
using DentalClinic.Application.DTOs;
using DentalClinic.Application.Features;
using DentalClinic.Application.Interfaces;
using DentalClinic.Domain.Common;
using DentalClinic.Domain.Entities;
using DentalClinic.Domain.Enums;
using DentalClinic.Infrastructure.Persistence;
using DentalClinic.Infrastructure.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Tests.Integration;

public sealed class ClinicWorkflowIntegrationTests : IDisposable
{
    private readonly DentalClinicDbContext _db;
    private readonly TestCurrentUser _currentUser;
    private readonly TestDateTimeProvider _clock;
    private readonly IAuditService _audit;

    private readonly Guid _doctorId = Guid.NewGuid();
    private readonly Guid _doctorUserId = Guid.NewGuid();
    private readonly Guid _patientId = Guid.NewGuid();

    public ClinicWorkflowIntegrationTests()
    {
        var options = new DbContextOptionsBuilder<DentalClinicDbContext>()
            .UseInMemoryDatabase($"DentalClinicTestDb_{Guid.NewGuid():N}")
            .Options;

        _db = new DentalClinicDbContext(options);
        _currentUser = new TestCurrentUser();
        _clock = new TestDateTimeProvider(new DateTime(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc));
        _audit = new AuditService(_db, _currentUser, _clock);

        SeedTestWorld();
    }

    private void SeedTestWorld()
    {
        _db.SurfaceCatalog.AddRange(DentalCatalogSeedData.GetSurfaces());
        _db.ToothCatalog.AddRange(DentalCatalogSeedData.GetFdiTeeth());
        _db.Procedures.AddRange(DentalCatalogSeedData.GetDefaultProcedures());
        _db.ClinicSettings.Add(new ClinicSettings
        {
            ClinicName = "Test Dental Clinic",
            DefaultSlotMinutes = 30,
            CurrencyCode = "EGP",
            TaxRatePercent = 14m
        });

        var doctor = new Doctor
        {
            Id = _doctorId,
            UserId = _doctorUserId,
            FullName = "Dr. Sara Ahmed",
            Specialization = "Endodontics",
            LicenseNumber = "LIC-9001",
            ConsultationFee = 350m,
            IsActive = true
        };
        // Working Thursday 09:00 - 17:00 UTC (2026-12-10 is Thursday)
        doctor.Schedules.Add(new DoctorSchedule
        {
            DoctorId = _doctorId,
            DayOfWeek = DayOfWeek.Thursday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(17, 0),
            SlotDurationMinutes = 30,
            IsActive = true
        });
        _db.Doctors.Add(doctor);

        _db.Patients.Add(new Patient
        {
            Id = _patientId,
            PatientCode = "PAT-000001",
            FullName = "Omar Hassan",
            Phone = "+201012345678",
            DateOfBirth = new DateOnly(1995, 5, 12),
            Gender = Gender.Male,
            Allergies = "Penicillin",
            ChronicConditions = "None"
        });

        _db.SaveChanges();
    }

    [Fact]
    public async Task AppointmentScheduling_ShouldPreventOverlapsAndTimeOff_AndCalculateAvailability()
    {
        _currentUser.SetUser(Guid.NewGuid(), "reception@clinic.local", ClinicRoles.Receptionist, null);
        var aptService = new AppointmentService(_db, _currentUser, _clock, _audit);
        var doctorService = new DoctorService(_db, null!, _currentUser, _clock, _audit);

        // 1. Outside working hours (08:00 < 09:00) must fail
        var earlyAct = async () => await aptService.CreateAsync(new CreateAppointmentRequestDto(
            _patientId, _doctorId, new DateTime(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc), 30, "Checkup", null));
        await earlyAct.Should().ThrowAsync<BusinessRuleException>();

        // 2. Book 10:00 - 10:30 successfully
        var booked = await aptService.CreateAsync(new CreateAppointmentRequestDto(
            _patientId, _doctorId, new DateTime(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc), 30, "Pain", null));
        booked.Status.Should().Be(AppointmentStatus.Scheduled);

        // 3. Overlapping 10:15 - 10:45 must fail with ConflictException
        var overlapAct = async () => await aptService.CreateAsync(new CreateAppointmentRequestDto(
            _patientId, _doctorId, new DateTime(2026, 12, 10, 10, 15, 0, DateTimeKind.Utc), 30, "Overlap", null));
        await overlapAct.Should().ThrowAsync<ConflictException>();

        // 4. Add TimeOff 12:00 - 13:00 and verify slot blocked
        _currentUser.SetUser(Guid.NewGuid(), "admin@clinic.local", ClinicRoles.Admin, null);
        await doctorService.AddTimeOffAsync(_doctorId, new CreateDoctorTimeOffRequestDto(
            new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 10, 13, 0, 0, DateTimeKind.Utc),
            "Lunch Break"));

        var timeOffAct = async () => await aptService.CreateAsync(new CreateAppointmentRequestDto(
            _patientId, _doctorId, new DateTime(2026, 12, 10, 12, 30, 0, DateTimeKind.Utc), 30, "During break", null));
        await timeOffAct.Should().ThrowAsync<ConflictException>();

        // 5. Availability should exclude 10:00-10:30 and 12:00-13:00
        var availability = await doctorService.GetAvailabilityAsync(_doctorId, new DateOnly(2026, 12, 10), 30);
        availability.AvailableSlots.Should().NotContain(s => s.StartTimeUtc.Hour == 10 && s.StartTimeUtc.Minute == 0);
        availability.AvailableSlots.Should().NotContain(s => s.StartTimeUtc.Hour == 12);
        availability.AvailableSlots.Should().Contain(s => s.StartTimeUtc.Hour == 9 && s.StartTimeUtc.Minute == 0);

        // 6. Upcoming reminders should include the booked appointment within 24 hours
        _currentUser.SetUser(Guid.NewGuid(), "reception@clinic.local", ClinicRoles.Receptionist, null);
        var reminders = await aptService.GetUpcomingRemindersAsync(24);
        reminders.Should().ContainSingle(r => r.AppointmentId == booked.Id && r.SuggestedMessage.Contains("Omar Hassan"));
    }

    [Fact]
    public async Task DentalChartAndClinicalWorkflow_ShouldValidateFdiSurfacesAndPreserveImmutability()
    {
        _currentUser.SetUser(_doctorUserId, "sara@clinic.local", ClinicRoles.Doctor, _doctorId);
        var chartService = new DentalChartService(_db, _currentUser, _clock, _audit);
        var recordService = new MedicalRecordService(_db, _currentUser, _clock, _audit);

        // Catalog should contain all 52 FDI teeth (32 permanent + 20 primary) and 8 surfaces
        var catalog = await chartService.GetCatalogAsync();
        catalog.Teeth.Should().HaveCount(52);
        catalog.Surfaces.Should().HaveCount(8);

        // Anterior tooth 11 rejects 'O' (Occlusal)
        var anteriorAct = async () => await chartService.RecordConditionAsync(_patientId,
            new RecordToothConditionRequestDto(11, "O", ToothConditionType.Caries, ToothConditionStatus.Planned, null, null, null, null));
        await anteriorAct.Should().ThrowAsync<BusinessRuleException>();

        // Posterior tooth 36 accepts 'O' (Occlusal)
        var cond = await chartService.RecordConditionAsync(_patientId,
            new RecordToothConditionRequestDto(36, "O", ToothConditionType.Caries, ToothConditionStatus.Planned, "Composite", null, null, "Deep occlusal caries"));
        cond.FdiCode.Should().Be(36);
        cond.SurfaceCode.Should().Be("O");

        // Finalized medical record becomes immutable; addendum succeeds
        var record = await recordService.CreateAsync(new CreateMedicalRecordRequestDto(
            _patientId, null, "Pain on lower left molar", "Caries on 36 O", "Schedule filling",
            [new CreateDiagnosisDto("K02.1", "Dentin caries", null, 36, "O")],
            FinalizeNow: true));

        record.IsFinalized.Should().BeTrue();
        var editAct = async () => await recordService.UpdateDraftAsync(record.Id,
            new UpdateMedicalRecordRequestDto("Changed", null, null, null, record.RowVersion));
        await editAct.Should().ThrowAsync<ConflictException>();

        var withAddendum = await recordService.AddAddendumAsync(record.Id, new AddMedicalRecordAddendumRequestDto("Patient requested morning follow-up."));
        withAddendum.Addenda.Should().HaveCount(1);
    }

    [Fact]
    public async Task TreatmentPlanAndBilling_ShouldSnapshotPrices_PreventDoubleBilling_AndTrackPartialPayments()
    {
        _currentUser.SetUser(_doctorUserId, "sara@clinic.local", ClinicRoles.Doctor, _doctorId);
        var procService = new ProcedureService(_db, _currentUser, _clock, _audit);
        var planService = new TreatmentPlanService(_db, _currentUser, _clock, _audit);
        var billingService = new BillingService(_db, _currentUser, _clock, _audit);
        var reportService = new ReportService(_db, _currentUser, _clock);

        var fillingProc = await _db.Procedures.FirstAsync(p => p.Code == "FILL-01");
        var originalPrice = fillingProc.DefaultPrice; // 850m

        // Create plan -> snapshots 850m and adds Planned tooth condition on 36 O
        var plan = await planService.CreateAsync(new CreateTreatmentPlanRequestDto(
            _patientId,
            "Tooth 36 Restoration",
            null,
            TreatmentPlanStatus.Approved,
            [new CreateTreatmentItemRequestDto(fillingProc.Id, 36, "O", 1, 50m, null, null, null)]));

        plan.EstimatedTotal.Should().Be(originalPrice - 50m);

        // Admin raises catalog price later -> existing plan item must keep 850m snapshot!
        _currentUser.SetUser(Guid.NewGuid(), "admin@clinic.local", ClinicRoles.Admin, null);
        await procService.UpdateAsync(fillingProc.Id, new UpdateProcedureRequestDto(
            fillingProc.Name, fillingProc.Category, 1200m, fillingProc.EstimatedMinutes, true, true));

        var reloadedPlan = await planService.GetByIdAsync(plan.Id);
        reloadedPlan.Items.Single().UnitPriceSnapshot.Should().Be(originalPrice);

        // Doctor completes treatment item & updates dental chart
        _currentUser.SetUser(_doctorUserId, "sara@clinic.local", ClinicRoles.Doctor, _doctorId);
        var completedPlan = await planService.UpdateItemStatusAsync(
            plan.Id, reloadedPlan.Items.Single().Id,
            new UpdateTreatmentItemStatusRequestDto(TreatmentItemStatus.Completed, true));
        completedPlan.Status.Should().Be(TreatmentPlanStatus.Completed);
        completedPlan.CompletionPercentage.Should().Be(100m);

        // Accountant bills the TreatmentItem -> 14% tax applied on 800m = 912m
        _currentUser.SetUser(Guid.NewGuid(), "acc@clinic.local", ClinicRoles.Accountant, null);
        var invoice = await billingService.CreateInvoiceAsync(new CreateInvoiceRequestDto(
            _patientId,
            plan.Id,
            0m,
            DateOnly.FromDateTime(_clock.UtcNow.AddDays(7)),
            null,
            IssueImmediately: true,
            [new CreateInvoiceItemRequestDto(reloadedPlan.Items.Single().Id, null, 1, 50m, null)]));

        invoice.TotalAmount.Should().Be(912m);
        invoice.Status.Should().Be(InvoiceStatus.Issued);

        // Double-billing the same TreatmentItem must be rejected
        var doubleBillAct = async () => await billingService.CreateInvoiceAsync(new CreateInvoiceRequestDto(
            _patientId, plan.Id, 0m, null, null, true,
            [new CreateInvoiceItemRequestDto(reloadedPlan.Items.Single().Id, null, 1, 50m, null)]));
        await doubleBillAct.Should().ThrowAsync<ConflictException>();

        // Partial payment -> PartiallyPaid, then remaining balance -> Paid
        await billingService.RecordPaymentAsync(new CreatePaymentRequestDto(invoice.Id, 400m, PaymentMethod.Cash, null, "Deposit"));
        var afterPartial = await billingService.GetInvoiceByIdAsync(invoice.Id);
        afterPartial.Status.Should().Be(InvoiceStatus.PartiallyPaid);
        afterPartial.OutstandingBalance.Should().Be(512m);

        await billingService.RecordPaymentAsync(new CreatePaymentRequestDto(invoice.Id, 512m, PaymentMethod.Card, "TXN-88", "Final"));
        var afterFull = await billingService.GetInvoiceByIdAsync(invoice.Id);
        afterFull.Status.Should().Be(InvoiceStatus.Paid);
        afterFull.OutstandingBalance.Should().Be(0m);

        // Dashboard & Revenue report verify
        var dashboard = await reportService.GetDashboardAsync();
        dashboard.TotalBilledThisMonth.Should().Be(912m);
        dashboard.TotalCollectedThisMonth.Should().Be(912m);
        dashboard.TotalOutstandingReceivables.Should().Be(0m);
    }

    [Fact]
    public async Task RoleScoping_ShouldHideClinicalAlertsFromAccountant_AndBlockReceptionistAlertEdits()
    {
        var patientService = new PatientService(_db, _currentUser, _clock, _audit);

        _currentUser.SetUser(Guid.NewGuid(), "acc@clinic.local", ClinicRoles.Accountant, null);
        var accPatientView = await patientService.GetByIdAsync(_patientId);
        accPatientView.Allergies.Should().BeNull();
        accPatientView.ChronicConditions.Should().BeNull();

        _currentUser.SetUser(Guid.NewGuid(), "rec@clinic.local", ClinicRoles.Receptionist, null);
        var recEditAlerts = async () => await patientService.UpdateAsync(_patientId, new UpdatePatientRequestDto(
            "Omar Hassan", "+201012345678", null, null, new DateOnly(1995, 5, 12), Gender.Male,
            null, null, null, null, "Cleared Allergies", "None", null));
        await recEditAlerts.Should().ThrowAsync<ForbiddenAccessException>();
    }

    public void Dispose() => _db.Dispose();

    private sealed class TestCurrentUser : ICurrentUserService
    {
        public Guid? UserId { get; private set; }
        public string? Email { get; private set; }
        public string? Role { get; private set; }
        public Guid? DoctorId { get; private set; }
        public string? IpAddress => "127.0.0.1";
        public bool IsAuthenticated => UserId.HasValue;
        public bool IsInRole(string role) => string.Equals(Role, role, StringComparison.OrdinalIgnoreCase);

        public void SetUser(Guid userId, string email, string role, Guid? doctorId)
        {
            UserId = userId;
            Email = email;
            Role = role;
            DoctorId = doctorId;
        }
    }

    private sealed class TestDateTimeProvider(DateTime utcNow) : IDateTimeProvider
    {
        public DateTime UtcNow => utcNow;
    }
}
