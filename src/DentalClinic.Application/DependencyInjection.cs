using DentalClinic.Application.Features;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace DentalClinic.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<IClinicSettingsService, ClinicSettingsService>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IDoctorService, DoctorService>();
        services.AddScoped<IPatientService, PatientService>();
        services.AddScoped<IPatientAttachmentService, PatientAttachmentService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IMedicalRecordService, MedicalRecordService>();
        services.AddScoped<IDentalChartService, DentalChartService>();
        services.AddScoped<IProcedureService, ProcedureService>();
        services.AddScoped<ITreatmentPlanService, TreatmentPlanService>();
        services.AddScoped<IPrescriptionService, PrescriptionService>();
        services.AddScoped<IBillingService, BillingService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IPatientTimelineService, PatientTimelineService>();

        return services;
    }
}
