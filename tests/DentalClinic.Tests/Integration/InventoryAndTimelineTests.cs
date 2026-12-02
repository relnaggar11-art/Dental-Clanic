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

public sealed class InventoryAndTimelineTests : IDisposable
{
    private readonly DentalClinicDbContext _db;
    private readonly TestCurrentUser _currentUser = new();
    private readonly TestClock _clock = new();
    private readonly IAuditService _audit;

    public InventoryAndTimelineTests()
    {
        var opts = new DbContextOptionsBuilder<DentalClinicDbContext>()
            .UseInMemoryDatabase($"InvTimelineDb_{Guid.NewGuid():N}")
            .Options;
        _db = new DentalClinicDbContext(opts);
        _audit = new AuditService(_db, _currentUser, _clock);
    }

    [Fact]
    public async Task InventoryService_ShouldTrackStockChanges_DetectLowStock_AndRejectNegativeStock()
    {
        _currentUser.Role = ClinicRoles.Admin;
        var service = new InventoryService(_db, _currentUser, _clock, _audit);

        var item = await service.CreateAsync(new CreateInventoryItemRequestDto(
            "GLV-M", "Nitrile Gloves (M)", "Consumables", "Box", InitialQuantity: 6, ReorderLevel: 5, UnitCost: 120m));

        item.IsLowStock.Should().BeFalse();

        // Consuming 2 drops stock to 4 <= ReorderLevel(5) -> IsLowStock becomes true
        var afterOut = await service.AdjustStockAsync(item.Id, new AdjustInventoryStockRequestDto(InventoryTransactionType.StockOut, 2, "Chair 1"));
        afterOut.QuantityOnHand.Should().Be(4);
        afterOut.IsLowStock.Should().BeTrue();

        var lowStockAlerts = await service.GetLowStockAsync();
        lowStockAlerts.Should().ContainSingle(i => i.Id == item.Id);

        // Consuming 5 more when only 4 on hand must fail
        var overUseAct = async () => await service.AdjustStockAsync(item.Id, new AdjustInventoryStockRequestDto(InventoryTransactionType.StockOut, 5, null));
        await overUseAct.Should().ThrowAsync<BusinessRuleException>().Where(ex => ex.Code == "insufficient_stock");

        var txs = await service.GetTransactionsAsync(item.Id);
        txs.Should().HaveCount(2);
    }

    [Fact]
    public async Task PatientTimelineService_ShouldReturnRoleFilteredChronologicalEvents()
    {
        var patient = new Patient
        {
            PatientCode = "PAT-000010",
            FullName = "Layla Karim",
            Phone = "+201055555555",
            DateOfBirth = new DateOnly(1990, 4, 1),
            Gender = Gender.Female
        };
        var doctor = new Doctor
        {
            UserId = Guid.NewGuid(),
            FullName = "Dr. Rami",
            Specialization = "General",
            LicenseNumber = "LIC-77"
        };
        _db.Patients.Add(patient);
        _db.Doctors.Add(doctor);
        _db.MedicalRecords.Add(new MedicalRecord
        {
            PatientId = patient.Id,
            DoctorId = doctor.Id,
            ChiefComplaint = "Sensitivity",
            CreatedAtUtc = _clock.UtcNow.AddHours(-2)
        });

        var proc = new Procedure { Code = "EXAM", Name = "Exam", Category = "Diagnostic", DefaultPrice = 250m, EstimatedMinutes = 20, RequiresTooth = false };
        _db.Procedures.Add(proc);

        var inv = new Invoice { InvoiceNumber = "INV-10", PatientId = patient.Id };
        inv.Items.Add(new InvoiceItem { ProcedureId = proc.Id, Description = "Exam", Quantity = 1, UnitPrice = 250m, LineTotal = 250m });
        inv.RecalculateTotals(0m, 0m);
        inv.Issue(_clock.UtcNow.AddHours(-1));
        _db.Invoices.Add(inv);

        await _db.SaveChangesAsync();

        var timelineService = new PatientTimelineService(_db, _currentUser);

        _currentUser.Role = ClinicRoles.Doctor;
        var docTimeline = await timelineService.GetTimelineAsync(patient.Id);
        docTimeline.Should().Contain(e => e.EventType == "MedicalRecord");
        docTimeline.Should().NotContain(e => e.EventType == "Invoice");

        _currentUser.Role = ClinicRoles.Accountant;
        var accTimeline = await timelineService.GetTimelineAsync(patient.Id);
        accTimeline.Should().Contain(e => e.EventType == "Invoice");
        accTimeline.Should().NotContain(e => e.EventType == "MedicalRecord");

        _currentUser.Role = ClinicRoles.Admin;
        var adminTimeline = await timelineService.GetTimelineAsync(patient.Id);
        adminTimeline.Should().HaveCount(2);
        adminTimeline[0].EventType.Should().Be("Invoice"); // newest first
    }

    public void Dispose() => _db.Dispose();

    private sealed class TestCurrentUser : ICurrentUserService
    {
        public Guid? UserId => Guid.NewGuid();
        public string? Email => "test@dcms.local";
        public string? Role { get; set; } = ClinicRoles.Admin;
        public Guid? DoctorId => null;
        public string? IpAddress => "127.0.0.1";
        public bool IsAuthenticated => true;
        public bool IsInRole(string role) => string.Equals(Role, role, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class TestClock : IDateTimeProvider
    {
        public DateTime UtcNow => new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
    }
}
