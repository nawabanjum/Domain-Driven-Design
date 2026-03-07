using HospitalManagement.Application.PatientRegistration;
using Microsoft.AspNetCore.Mvc;

namespace HospitalManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("1. Patient Registration Context")]
public class PatientRegistrationController : ControllerBase
{
    private readonly PatientRegistrationService _service;

    public PatientRegistrationController(PatientRegistrationService service) => _service = service;

    /// <summary>
    /// Register a new patient (creates the Patient aggregate root).
    /// This publishes a PatientRegistered domain event.
    /// </summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterPatientRequest request)
    {
        var patient = await _service.RegisterPatientAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = patient.Id }, new
        {
            patient.Id,
            Name = patient.Name.ToString(),
            patient.DateOfBirth,
            patient.Gender,
            Phone = patient.Contact.Phone,
            Email = patient.Contact.Email,
            Address = $"{patient.Address.Street}, {patient.Address.City}",
            EmergencyContact = $"{patient.EmergencyContact.Name} ({patient.EmergencyContact.Relationship})",
            HasInsurance = patient.Insurance is not null,
            patient.RegisteredAt,
            DomainEvents = patient.DomainEvents.Select(e => e.GetType().Name)
        });
    }

    /// <summary>
    /// Get a patient by ID. Notice: this only returns Registration context data
    /// (name, contact, insurance) — NOT medical or billing data.
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var patient = await _service.GetPatientAsync(id);
        if (patient is null) return NotFound();

        return Ok(new
        {
            patient.Id,
            Name = patient.Name.ToString(),
            patient.DateOfBirth,
            patient.Gender,
            Contact = new { patient.Contact.Phone, patient.Contact.Email },
            patient.Address,
            patient.EmergencyContact,
            patient.Insurance,
            patient.RegisteredAt
        });
    }

    /// <summary>
    /// List all registered patients.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var patients = await _service.GetAllPatientsAsync();
        return Ok(patients.Select(p => new
        {
            p.Id,
            Name = p.Name.ToString(),
            p.Gender,
            Phone = p.Contact.Phone,
            p.RegisteredAt
        }));
    }
}
