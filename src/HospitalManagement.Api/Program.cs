using HospitalManagement.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add controllers
builder.Services.AddControllers();

// Add Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "Hospital Management API - DDD Demo",
        Version = "v1",
        Description = """
            Demonstrates Domain-Driven Design with 3 Bounded Contexts:

            1. **Patient Registration** — manages patient identity, contact, insurance
            2. **Clinical** — manages medical records, encounters, prescriptions, allergies
            3. **Billing** — manages invoices, line items, payments

            Each context has its own Aggregate Root, Entities, and Value Objects.
            They reference each other by ID only (never by object reference).

            **Try this flow:**
            1. Register a patient (Registration context)
            2. Create a medical record using the patient ID (Clinical context)
            3. Add an allergy (e.g., "Penicillin")
            4. Start an encounter with vitals and symptoms
            5. Try prescribing "Penicillin" — it will be rejected! (domain rule)
            6. Prescribe a different medication
            7. Create an invoice using the patient ID (Billing context)
            8. Add line items and pay the invoice
            """
    });
});

// Add Infrastructure (DbContext, Repositories, Application Services)
builder.Services.AddInfrastructure();

var app = builder.Build();

// Always enable Swagger for this demo
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Hospital DDD API v1");
    options.RoutePrefix = string.Empty; // Swagger at root URL
});

// Global error handler — returns domain exceptions as JSON
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exception = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = exception is InvalidOperationException or ArgumentException ? 400 : 500;
        await context.Response.WriteAsJsonAsync(new { error = exception?.Message });
    });
});

app.MapControllers();

app.Run();
