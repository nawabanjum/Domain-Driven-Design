namespace HospitalManagement.Domain.PatientRegistration.ValueObjects;

public record InsuranceInfo(string Provider, string PolicyNumber, DateTime ExpiryDate)
{
    public bool IsExpired => ExpiryDate < DateTime.Today;
}
