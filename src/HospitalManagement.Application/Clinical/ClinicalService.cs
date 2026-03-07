using HospitalManagement.Domain.Clinical.Entities;
using HospitalManagement.Domain.Clinical.ValueObjects;

namespace HospitalManagement.Application.Clinical;

public class ClinicalService
{
    private readonly IMedicalRecordRepository _repository;

    public ClinicalService(IMedicalRecordRepository repository)
    {
        _repository = repository;
    }

    public async Task<MedicalRecord> CreateMedicalRecordAsync(Guid patientId)
    {
        var existing = await _repository.GetByPatientIdAsync(patientId);
        if (existing is not null)
            throw new InvalidOperationException("Medical record already exists for this patient.");

        var record = MedicalRecord.Create(patientId);
        await _repository.AddAsync(record);
        await _repository.SaveChangesAsync();
        return record;
    }

    public async Task AddAllergyAsync(Guid medicalRecordId, string allergy)
    {
        var record = await GetRecordOrThrowAsync(medicalRecordId);
        record.AddAllergy(allergy);
        await _repository.SaveChangesAsync();
    }

    public async Task<Encounter> StartEncounterAsync(Guid medicalRecordId, StartEncounterRequest request)
    {
        var record = await GetRecordOrThrowAsync(medicalRecordId);

        var vitals = new Vitals(
            request.SystolicBP, request.DiastolicBP,
            request.HeartRate, request.TemperatureCelsius, request.WeightKg);

        var encounter = record.StartEncounter(request.DoctorId, vitals, request.Symptoms);
        await _repository.SaveChangesAsync();
        return encounter;
    }

    public async Task AddDiagnosisAsync(Guid medicalRecordId, Guid encounterId, string icdCode, string description, string? notes)
    {
        var record = await GetRecordOrThrowAsync(medicalRecordId);
        record.AddDiagnosis(encounterId, new Diagnosis(icdCode, description), notes);
        await _repository.SaveChangesAsync();
    }

    public async Task AddPrescriptionAsync(Guid medicalRecordId, Guid encounterId, AddPrescriptionRequest request)
    {
        var record = await GetRecordOrThrowAsync(medicalRecordId);
        var medication = new Medication(request.MedicationName, request.Dosage, request.Frequency);
        record.AddPrescription(encounterId, medication, request.DurationDays);
        await _repository.SaveChangesAsync();
    }

    public async Task<MedicalRecord?> GetByPatientIdAsync(Guid patientId) =>
        await _repository.GetByPatientIdAsync(patientId);

    public async Task<MedicalRecord?> GetByIdAsync(Guid id) =>
        await _repository.GetByIdAsync(id);

    public async Task<List<MedicalRecord>> GetAllAsync() =>
        await _repository.GetAllAsync();

    private async Task<MedicalRecord> GetRecordOrThrowAsync(Guid id) =>
        await _repository.GetByIdAsync(id)
        ?? throw new InvalidOperationException($"Medical record {id} not found.");
}

public record StartEncounterRequest(
    Guid DoctorId,
    int SystolicBP,
    int DiastolicBP,
    int HeartRate,
    decimal TemperatureCelsius,
    decimal WeightKg,
    List<string> Symptoms);

public record AddPrescriptionRequest(
    string MedicationName,
    string Dosage,
    string Frequency,
    int DurationDays);
