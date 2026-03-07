# Hospital Management System - Bounded Context Map

## Overview

This document maps the bounded contexts, aggregates, entities, and value objects
for a Hospital Management System using Domain-Driven Design principles.

---

## Context Map (High Level)

```
                        ┌──────────────────┐
                        │   PATIENT        │
            ┌──────────>│   REGISTRATION   │<──────────┐
            │           │                  │           │
            │           └────────┬─────────┘           │
            │                    │                     │
            │              PatientRegistered           │
            │              (event)                     │
            │                    │                     │
    ┌───────┴──────┐    ┌───────▼──────┐    ┌─────────┴────┐
    │              │    │              │    │              │
    │  SCHEDULING  │◄───│   CLINICAL   │───►│  LABORATORY  │
    │              │    │              │    │              │
    └───────┬──────┘    └───────┬──────┘    └──────────────┘
            │                   │
            │            PrescriptionIssued
            │            (event)
            │                   │
    ┌───────┴──────┐    ┌───────▼──────┐    ┌──────────────┐
    │              │    │              │    │              │
    │   STAFF /    │    │   PHARMACY   │    │  INVENTORY   │
    │   HR         │    │              │    │              │
    └──────────────┘    └──────────────┘    └───────┬──────┘
                                                    │
                        ┌──────────────┐            │
                        │              │◄───────────┘
                        │   BILLING    │
                        │              │
                        └──────────────┘
```

---

## Bounded Context 1: PATIENT REGISTRATION

**Purpose:** Manage patient identity, contact info, and insurance details.
**Team:** Front desk / Reception staff.

### Ubiquitous Language
- "Patient" = a person who registers at the hospital
- "Registration" = the act of creating a patient record
- "Guardian" = emergency contact or legal guardian
- "Insurance" = coverage details for billing purposes

### Aggregates, Entities, and Value Objects

```
Aggregate: [Patient] (Aggregate Root)
  ├── PatientId          (Value Object - unique hospital MRN number)
  ├── FullName           (Value Object - firstName + lastName)
  ├── DateOfBirth        (Value Object)
  ├── Gender             (Value Object - enum)
  ├── ContactInfo        (Value Object - phone, email)
  ├── Address            (Value Object - street, city, state, zip)
  ├── EmergencyContact   (Value Object - name, phone, relationship)
  ├── InsuranceInfo      (Value Object - provider, policyNo, expiryDate)
  └── BloodType          (Value Object - enum)

  Business Rules:
  - Patient must have at least one emergency contact
  - Insurance info is optional but validated if provided
  - MRN (Medical Record Number) is auto-generated and unique
```

```csharp
// Aggregate Root
public class Patient
{
    public Guid Id { get; private set; }
    public PatientId MRN { get; private set; }
    public FullName Name { get; private set; }
    public DateOfBirth DOB { get; private set; }
    public Gender Gender { get; private set; }
    public ContactInfo Contact { get; private set; }
    public Address Address { get; private set; }
    public EmergencyContact Emergency { get; private set; }
    public InsuranceInfo? Insurance { get; private set; }

    public static Patient Register(
        FullName name, DateOfBirth dob, Gender gender,
        ContactInfo contact, Address address, EmergencyContact emergency)
    {
        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            MRN = PatientId.Generate(),
            Name = name,
            DOB = dob,
            Gender = gender,
            Contact = contact,
            Address = address,
            Emergency = emergency
        };

        patient.AddDomainEvent(new PatientRegistered(patient.Id, patient.MRN));
        return patient;
    }

    public void UpdateInsurance(InsuranceInfo insurance)
    {
        Insurance = insurance ?? throw new ArgumentNullException(nameof(insurance));
    }

    public void UpdateAddress(Address newAddress)
    {
        Address = newAddress;
    }
}

// Value Objects
public record PatientId(string Value)
{
    public static PatientId Generate() => new($"MRN-{DateTime.Now:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}");
}
public record FullName(string FirstName, string LastName);
public record DateOfBirth(DateTime Value)
{
    public int Age => DateTime.Today.Year - Value.Year;
}
public record ContactInfo(string Phone, string Email);
public record Address(string Street, string City, string State, string ZipCode);
public record EmergencyContact(string Name, string Phone, string Relationship);
public record InsuranceInfo(string Provider, string PolicyNumber, DateTime ExpiryDate)
{
    public bool IsExpired => ExpiryDate < DateTime.Today;
}
```

### Events Published
- `PatientRegistered { PatientId, MRN }` → consumed by Clinical, Billing, Scheduling

---

## Bounded Context 2: CLINICAL (Medical Care)

**Purpose:** Manage patient medical encounters - diagnosis, treatment, medical history.
**Team:** Doctors, Nurses.

### Ubiquitous Language
- "Patient" = a person with medical history, vitals, allergies (NOT billing info)
- "Encounter" = a single visit/interaction between doctor and patient
- "Diagnosis" = identified medical condition
- "Prescription" = medication order from a doctor
- "Vitals" = blood pressure, heart rate, temperature, etc.

### Aggregates, Entities, and Value Objects

```
Aggregate: [MedicalRecord] (Aggregate Root)
  ├── PatientId              (Value Object - reference to Registration context)
  ├── Allergy               (Value Object, collection)
  ├── ChronicCondition      (Value Object, collection)
  └── Encounter             (Entity - each visit)
        ├── EncounterId      (Identity)
        ├── DoctorId         (Value Object - reference to Staff context)
        ├── EncounterDate    (Value Object)
        ├── Vitals           (Value Object - BP, heartRate, temp, weight)
        ├── Symptoms         (Value Object, collection)
        ├── Diagnosis        (Value Object - ICD code + description)
        ├── Notes            (Value Object - doctor's notes)
        └── Prescription     (Entity)
              ├── PrescriptionId  (Identity)
              ├── Medication      (Value Object - name, dosage, frequency)
              ├── Duration        (Value Object - days)
              └── Status          (Value Object - enum: Active, Completed, Cancelled)

  Business Rules:
  - An encounter must have at least one symptom or diagnosis
  - Prescriptions must check against known allergies
  - Only the assigned doctor can modify an encounter
  - Vitals must be within physically possible ranges
```

```csharp
// Aggregate Root
public class MedicalRecord
{
    public Guid Id { get; private set; }
    public Guid PatientId { get; private set; }  // reference by ID only!

    private readonly List<Allergy> _allergies = new();
    public IReadOnlyList<Allergy> Allergies => _allergies;

    private readonly List<Encounter> _encounters = new();
    public IReadOnlyList<Encounter> Encounters => _encounters;

    public Encounter StartEncounter(Guid doctorId, Vitals vitals, List<string> symptoms)
    {
        if (symptoms.Count == 0)
            throw new DomainException("At least one symptom is required");

        var encounter = new Encounter(doctorId, vitals, symptoms);
        _encounters.Add(encounter);
        return encounter;
    }

    public void AddPrescription(Guid encounterId, Medication medication, int durationDays)
    {
        // Business Rule: check allergies!
        if (_allergies.Any(a => a.ConflictsWith(medication)))
            throw new DomainException($"Patient is allergic to {medication.Name}!");

        var encounter = _encounters.Single(e => e.Id == encounterId);
        encounter.AddPrescription(medication, durationDays);

        AddDomainEvent(new PrescriptionIssued(PatientId, medication, durationDays));
    }
}

// Child Entity
public class Encounter
{
    public Guid Id { get; private set; }
    public Guid DoctorId { get; private set; }
    public DateTime Date { get; private set; }
    public Vitals Vitals { get; private set; }

    private readonly List<Prescription> _prescriptions = new();
    public IReadOnlyList<Prescription> Prescriptions => _prescriptions;

    internal void AddPrescription(Medication medication, int durationDays)
    {
        _prescriptions.Add(new Prescription(medication, durationDays));
    }
}

// Value Objects
public record Vitals(int SystolicBP, int DiastolicBP, int HeartRate, decimal TempCelsius, decimal WeightKg)
{
    public bool IsCritical => SystolicBP > 180 || HeartRate > 150 || TempCelsius > 40;
}
public record Medication(string Name, string Dosage, string Frequency);
public record Diagnosis(string ICDCode, string Description);
public record Allergy(string Substance, string Severity)
{
    public bool ConflictsWith(Medication med) =>
        med.Name.Contains(Substance, StringComparison.OrdinalIgnoreCase);
}
```

### Events Published
- `PrescriptionIssued { PatientId, Medication, Duration }` → consumed by Pharmacy
- `PatientDischarged { PatientId, EncounterId }` → consumed by Billing

---

## Bounded Context 3: SCHEDULING

**Purpose:** Manage appointments, doctor availability, room allocation.
**Team:** Scheduling staff, Reception.

### Ubiquitous Language
- "Patient" = just a name and phone number (doesn't know medical history!)
- "Doctor" = available time slots (doesn't know salary!)
- "Appointment" = a booked time between patient and doctor
- "Slot" = an available time window

### Aggregates, Entities, and Value Objects

```
Aggregate: [DoctorSchedule] (Aggregate Root)
  ├── DoctorId              (Value Object - reference to Staff context)
  ├── DoctorName            (Value Object)
  ├── Department            (Value Object)
  ├── WorkingHours          (Value Object - startTime, endTime, daysOfWeek)
  └── Slot                  (Entity)
        ├── SlotId           (Identity)
        ├── TimeRange        (Value Object - start + end)
        ├── Status           (Value Object - Available, Booked, Blocked)
        └── BookedPatientId  (Value Object - nullable)

Aggregate: [Appointment] (Aggregate Root)
  ├── AppointmentId         (Identity)
  ├── PatientId             (Value Object - reference)
  ├── PatientName           (Value Object - denormalized for display)
  ├── DoctorId              (Value Object - reference)
  ├── TimeRange             (Value Object)
  ├── Reason                (Value Object)
  ├── Status                (Value Object - Scheduled, CheckedIn, Completed, Cancelled, NoShow)
  └── CancellationReason    (Value Object - nullable)

  Business Rules:
  - Cannot double-book a doctor for the same time slot
  - Appointments can only be cancelled 2+ hours in advance
  - A doctor cannot have more than 20 appointments per day
  - Appointment duration depends on type (15min checkup, 30min consultation, 60min procedure)
```

```csharp
public class DoctorSchedule
{
    public Guid Id { get; private set; }
    public Guid DoctorId { get; private set; }

    private readonly List<Slot> _slots = new();
    public IReadOnlyList<Slot> Slots => _slots;

    public Slot BookSlot(TimeRange time, Guid patientId)
    {
        var overlapping = _slots.Where(s => s.TimeRange.OverlapsWith(time));
        if (overlapping.Any(s => s.Status == SlotStatus.Booked))
            throw new DomainException("Doctor is already booked for this time");

        var slot = new Slot(time, patientId);
        _slots.Add(slot);
        return slot;
    }
}

// Value Objects
public record TimeRange(DateTime Start, DateTime End)
{
    public TimeSpan Duration => End - Start;
    public bool OverlapsWith(TimeRange other) => Start < other.End && End > other.Start;
}
```

### Events Published
- `AppointmentScheduled { PatientId, DoctorId, Time }` → consumed by Clinical
- `AppointmentCancelled { AppointmentId, Reason }` → consumed by Billing (cancellation fee?)

---

## Bounded Context 4: BILLING

**Purpose:** Manage invoices, payments, insurance claims.
**Team:** Billing / Finance department.

### Ubiquitous Language
- "Patient" = an account with balance and payment history (NOT medical data!)
- "Encounter" = a billable event with line items (NOT diagnosis!)
- "Claim" = insurance claim submission
- "Invoice" = itemized bill for services rendered

### Aggregates, Entities, and Value Objects

```
Aggregate: [PatientAccount] (Aggregate Root)
  ├── PatientId              (Value Object - reference to Registration)
  ├── AccountNumber          (Value Object)
  ├── Balance                (Value Object - Money)
  └── InsuranceInfo          (Value Object - copied from Registration context)

Aggregate: [Invoice] (Aggregate Root)
  ├── InvoiceId              (Identity)
  ├── PatientAccountId       (Value Object - reference by ID)
  ├── InvoiceDate            (Value Object)
  ├── DueDate                (Value Object)
  ├── Status                 (Value Object - Pending, Paid, Overdue, InsuranceClaimed)
  ├── LineItem               (Entity)
  │     ├── LineItemId        (Identity)
  │     ├── Description       (Value Object - "Consultation", "Blood Test", etc.)
  │     ├── ServiceCode       (Value Object)
  │     ├── Quantity          (Value Object)
  │     └── UnitPrice         (Value Object - Money)
  ├── Discount               (Value Object - nullable)
  ├── Tax                    (Value Object - Money)
  └── TotalAmount            (Value Object - Money)

Aggregate: [InsuranceClaim] (Aggregate Root)
  ├── ClaimId                (Identity)
  ├── InvoiceId              (Value Object - reference)
  ├── InsuranceProvider      (Value Object)
  ├── PolicyNumber           (Value Object)
  ├── ClaimedAmount          (Value Object - Money)
  ├── ApprovedAmount         (Value Object - Money, nullable)
  ├── Status                 (Value Object - Submitted, Approved, Rejected, PartiallyApproved)
  └── SubmissionDate         (Value Object)

  Business Rules:
  - Invoice total must equal sum of line items + tax - discount
  - Insurance claims cannot exceed invoice total
  - Overdue invoices generate automatic reminders after 30 days
  - Payment cannot exceed outstanding balance
```

```csharp
public class Invoice
{
    public Guid Id { get; private set; }
    public Guid PatientAccountId { get; private set; }

    private readonly List<LineItem> _lineItems = new();
    public IReadOnlyList<LineItem> LineItems => _lineItems;

    public Money TotalAmount { get; private set; }
    public InvoiceStatus Status { get; private set; }

    public void AddLineItem(string description, string serviceCode, int qty, Money unitPrice)
    {
        if (Status != InvoiceStatus.Pending)
            throw new DomainException("Cannot modify a finalized invoice");

        _lineItems.Add(new LineItem(description, serviceCode, qty, unitPrice));
        RecalculateTotal();
    }

    public void MarkAsPaid(Money amount)
    {
        if (amount != TotalAmount)
            throw new DomainException("Payment amount must match invoice total");
        Status = InvoiceStatus.Paid;
        AddDomainEvent(new InvoicePaid(Id, PatientAccountId, amount));
    }

    private void RecalculateTotal()
    {
        TotalAmount = _lineItems
            .Select(li => li.UnitPrice.Multiply(li.Quantity))
            .Aggregate((a, b) => a.Add(b));
    }
}

public record Money(decimal Amount, string Currency)
{
    public Money Add(Money other) => new(Amount + other.Amount, Currency);
    public Money Multiply(int factor) => new(Amount * factor, Currency);
}
```

---

## Bounded Context 5: PHARMACY

**Purpose:** Manage medication dispensing, stock, and prescription fulfillment.
**Team:** Pharmacists.

### Ubiquitous Language
- "Patient" = someone who picks up medication (just name + prescription list)
- "Prescription" = a medication order to be fulfilled (NOT the diagnosis reason)
- "Dispensation" = the act of giving medication to a patient
- "Drug" = a medication with stock level and interactions

### Aggregates, Entities, and Value Objects

```
Aggregate: [Prescription] (Aggregate Root)
  ├── PrescriptionId         (Identity)
  ├── PatientId              (Value Object - reference)
  ├── DoctorId               (Value Object - reference)
  ├── IssuedDate             (Value Object)
  ├── Status                 (Value Object - Pending, Dispensed, Cancelled, Expired)
  └── PrescriptionLine       (Entity)
        ├── DrugCode          (Value Object)
        ├── DrugName          (Value Object)
        ├── Dosage            (Value Object - "500mg")
        ├── Frequency         (Value Object - "twice daily")
        ├── Duration          (Value Object - days)
        └── Quantity          (Value Object - total units to dispense)

Aggregate: [DrugInventory] (Aggregate Root)
  ├── DrugCode               (Value Object - unique identifier)
  ├── DrugName               (Value Object)
  ├── StockLevel             (Value Object - current quantity)
  ├── ReorderLevel           (Value Object - minimum before reorder)
  ├── UnitPrice              (Value Object - Money)
  └── DrugInteraction        (Value Object, collection - list of conflicting drugs)

  Business Rules:
  - Cannot dispense more than available stock
  - Must check drug-drug interactions before dispensing
  - Prescriptions expire after 30 days if not picked up
  - Low stock triggers automatic reorder alert
```

---

## Bounded Context 6: LABORATORY

**Purpose:** Manage lab test orders, sample collection, and results.
**Team:** Lab technicians.

### Ubiquitous Language
- "Patient" = a sample source with a barcode ID (NOT medical history)
- "Order" = a set of tests requested (NOT a purchase order)
- "Sample" = collected biological material (blood, urine, etc.)
- "Result" = test output with reference ranges

### Aggregates, Entities, and Value Objects

```
Aggregate: [LabOrder] (Aggregate Root)
  ├── LabOrderId             (Identity)
  ├── PatientId              (Value Object - reference)
  ├── OrderingDoctorId       (Value Object - reference)
  ├── OrderDate              (Value Object)
  ├── Priority               (Value Object - Routine, Urgent, STAT)
  ├── Status                 (Value Object - Ordered, SampleCollected, InProgress, Completed)
  └── TestRequest            (Entity)
        ├── TestCode          (Value Object - "CBC", "LFT", "HbA1c")
        ├── TestName          (Value Object)
        ├── Sample            (Value Object - sampleType, barcodeId)
        ├── Result            (Value Object - nullable until completed)
        │     ├── Value        (decimal)
        │     ├── Unit         (string - "mg/dL", "mmol/L")
        │     ├── ReferenceRange (Value Object - min, max)
        │     └── IsAbnormal   (bool)
        └── Status            (Value Object - Pending, Processing, Completed)

  Business Rules:
  - STAT orders must be processed within 1 hour
  - Results outside reference range are flagged as abnormal
  - All results must be verified by a senior technician before release
  - Sample barcode must be unique
```

---

## Bounded Context 7: STAFF / HR

**Purpose:** Manage employees, roles, departments, payroll.
**Team:** HR department.

### Ubiquitous Language
- "Doctor" = an employee with salary, leave balance, qualifications (NOT available time slots)
- "Staff" = any hospital employee
- "Department" = an organizational unit (NOT a medical specialty)
- "Shift" = a work period assignment

### Aggregates, Entities, and Value Objects

```
Aggregate: [StaffMember] (Aggregate Root)
  ├── StaffId                (Identity)
  ├── EmployeeNumber         (Value Object)
  ├── FullName               (Value Object)
  ├── Role                   (Value Object - Doctor, Nurse, Technician, Admin)
  ├── Department             (Value Object)
  ├── Qualification          (Value Object, collection - degree, institution, year)
  ├── Salary                 (Value Object - Money)
  ├── JoiningDate            (Value Object)
  ├── ContactInfo            (Value Object)
  └── LeaveBalance           (Value Object - annual, sick, casual)

  Business Rules:
  - Doctors must have valid medical license
  - Cannot delete staff with active patient assignments
  - Leave cannot exceed available balance
```

---

## Bounded Context 8: INVENTORY (Medical Supplies)

**Purpose:** Manage medical equipment, supplies, and procurement.
**Team:** Procurement / Warehouse staff.

### Aggregates, Entities, and Value Objects

```
Aggregate: [SupplyItem] (Aggregate Root)
  ├── ItemId                 (Identity)
  ├── ItemCode               (Value Object)
  ├── Name                   (Value Object)
  ├── Category               (Value Object - Surgical, Consumable, Equipment)
  ├── StockLevel             (Value Object)
  ├── ReorderLevel           (Value Object)
  ├── UnitCost               (Value Object - Money)
  └── ExpiryDate             (Value Object - nullable, for consumables)

Aggregate: [PurchaseOrder] (Aggregate Root)
  ├── PONumber               (Value Object)
  ├── Supplier               (Value Object)
  ├── OrderDate              (Value Object)
  ├── Status                 (Value Object - Draft, Submitted, Delivered)
  └── POLineItem             (Entity)
        ├── ItemId            (Value Object - reference)
        ├── Quantity          (Value Object)
        └── UnitCost          (Value Object - Money)

  Business Rules:
  - Expired items must be removed from available stock
  - Auto-generate PO when stock drops below reorder level
```

---

## Context Communication Map (Events)

```
PATIENT REGISTRATION
  │
  ├──PatientRegistered──────────►  CLINICAL (creates MedicalRecord)
  ├──PatientRegistered──────────►  BILLING (creates PatientAccount)
  └──PatientRegistered──────────►  SCHEDULING (allows booking)

CLINICAL
  ├──PrescriptionIssued─────────►  PHARMACY (creates Prescription)
  ├──LabTestOrdered─────────────►  LABORATORY (creates LabOrder)
  ├──PatientDischarged──────────►  BILLING (finalizes Invoice)
  └──PatientAdmitted────────────►  INVENTORY (reserves supplies)

SCHEDULING
  ├──AppointmentScheduled───────►  CLINICAL (prepares for encounter)
  └──AppointmentCancelled───────►  BILLING (cancellation fee)

LABORATORY
  └──LabResultsReady────────────►  CLINICAL (attaches to encounter)

PHARMACY
  ├──MedicationDispensed────────►  BILLING (adds line item to invoice)
  └──StockLow───────────────────►  INVENTORY (triggers reorder)

BILLING
  └──InvoicePaid────────────────►  PATIENT REGISTRATION (updates status)

INVENTORY
  └──SupplyDelivered────────────►  PHARMACY (restocks drug inventory)
```

---

## Anti-Corruption Layer Examples

When contexts talk, they TRANSLATE concepts:

```
CLINICAL says:                    BILLING hears:
─────────────────                 ───────────────
"PatientDischarged                "Create invoice for
 with 3 encounters,      ──►      PatientAccount #456
 2 prescriptions,                  with line items:
 1 lab test"                       - 3x Consultation ($200)
                                   - 2x Prescription ($50)
                                   - 1x Lab Test ($150)"

Clinical speaks MEDICAL           Billing speaks FINANCIAL
language                           language

The TRANSLATOR (Anti-Corruption Layer) sits between them
and converts one language to the other.
```

---

## Key Design Decisions & Rationale

### Why "Patient" exists in multiple contexts?
Each context only knows what it NEEDS. The Clinical context doesn't need billing
info. The Billing context doesn't need allergies. Keeping them separate means:
- Teams can work independently
- Changes in one context don't break another
- Each model stays small and focused

### Why reference by ID, not by object?
Order.DoctorId (Guid) instead of Order.Doctor (object) because:
- Each aggregate is loaded independently
- Avoids loading the entire object graph
- Keeps aggregate boundaries clean
- One transaction per aggregate

### Why Domain Events for communication?
- Loose coupling: Pharmacy doesn't depend on Clinical code
- Eventual consistency: Lab results arrive when ready, not blocking the doctor
- Scalability: Each context can be a separate microservice later
