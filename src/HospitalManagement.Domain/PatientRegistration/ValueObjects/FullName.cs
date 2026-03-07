namespace HospitalManagement.Domain.PatientRegistration.ValueObjects;

public record FullName
{
    public string FirstName { get; init; } = null!;
    public string LastName { get; init; } = null!;

    private FullName() { } // EF Core

    public FullName(string firstName, string lastName)
    {
        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("First name is required.");
        if (string.IsNullOrWhiteSpace(lastName))
            throw new ArgumentException("Last name is required.");

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
    }

    public override string ToString() => $"{FirstName} {LastName}";
}
