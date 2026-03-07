using HospitalManagement.Domain.Billing.Entities;

namespace HospitalManagement.Application.Billing;

public interface IInvoiceRepository
{
    Task<Invoice?> GetByIdAsync(Guid id);
    Task<List<Invoice>> GetByPatientIdAsync(Guid patientId);
    Task<List<Invoice>> GetAllAsync();
    Task AddAsync(Invoice invoice);
    Task SaveChangesAsync();
}
