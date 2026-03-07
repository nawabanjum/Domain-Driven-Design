using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.PatientRegistration.Events;

public class PatientRegisteredEvent : DomainEvent
{
    public Guid PatientId { get; }
    public string PatientName { get; }

    public PatientRegisteredEvent(Guid patientId, string patientName)
    {
        PatientId = patientId;
        PatientName = patientName;
    }
}
