using HospitalManagement.Domain.Clinical.ValueObjects;
using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Clinical.Entities;

/// <summary>
/// Child Entity inside the MedicalRecord aggregate.
/// Cannot be accessed directly from outside — only through MedicalRecord.
/// </summary>
public class Prescription : Entity
{
    public Medication Medication { get; private set; } = null!;
    public int DurationDays { get; private set; }
    public DateTime IssuedAt { get; private set; }

    private Prescription() { } // EF Core

    public Prescription(Medication medication, int durationDays)
    {
        Id = Guid.NewGuid();
        Medication = medication;
        DurationDays = durationDays;
        IssuedAt = DateTime.UtcNow;
    }
}
