using System.Collections.Concurrent;
using HospitalManagement.Application.Clinical;
using HospitalManagement.Domain.Clinical.Entities;

namespace HospitalManagement.Infrastructure.Persistence;

public class InMemoryMedicalRecordRepository : IMedicalRecordRepository
{
    private static readonly ConcurrentDictionary<Guid, MedicalRecord> _store = new();

    public Task<MedicalRecord?> GetByIdAsync(Guid id) =>
        Task.FromResult(_store.GetValueOrDefault(id));

    public Task<MedicalRecord?> GetByPatientIdAsync(Guid patientId) =>
        Task.FromResult(_store.Values.FirstOrDefault(r => r.PatientId == patientId));

    public Task<List<MedicalRecord>> GetAllAsync() =>
        Task.FromResult(_store.Values.ToList());

    public Task AddAsync(MedicalRecord record)
    {
        _store[record.Id] = record;
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync() => Task.CompletedTask;
}
