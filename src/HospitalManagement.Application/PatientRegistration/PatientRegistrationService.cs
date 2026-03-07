using HospitalManagement.Domain.PatientRegistration.Entities;
using HospitalManagement.Domain.PatientRegistration.ValueObjects;

namespace HospitalManagement.Application.PatientRegistration;

public class PatientRegistrationService
{
    private readonly IPatientRepository _repository;

    public PatientRegistrationService(IPatientRepository repository)
    {
        _repository = repository;
    }

    public async Task<Patient> RegisterPatientAsync(RegisterPatientRequest request)
    {
        var name = new FullName(request.FirstName, request.LastName);
        var contact = new ContactInfo(request.Phone, request.Email);
        var address = new Address(request.Street, request.City, request.State, request.ZipCode);
        var emergency = new EmergencyContact(request.EmergencyName, request.EmergencyPhone, request.EmergencyRelationship);

        InsuranceInfo? insurance = null;
        if (!string.IsNullOrWhiteSpace(request.InsuranceProvider))
        {
            insurance = new InsuranceInfo(request.InsuranceProvider, request.InsurancePolicyNumber!, request.InsuranceExpiry!.Value);
        }

        // Domain logic happens inside the aggregate
        var patient = Patient.Register(name, request.DateOfBirth, request.Gender, contact, address, emergency, insurance);

        await _repository.AddAsync(patient);
        await _repository.SaveChangesAsync();

        return patient;
    }

    public async Task<Patient?> GetPatientAsync(Guid id) => await _repository.GetByIdAsync(id);

    public async Task<List<Patient>> GetAllPatientsAsync() => await _repository.GetAllAsync();
}

public record RegisterPatientRequest(
    string FirstName,
    string LastName,
    DateTime DateOfBirth,
    string Gender,
    string Phone,
    string Email,
    string Street,
    string City,
    string State,
    string ZipCode,
    string EmergencyName,
    string EmergencyPhone,
    string EmergencyRelationship,
    string? InsuranceProvider = null,
    string? InsurancePolicyNumber = null,
    DateTime? InsuranceExpiry = null);
