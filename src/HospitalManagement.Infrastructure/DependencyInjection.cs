using HospitalManagement.Application.Billing;
using HospitalManagement.Application.Clinical;
using HospitalManagement.Application.PatientRegistration;
using HospitalManagement.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace HospitalManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        // In-memory repositories (no database needed for this DDD demo)
        services.AddSingleton<IPatientRepository, InMemoryPatientRepository>();
        services.AddSingleton<IMedicalRecordRepository, InMemoryMedicalRecordRepository>();
        services.AddSingleton<IInvoiceRepository, InMemoryInvoiceRepository>();

        // Application Services
        services.AddScoped<PatientRegistrationService>();
        services.AddScoped<ClinicalService>();
        services.AddScoped<BillingService>();

        return services;
    }
}
