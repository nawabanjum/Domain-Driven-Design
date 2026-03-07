using HospitalManagement.Domain.Clinical.Entities;

namespace HospitalManagement.Application.Clinical;

public interface IMedicalRecordRepository
{
    Task<MedicalRecord?> GetByIdAsync(Guid id);
    Task<MedicalRecord?> GetByPatientIdAsync(Guid patientId);
    Task<List<MedicalRecord>> GetAllAsync();
    Task AddAsync(MedicalRecord record);
    Task SaveChangesAsync();
}
