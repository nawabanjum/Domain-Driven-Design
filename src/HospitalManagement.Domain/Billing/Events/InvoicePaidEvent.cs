using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Billing.Events;

public class InvoicePaidEvent : DomainEvent
{
    public Guid InvoiceId { get; }
    public Guid PatientId { get; }
    public decimal AmountPaid { get; }

    public InvoicePaidEvent(Guid invoiceId, Guid patientId, decimal amountPaid)
    {
        InvoiceId = invoiceId;
        PatientId = patientId;
        AmountPaid = amountPaid;
    }
}
