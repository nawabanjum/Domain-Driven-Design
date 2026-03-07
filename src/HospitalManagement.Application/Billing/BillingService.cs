using HospitalManagement.Domain.Billing.Entities;
using HospitalManagement.Domain.Billing.ValueObjects;

namespace HospitalManagement.Application.Billing;

public class BillingService
{
    private readonly IInvoiceRepository _repository;

    public BillingService(IInvoiceRepository repository)
    {
        _repository = repository;
    }

    public async Task<Invoice> CreateInvoiceAsync(Guid patientId)
    {
        var invoice = Invoice.Create(patientId);
        await _repository.AddAsync(invoice);
        await _repository.SaveChangesAsync();
        return invoice;
    }

    public async Task AddLineItemAsync(Guid invoiceId, AddLineItemRequest request)
    {
        var invoice = await GetInvoiceOrThrowAsync(invoiceId);
        var unitPrice = new Money(request.UnitPrice, request.Currency);
        invoice.AddLineItem(request.Description, request.ServiceCode, request.Quantity, unitPrice);
        await _repository.SaveChangesAsync();
    }

    public async Task PayInvoiceAsync(Guid invoiceId)
    {
        var invoice = await GetInvoiceOrThrowAsync(invoiceId);
        invoice.MarkAsPaid();
        await _repository.SaveChangesAsync();
    }

    public async Task CancelInvoiceAsync(Guid invoiceId)
    {
        var invoice = await GetInvoiceOrThrowAsync(invoiceId);
        invoice.Cancel();
        await _repository.SaveChangesAsync();
    }

    public async Task<Invoice?> GetByIdAsync(Guid id) => await _repository.GetByIdAsync(id);

    public async Task<List<Invoice>> GetByPatientIdAsync(Guid patientId) =>
        await _repository.GetByPatientIdAsync(patientId);

    public async Task<List<Invoice>> GetAllAsync() => await _repository.GetAllAsync();

    private async Task<Invoice> GetInvoiceOrThrowAsync(Guid id) =>
        await _repository.GetByIdAsync(id)
        ?? throw new InvalidOperationException($"Invoice {id} not found.");
}

public record AddLineItemRequest(
    string Description,
    string ServiceCode,
    int Quantity,
    decimal UnitPrice,
    string Currency = "USD");
