using HospitalManagement.Domain.Billing.ValueObjects;
using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Billing.Entities;

/// <summary>
/// Child Entity inside the Invoice aggregate.
/// </summary>
public class LineItem : Entity
{
    public string Description { get; private set; } = null!;
    public string ServiceCode { get; private set; } = null!;
    public int Quantity { get; private set; }
    public Money UnitPrice { get; private set; } = null!;
    public Money Total => UnitPrice.Multiply(Quantity);

    private LineItem() { } // EF Core

    internal LineItem(string description, string serviceCode, int quantity, Money unitPrice)
    {
        Id = Guid.NewGuid();
        Description = description;
        ServiceCode = serviceCode;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }
}
