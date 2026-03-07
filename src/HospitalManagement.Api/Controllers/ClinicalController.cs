using HospitalManagement.Application.Clinical;
using Microsoft.AspNetCore.Mvc;

namespace HospitalManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("2. Clinical Context")]
public class ClinicalController : ControllerBase
{
    private readonly ClinicalService _service;

    public ClinicalController(ClinicalService service) => _service = service;

    /// <summary>
    /// Create a medical record for a patient.
    /// Notice: this context only knows the PatientId — it does NOT load the full Patient object.
    /// That's DDD: aggregates reference each other by ID only.
    /// </summary>
    [HttpPost("medical-records")]
    public async Task<IActionResult> CreateMedicalRecord([FromBody] CreateMedicalRecordRequest request)
    {
        var record = await _service.CreateMedicalRecordAsync(request.PatientId);
        return CreatedAtAction(nameof(GetMedicalRecord), new { id = record.Id }, new
        {
            record.Id,
            record.PatientId,
            Allergies = record.GetAllergies(),
            EncounterCount = record.Encounters.Count
        });
    }

    /// <summary>
    /// Add an allergy to a patient's medical record.
    /// Business rule: prescriptions will check against these allergies.
    /// </summary>
    [HttpPost("medical-records/{id:guid}/allergies")]
    public async Task<IActionResult> AddAllergy(Guid id, [FromBody] AddAllergyRequest request)
    {
        await _service.AddAllergyAsync(id, request.Allergy);
        return Ok(new { Message = $"Allergy '{request.Allergy}' added successfully." });
    }

    /// <summary>
    /// Start a new encounter (doctor visit).
    /// Requires vitals and at least one symptom — this is a domain rule enforced by the aggregate.
    /// </summary>
    [HttpPost("medical-records/{id:guid}/encounters")]
    public async Task<IActionResult> StartEncounter(Guid id, [FromBody] StartEncounterRequest request)
    {
        var encounter = await _service.StartEncounterAsync(id, request);
        return Ok(new
        {
            encounter.Id,
            encounter.DoctorId,
            encounter.Date,
            Vitals = new
            {
                encounter.Vitals.SystolicBP,
                encounter.Vitals.DiastolicBP,
                encounter.Vitals.HeartRate,
                encounter.Vitals.TemperatureCelsius,
                encounter.Vitals.WeightKg,
                encounter.Vitals.IsCritical
            },
            Symptoms = encounter.GetSymptoms()
        });
    }

    /// <summary>
    /// Add a diagnosis to an encounter.
    /// </summary>
    [HttpPost("medical-records/{id:guid}/encounters/{encounterId:guid}/diagnosis")]
    public async Task<IActionResult> AddDiagnosis(Guid id, Guid encounterId, [FromBody] AddDiagnosisRequest request)
    {
        await _service.AddDiagnosisAsync(id, encounterId, request.ICDCode, request.Description, request.Notes);
        return Ok(new { Message = "Diagnosis added." });
    }

    /// <summary>
    /// Add a prescription to an encounter.
    /// Business rule: if the patient has an allergy to this medication, it will be REJECTED.
    /// Try adding allergy "Penicillin" then prescribing "Penicillin" to see it fail!
    /// This publishes a PrescriptionIssued domain event.
    /// </summary>
    [HttpPost("medical-records/{id:guid}/encounters/{encounterId:guid}/prescriptions")]
    public async Task<IActionResult> AddPrescription(Guid id, Guid encounterId, [FromBody] AddPrescriptionRequest request)
    {
        await _service.AddPrescriptionAsync(id, encounterId, request);
        return Ok(new { Message = $"Prescription for '{request.MedicationName}' issued successfully." });
    }

    /// <summary>
    /// Get a medical record with all encounters, prescriptions, and allergies.
    /// Notice: this is the Clinical context's view — NO billing or insurance info here.
    /// </summary>
    [HttpGet("medical-records/{id:guid}")]
    public async Task<IActionResult> GetMedicalRecord(Guid id)
    {
        var record = await _service.GetByIdAsync(id);
        if (record is null) return NotFound();

        return Ok(new
        {
            record.Id,
            record.PatientId,
            Allergies = record.GetAllergies(),
            Encounters = record.Encounters.Select(e => new
            {
                e.Id,
                e.DoctorId,
                e.Date,
                e.Vitals,
                Symptoms = e.GetSymptoms(),
                e.Diagnosis,
                e.Notes,
                Prescriptions = e.Prescriptions.Select(p => new
                {
                    p.Id,
                    p.Medication,
                    p.DurationDays,
                    p.IssuedAt
                })
            })
        });
    }

    /// <summary>
    /// List all medical records.
    /// </summary>
    [HttpGet("medical-records")]
    public async Task<IActionResult> GetAll()
    {
        var records = await _service.GetAllAsync();
        return Ok(records.Select(r => new
        {
            r.Id,
            r.PatientId,
            AllergyCount = r.GetAllergies().Count,
            EncounterCount = r.Encounters.Count
        }));
    }
}

public record CreateMedicalRecordRequest(Guid PatientId);
public record AddAllergyRequest(string Allergy);
public record AddDiagnosisRequest(string ICDCode, string Description, string? Notes);
