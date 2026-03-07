using System.Collections.Concurrent;
using HospitalManagement.Application.PatientRegistration;
using HospitalManagement.Domain.PatientRegistration.Entities;

namespace HospitalManagement.Infrastructure.Persistence;

public class InMemoryPatientRepository : IPatientRepository
{
    private static readonly ConcurrentDictionary<Guid, Patient> _store = new();

    public Task<Patient?> GetByIdAsync(Guid id) =>
        Task.FromResult(_store.GetValueOrDefault(id));

    public Task<List<Patient>> GetAllAsync() =>
        Task.FromResult(_store.Values.ToList());

    public Task AddAsync(Patient patient)
    {
        _store[patient.Id] = patient;
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync() => Task.CompletedTask;
}
