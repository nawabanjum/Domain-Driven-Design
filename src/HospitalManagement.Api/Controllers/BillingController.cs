using HospitalManagement.Application.Billing;
using Microsoft.AspNetCore.Mvc;

namespace HospitalManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("3. Billing Context")]
public class BillingController : ControllerBase
{
    private readonly BillingService _service;

    public BillingController(BillingService service) => _service = service;

    /// <summary>
    /// Create an invoice for a patient.
    /// Notice: Billing only knows the PatientId — it doesn't know diagnosis or allergies.
    /// Each bounded context has its own view of "Patient".
    /// </summary>
    [HttpPost("invoices")]
    public async Task<IActionResult> CreateInvoice([FromBody] CreateInvoiceRequest request)
    {
        var invoice = await _service.CreateInvoiceAsync(request.PatientId);
        return CreatedAtAction(nameof(GetInvoice), new { id = invoice.Id }, new
        {
            invoice.Id,
            invoice.PatientId,
            invoice.InvoiceDate,
            invoice.DueDate,
            Status = invoice.Status.ToString(),
            TotalAmount = invoice.TotalAmount.ToString()
        });
    }

    /// <summary>
    /// Add a line item to an invoice.
    /// Business rule: cannot add items to a non-pending invoice (enforced by aggregate root).
    /// </summary>
    [HttpPost("invoices/{id:guid}/line-items")]
    public async Task<IActionResult> AddLineItem(Guid id, [FromBody] AddLineItemRequest request)
    {
        await _service.AddLineItemAsync(id, request);
        return Ok(new { Message = $"Line item '{request.Description}' added." });
    }

    /// <summary>
    /// Pay an invoice. Changes status to Paid.
    /// Business rule: cannot pay an empty invoice or one that's already paid.
    /// This publishes an InvoicePaid domain event.
    /// </summary>
    [HttpPost("invoices/{id:guid}/pay")]
    public async Task<IActionResult> PayInvoice(Guid id)
    {
        await _service.PayInvoiceAsync(id);
        return Ok(new { Message = "Invoice paid successfully." });
    }

    /// <summary>
    /// Cancel an invoice.
    /// Business rule: cannot cancel a paid invoice (enforced by aggregate root).
    /// </summary>
    [HttpPost("invoices/{id:guid}/cancel")]
    public async Task<IActionResult> CancelInvoice(Guid id)
    {
        await _service.CancelInvoiceAsync(id);
        return Ok(new { Message = "Invoice cancelled." });
    }

    /// <summary>
    /// Get invoice details with all line items and total.
    /// </summary>
    [HttpGet("invoices/{id:guid}")]
    public async Task<IActionResult> GetInvoice(Guid id)
    {
        var invoice = await _service.GetByIdAsync(id);
        if (invoice is null) return NotFound();

        return Ok(new
        {
            invoice.Id,
            invoice.PatientId,
            invoice.InvoiceDate,
            invoice.DueDate,
            Status = invoice.Status.ToString(),
            LineItems = invoice.LineItems.Select(li => new
            {
                li.Id,
                li.Description,
                li.ServiceCode,
                li.Quantity,
                UnitPrice = li.UnitPrice.ToString(),
                Total = li.Total.ToString()
            }),
            TotalAmount = invoice.TotalAmount.ToString()
        });
    }

    /// <summary>
    /// Get all invoices for a patient.
    /// </summary>
    [HttpGet("invoices/patient/{patientId:guid}")]
    public async Task<IActionResult> GetByPatient(Guid patientId)
    {
        var invoices = await _service.GetByPatientIdAsync(patientId);
        return Ok(invoices.Select(i => new
        {
            i.Id,
            i.PatientId,
            Status = i.Status.ToString(),
            TotalAmount = i.TotalAmount.ToString()
        }));
    }

    /// <summary>
    /// List all invoices.
    /// </summary>
    [HttpGet("invoices")]
    public async Task<IActionResult> GetAll()
    {
        var invoices = await _service.GetAllAsync();
        return Ok(invoices.Select(i => new
        {
            i.Id,
            i.PatientId,
            Status = i.Status.ToString(),
            TotalAmount = i.TotalAmount.ToString(),
            i.InvoiceDate
        }));
    }
}

public record CreateInvoiceRequest(Guid PatientId);
