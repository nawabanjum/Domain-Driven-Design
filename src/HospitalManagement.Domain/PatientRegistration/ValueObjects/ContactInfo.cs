namespace HospitalManagement.Domain.PatientRegistration.ValueObjects;

public record ContactInfo
{
    public string Phone { get; init; } = null!;
    public string Email { get; init; } = string.Empty;

    private ContactInfo() { } // EF Core

    public ContactInfo(string phone, string email)
    {
        if (string.IsNullOrWhiteSpace(phone))
            throw new ArgumentException("Phone is required.");

        Phone = phone.Trim();
        Email = email?.Trim() ?? string.Empty;
    }
}
