using HospitalManagement.Domain.PatientRegistration.Entities;

namespace HospitalManagement.Application.PatientRegistration;

public interface IPatientRepository
{
    Task<Patient?> GetByIdAsync(Guid id);
    Task<List<Patient>> GetAllAsync();
    Task AddAsync(Patient patient);
    Task SaveChangesAsync();
}
