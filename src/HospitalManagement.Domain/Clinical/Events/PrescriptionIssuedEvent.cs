using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Clinical.Events;

public class PrescriptionIssuedEvent : DomainEvent
{
    public Guid MedicalRecordId { get; }
    public Guid PatientId { get; }
    public string MedicationName { get; }

    public PrescriptionIssuedEvent(Guid medicalRecordId, Guid patientId, string medicationName)
    {
        MedicalRecordId = medicalRecordId;
        PatientId = patientId;
        MedicationName = medicationName;
    }
}
