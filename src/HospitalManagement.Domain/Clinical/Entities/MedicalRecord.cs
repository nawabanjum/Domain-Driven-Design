using HospitalManagement.Domain.Clinical.Events;
using HospitalManagement.Domain.Clinical.ValueObjects;
using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Clinical.Entities;

/// <summary>
/// Aggregate Root for the Clinical bounded context.
/// In this context, "Patient" is a medical record with encounters, allergies, prescriptions.
/// Notice: it does NOT know about billing, insurance, or address — those belong to other contexts.
/// </summary>
public class MedicalRecord : AggregateRoot
{
    public Guid PatientId { get; private set; }  // Reference by ID only — not a Patient object!

    public string AllergiesJson { get; private set; } = "[]";

    public List<Encounter> Encounters { get; private set; } = [];

    public IReadOnlyList<string> GetAllergies() =>
        System.Text.Json.JsonSerializer.Deserialize<List<string>>(AllergiesJson) ?? [];

    private MedicalRecord() { } // EF Core

    public static MedicalRecord Create(Guid patientId)
    {
        return new MedicalRecord
        {
            Id = Guid.NewGuid(),
            PatientId = patientId
        };
    }

    public void AddAllergy(string allergy)
    {
        if (string.IsNullOrWhiteSpace(allergy))
            throw new ArgumentException("Allergy cannot be empty.");

        var allergies = System.Text.Json.JsonSerializer.Deserialize<List<string>>(AllergiesJson) ?? [];
        if (!allergies.Contains(allergy, StringComparer.OrdinalIgnoreCase))
        {
            allergies.Add(allergy);
            AllergiesJson = System.Text.Json.JsonSerializer.Serialize(allergies);
        }
    }

    public Encounter StartEncounter(Guid doctorId, Vitals vitals, List<string> symptoms)
    {
        if (symptoms.Count == 0)
            throw new InvalidOperationException("At least one symptom is required to start an encounter.");

        var encounter = new Encounter(doctorId, vitals, symptoms);
        Encounters.Add(encounter);
        return encounter;
    }

    public void AddDiagnosis(Guid encounterId, Diagnosis diagnosis, string? notes)
    {
        var encounter = Encounters.SingleOrDefault(e => e.Id == encounterId)
            ?? throw new InvalidOperationException($"Encounter {encounterId} not found.");

        encounter.SetDiagnosis(diagnosis, notes);
    }

    public void AddPrescription(Guid encounterId, Medication medication, int durationDays)
    {
        // Business Rule: check allergies before prescribing!
        var allergies = GetAllergies();
        if (allergies.Any(a => medication.Name.Contains(a, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Cannot prescribe {medication.Name} — patient has a known allergy!");

        var encounter = Encounters.SingleOrDefault(e => e.Id == encounterId)
            ?? throw new InvalidOperationException($"Encounter {encounterId} not found.");

        encounter.AddPrescription(medication, durationDays);

        // Publish domain event — Pharmacy context will react to this
        AddDomainEvent(new PrescriptionIssuedEvent(Id, PatientId, medication.Name));
    }
}
