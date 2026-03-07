using HospitalManagement.Domain.Common;
using HospitalManagement.Domain.PatientRegistration.Events;
using HospitalManagement.Domain.PatientRegistration.ValueObjects;

namespace HospitalManagement.Domain.PatientRegistration.Entities;

/// <summary>
/// Aggregate Root for the Patient Registration bounded context.
/// Represents a patient's identity and contact information.
/// </summary>
public class Patient : AggregateRoot
{
    public FullName Name { get; private set; } = null!;
    public DateTime DateOfBirth { get; private set; }
    public string Gender { get; private set; } = null!;
    public ContactInfo Contact { get; private set; } = null!;
    public Address Address { get; private set; } = null!;
    public EmergencyContact EmergencyContact { get; private set; } = null!;
    public InsuranceInfo? Insurance { get; private set; }
    public DateTime RegisteredAt { get; private set; }

    private Patient() { } // EF Core

    public static Patient Register(
        FullName name,
        DateTime dateOfBirth,
        string gender,
        ContactInfo contact,
        Address address,
        EmergencyContact emergencyContact,
        InsuranceInfo? insurance = null)
    {
        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            Name = name,
            DateOfBirth = dateOfBirth,
            Gender = gender,
            Contact = contact,
            Address = address,
            EmergencyContact = emergencyContact,
            Insurance = insurance,
            RegisteredAt = DateTime.UtcNow
        };

        // Domain Event: other bounded contexts will react to this
        patient.AddDomainEvent(new PatientRegisteredEvent(patient.Id, name.ToString()));

        return patient;
    }

    public void UpdateInsurance(InsuranceInfo insurance)
    {
        Insurance = insurance ?? throw new ArgumentNullException(nameof(insurance));
    }

    public void UpdateAddress(Address newAddress)
    {
        Address = newAddress ?? throw new ArgumentNullException(nameof(newAddress));
    }
}
