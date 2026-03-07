namespace HospitalManagement.Domain.Clinical.ValueObjects;

public record Vitals
{
    public int SystolicBP { get; init; }
    public int DiastolicBP { get; init; }
    public int HeartRate { get; init; }
    public decimal TemperatureCelsius { get; init; }
    public decimal WeightKg { get; init; }

    private Vitals() { } // EF Core

    public Vitals(int systolicBP, int diastolicBP, int heartRate, decimal temperatureCelsius, decimal weightKg)
    {
        if (systolicBP <= 0 || diastolicBP <= 0)
            throw new ArgumentException("Blood pressure must be positive.");
        if (heartRate <= 0)
            throw new ArgumentException("Heart rate must be positive.");

        SystolicBP = systolicBP;
        DiastolicBP = diastolicBP;
        HeartRate = heartRate;
        TemperatureCelsius = temperatureCelsius;
        WeightKg = weightKg;
    }

    public bool IsCritical => SystolicBP > 180 || HeartRate > 150 || TemperatureCelsius > 40;
}
