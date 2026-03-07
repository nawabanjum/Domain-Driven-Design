using HospitalManagement.Domain.Clinical.ValueObjects;
using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Clinical.Entities;

/// <summary>
/// Child Entity inside the MedicalRecord aggregate.
/// Represents a single visit/interaction between doctor and patient.
/// </summary>
public class Encounter : Entity
{
    public Guid DoctorId { get; private set; }
    public DateTime Date { get; private set; }
    public Vitals Vitals { get; private set; } = null!;
    public Diagnosis? Diagnosis { get; private set; }
    public string? Notes { get; private set; }

    public string SymptomsJson { get; private set; } = "[]";

    public List<Prescription> Prescriptions { get; private set; } = [];

    public IReadOnlyList<string> GetSymptoms() =>
        System.Text.Json.JsonSerializer.Deserialize<List<string>>(SymptomsJson) ?? [];

    private Encounter() { } // EF Core

    public Encounter(Guid doctorId, Vitals vitals, List<string> symptoms)
    {
        Id = Guid.NewGuid();
        DoctorId = doctorId;
        Date = DateTime.UtcNow;
        Vitals = vitals;
        SymptomsJson = System.Text.Json.JsonSerializer.Serialize(symptoms);
    }

    internal void SetDiagnosis(Diagnosis diagnosis, string? notes)
    {
        Diagnosis = diagnosis;
        Notes = notes;
    }

    internal void AddPrescription(Medication medication, int durationDays)
    {
        Prescriptions.Add(new Prescription(medication, durationDays));
    }
}
