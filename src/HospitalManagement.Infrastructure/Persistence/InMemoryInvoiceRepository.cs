using System.Collections.Concurrent;
using HospitalManagement.Application.Billing;
using HospitalManagement.Domain.Billing.Entities;

namespace HospitalManagement.Infrastructure.Persistence;

public class InMemoryInvoiceRepository : IInvoiceRepository
{
    private static readonly ConcurrentDictionary<Guid, Invoice> _store = new();

    public Task<Invoice?> GetByIdAsync(Guid id) =>
        Task.FromResult(_store.GetValueOrDefault(id));

    public Task<List<Invoice>> GetByPatientIdAsync(Guid patientId) =>
        Task.FromResult(_store.Values.Where(i => i.PatientId == patientId).ToList());

    public Task<List<Invoice>> GetAllAsync() =>
        Task.FromResult(_store.Values.ToList());

    public Task AddAsync(Invoice invoice)
    {
        _store[invoice.Id] = invoice;
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync() => Task.CompletedTask;
}
