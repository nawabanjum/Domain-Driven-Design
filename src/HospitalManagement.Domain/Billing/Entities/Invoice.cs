using HospitalManagement.Domain.Billing.Events;
using HospitalManagement.Domain.Billing.ValueObjects;
using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Billing.Entities;

/// <summary>
/// Aggregate Root for the Billing bounded context.
/// In this context, "Patient" is just an ID with an account balance.
/// It does NOT know about diagnosis, allergies, or medical history.
/// </summary>
public class Invoice : AggregateRoot
{
    public Guid PatientId { get; private set; }  // Reference by ID only!
    public DateTime InvoiceDate { get; private set; }
    public DateTime DueDate { get; private set; }
    public InvoiceStatus Status { get; private set; }

    public List<LineItem> LineItems { get; private set; } = [];

    public Money TotalAmount { get; private set; } = Money.Zero();

    private Invoice() { } // EF Core

    public static Invoice Create(Guid patientId)
    {
        return new Invoice
        {
            Id = Guid.NewGuid(),
            PatientId = patientId,
            InvoiceDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(30),
            Status = InvoiceStatus.Pending
        };
    }

    public void AddLineItem(string description, string serviceCode, int quantity, Money unitPrice)
    {
        if (Status != InvoiceStatus.Pending)
            throw new InvalidOperationException("Cannot modify a finalized invoice.");

        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive.");

        LineItems.Add(new LineItem(description, serviceCode, quantity, unitPrice));
        RecalculateTotal();
    }

    public void MarkAsPaid()
    {
        if (Status == InvoiceStatus.Paid)
            throw new InvalidOperationException("Invoice is already paid.");

        if (LineItems.Count == 0)
            throw new InvalidOperationException("Cannot pay an invoice with no line items.");

        Status = InvoiceStatus.Paid;

        AddDomainEvent(new InvoicePaidEvent(Id, PatientId, TotalAmount.Amount));
    }

    public void Cancel()
    {
        if (Status == InvoiceStatus.Paid)
            throw new InvalidOperationException("Cannot cancel a paid invoice.");

        Status = InvoiceStatus.Cancelled;
    }

    private void RecalculateTotal()
    {
        TotalAmount = LineItems
            .Select(li => li.Total)
            .Aggregate(Money.Zero(), (sum, next) => sum.Add(next));
    }
}

public enum InvoiceStatus
{
    Pending,
    Paid,
    Overdue,
    Cancelled
}
