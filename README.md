# Domain-Driven Design — Hospital Management System

> **Day 12** of the 30-Day Solution Architect Roadmap
> **Topic:** Bounded Contexts, Aggregates, Entities, Value Objects & .NET 10.0

## Overview

This project demonstrates **Domain-Driven Design (DDD)** through a Hospital Management System with three independent bounded contexts. A single Web API exposes endpoints for each context, showcasing how the same business concept ("Patient") has completely different meanings and models depending on the context.

- **Patient Registration Context** — Identity, contact info, insurance
- **Clinical Context** — Medical records, encounters, allergies, prescriptions
- **Billing Context** — Invoices, line items, payments

Each context has its own **Aggregate Root**, **Entities**, **Value Objects**, and **Domain Events**. Contexts reference each other **by ID only** (never by object reference), enforcing true DDD boundaries.

When a patient registers, their data lives in the Registration context. The Clinical context creates a separate MedicalRecord referencing only the PatientId. The Billing context creates invoices referencing the same PatientId — but none of them share models or data structures.

---

## Architecture

### Bounded Context Map

```
┌─── Registration Context ───┐   ┌──── Clinical Context ─────────────────────┐
│                             │   │                                           │
│  [Patient] (Aggregate Root) │   │  [MedicalRecord] (Aggregate Root)         │
│    ├── FullName       (VO)  │   │    ├── PatientId (reference by ID only)   │
│    ├── ContactInfo    (VO)  │   │    ├── Allergies                          │
│    ├── Address        (VO)  │   │    └── Encounter (Child Entity)           │
│    ├── EmergencyContact(VO) │   │          ├── Vitals        (VO)           │
│    └── InsuranceInfo  (VO)  │   │          ├── Diagnosis     (VO)           │
│                             │   │          ├── Medication    (VO)           │
│  Events:                    │   │          └── Prescription (Child Entity)  │
│  · PatientRegisteredEvent   │   │                                           │
│                             │   │  Events:                                  │
└─────────────┬───────────────┘   │  · PrescriptionIssuedEvent               │
              │                   │                                           │
              │ PatientId (Guid)  └──────────────────────┬────────────────────┘
              │                                          │
              │                                          │ PatientId (Guid)
              │                                          │
┌─────────────▼──────────────────────────────────────────▼────────────────────┐
│                         Billing Context                                     │
│                                                                             │
│  [Invoice] (Aggregate Root)                                                 │
│    ├── PatientId (reference by ID only)                                     │
│    ├── LineItem (Child Entity)                                              │
│    │     └── UnitPrice (VO: Money)                                          │
│    ├── TotalAmount (VO: Money)                                              │
│    └── Status (Pending → Paid / Cancelled)                                  │
│                                                                             │
│  Events:                                                                    │
│  · InvoicePaidEvent                                                         │
└─────────────────────────────────────────────────────────────────────────────┘
```

### API Request Flow

```
POST /api/PatientRegistration/register
        |
        v
   [Registration Context]
   Creates Patient aggregate
   Publishes: PatientRegisteredEvent
        |
        | PatientId
        v
POST /api/Clinical/medical-records         POST /api/Billing/invoices
        |                                          |
        v                                          v
   [Clinical Context]                        [Billing Context]
   Creates MedicalRecord aggregate           Creates Invoice aggregate
        |                                          |
        v                                          v
   Add Allergies                             Add LineItems
   Start Encounters (Vitals + Symptoms)      (Consultation, Medication...)
   Add Diagnosis                                   |
   Add Prescriptions                               v
        |                                    Pay Invoice
        v                                    Publishes: InvoicePaidEvent
   Allergy check → blocks conflicting
   prescriptions (Domain Rule!)
   Publishes: PrescriptionIssuedEvent
```

---

## Projects

| Project | Type | Responsibility |
|---|---|---|
| `HospitalManagement.Domain` | Class Library | Core domain: Aggregates, Entities, Value Objects, Domain Events (ZERO dependencies) |
| `HospitalManagement.Application` | Class Library | Application services, repository interfaces, request DTOs |
| `HospitalManagement.Infrastructure` | Class Library | In-memory repository implementations, dependency injection |
| `HospitalManagement.Api` | Web API | Controllers for each bounded context, Swagger UI |

### Dependency Rule

```
         Api (Controllers, Swagger)
          |              |
          v              v
    Application    Infrastructure
    (Services,     (Repositories)
     Interfaces)        |
          \            /
           v          v
            Domain
         (Entities, Value Objects,
          Aggregates, Events)

Domain has ZERO external dependencies.
Everything depends inward toward Domain.
```

---

## API Endpoints

### Patient Registration Context

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/PatientRegistration/register` | Register a new patient (creates Patient aggregate) |
| GET | `/api/PatientRegistration/{id}` | Get patient by ID |
| GET | `/api/PatientRegistration` | List all patients |

### Clinical Context

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/Clinical/medical-records` | Create medical record for a patient |
| POST | `/api/Clinical/medical-records/{id}/allergies` | Add allergy to medical record |
| POST | `/api/Clinical/medical-records/{id}/encounters` | Start a new encounter (doctor visit) |
| POST | `/api/Clinical/medical-records/{id}/encounters/{encounterId}/diagnosis` | Add diagnosis to encounter |
| POST | `/api/Clinical/medical-records/{id}/encounters/{encounterId}/prescriptions` | Add prescription (checks allergies!) |
| GET | `/api/Clinical/medical-records/{id}` | Get full medical record with encounters |
| GET | `/api/Clinical/medical-records` | List all medical records |

### Billing Context

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/Billing/invoices` | Create invoice for a patient |
| POST | `/api/Billing/invoices/{id}/line-items` | Add billable line item |
| POST | `/api/Billing/invoices/{id}/pay` | Pay invoice |
| POST | `/api/Billing/invoices/{id}/cancel` | Cancel invoice |
| GET | `/api/Billing/invoices/{id}` | Get invoice with line items |
| GET | `/api/Billing/invoices/patient/{patientId}` | Get invoices by patient |
| GET | `/api/Billing/invoices` | List all invoices |

---

## Tech Stack

- **.NET 10.0** — Web API with Controllers
- **Swagger / OpenAPI** (Swashbuckle) — Interactive API documentation and testing
- **In-Memory Storage** (ConcurrentDictionary) — Singleton repositories for demo purposes
- **No external database required** — focus is on DDD patterns, not persistence

---

## Getting Started

### Prerequisites

- .NET 10.0 SDK (or .NET 9.0+)

### Create the Solution

```bash
# Create solution
dotnet new sln -n HospitalManagement

# Create projects
mkdir src
dotnet new webapi -n HospitalManagement.Api -o src/HospitalManagement.Api --no-openapi
dotnet new classlib -n HospitalManagement.Domain -o src/HospitalManagement.Domain
dotnet new classlib -n HospitalManagement.Application -o src/HospitalManagement.Application
dotnet new classlib -n HospitalManagement.Infrastructure -o src/HospitalManagement.Infrastructure

# Add to solution
dotnet sln add src/HospitalManagement.Api
dotnet sln add src/HospitalManagement.Domain
dotnet sln add src/HospitalManagement.Application
dotnet sln add src/HospitalManagement.Infrastructure

# Add project references (DDD dependency rule)
dotnet add src/HospitalManagement.Application reference src/HospitalManagement.Domain
dotnet add src/HospitalManagement.Infrastructure reference src/HospitalManagement.Domain
dotnet add src/HospitalManagement.Infrastructure reference src/HospitalManagement.Application
dotnet add src/HospitalManagement.Api reference src/HospitalManagement.Application
dotnet add src/HospitalManagement.Api reference src/HospitalManagement.Infrastructure

# Add Swagger package
dotnet add src/HospitalManagement.Api package Swashbuckle.AspNetCore
```

### Run the Solution

```bash
cd src/HospitalManagement.Api
dotnet run
```

Open **http://localhost:5051** in your browser for Swagger UI.

---

## Testing the DDD Flow

### Step 1: Register a Patient (Registration Context)

```bash
curl -X POST http://localhost:5051/api/PatientRegistration/register \
  -H "Content-Type: application/json" \
  -d '{
    "firstName": "Ahmed",
    "lastName": "Khan",
    "dateOfBirth": "1990-05-15",
    "gender": "Male",
    "phone": "+92-300-1234567",
    "email": "ahmed@example.com",
    "street": "123 Main Street",
    "city": "Lahore",
    "state": "Punjab",
    "zipCode": "54000",
    "emergencyName": "Sara Khan",
    "emergencyPhone": "+92-301-7654321",
    "emergencyRelationship": "Wife"
  }'
```

**Response:** Returns Patient with `id` — save this as `{patientId}`.

### Step 2: Create Medical Record (Clinical Context)

```bash
curl -X POST http://localhost:5051/api/Clinical/medical-records \
  -H "Content-Type: application/json" \
  -d '{ "patientId": "{patientId}" }'
```

> Notice: Clinical context only receives the PatientId — it does NOT know about name, address, or insurance. That data belongs to the Registration context.

**Response:** Returns MedicalRecord with `id` — save this as `{recordId}`.

### Step 3: Add Allergy

```bash
curl -X POST http://localhost:5051/api/Clinical/medical-records/{recordId}/allergies \
  -H "Content-Type: application/json" \
  -d '{ "allergy": "Penicillin" }'
```

### Step 4: Start Encounter (Doctor Visit)

```bash
curl -X POST http://localhost:5051/api/Clinical/medical-records/{recordId}/encounters \
  -H "Content-Type: application/json" \
  -d '{
    "doctorId": "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
    "systolicBP": 120,
    "diastolicBP": 80,
    "heartRate": 72,
    "temperatureCelsius": 37.2,
    "weightKg": 75,
    "symptoms": ["Headache", "Fever", "Cough"]
  }'
```

**Response:** Returns Encounter with `id`, vitals (including `isCritical: false`), and symptoms — save as `{encounterId}`.

### Step 5: Try Prescribing Penicillin (WILL FAIL!)

```bash
curl -X POST http://localhost:5051/api/Clinical/medical-records/{recordId}/encounters/{encounterId}/prescriptions \
  -H "Content-Type: application/json" \
  -d '{
    "medicationName": "Penicillin",
    "dosage": "500mg",
    "frequency": "3 times daily",
    "durationDays": 7
  }'
```

**Expected Response:** `400 Bad Request`
```json
{ "error": "Cannot prescribe Penicillin — patient has a known allergy!" }
```

> This is a **domain rule enforced by the Aggregate Root** (MedicalRecord). The aggregate checks allergies before allowing any prescription.

### Step 6: Prescribe Paracetamol (WILL SUCCEED)

```bash
curl -X POST http://localhost:5051/api/Clinical/medical-records/{recordId}/encounters/{encounterId}/prescriptions \
  -H "Content-Type: application/json" \
  -d '{
    "medicationName": "Paracetamol",
    "dosage": "500mg",
    "frequency": "twice daily",
    "durationDays": 5
  }'
```

### Step 7: View Full Medical Record

```bash
curl http://localhost:5051/api/Clinical/medical-records/{recordId}
```

Returns allergies, encounters, vitals, diagnosis, and prescriptions — all nested under the MedicalRecord aggregate.

### Step 8: Create Invoice (Billing Context)

```bash
curl -X POST http://localhost:5051/api/Billing/invoices \
  -H "Content-Type: application/json" \
  -d '{ "patientId": "{patientId}" }'
```

> Notice: Billing context only knows PatientId — it does NOT know about diagnosis, allergies, or prescriptions. That data belongs to the Clinical context.

**Response:** Returns Invoice with `id` — save as `{invoiceId}`.

### Step 9: Add Line Items

```bash
curl -X POST http://localhost:5051/api/Billing/invoices/{invoiceId}/line-items \
  -H "Content-Type: application/json" \
  -d '{
    "description": "Doctor Consultation",
    "serviceCode": "CONSULT-001",
    "quantity": 1,
    "unitPrice": 200,
    "currency": "USD"
  }'

curl -X POST http://localhost:5051/api/Billing/invoices/{invoiceId}/line-items \
  -H "Content-Type: application/json" \
  -d '{
    "description": "Paracetamol 500mg x 10",
    "serviceCode": "MED-002",
    "quantity": 1,
    "unitPrice": 15,
    "currency": "USD"
  }'
```

### Step 10: Pay Invoice

```bash
curl -X POST http://localhost:5051/api/Billing/invoices/{invoiceId}/pay
```

### Step 11: Try Cancelling Paid Invoice (WILL FAIL!)

```bash
curl -X POST http://localhost:5051/api/Billing/invoices/{invoiceId}/cancel
```

**Expected Response:** `400 Bad Request`
```json
{ "error": "Cannot cancel a paid invoice." }
```

> Another **domain rule enforced by the Aggregate Root** (Invoice).

---

## Project Structure

```
src/
├── HospitalManagement.Domain/                 ← Core (ZERO dependencies)
│   ├── Common/
│   │   ├── Entity.cs                           Base class: ID + domain events
│   │   ├── AggregateRoot.cs                    Base class for aggregate roots
│   │   └── DomainEvent.cs                      Base class for domain events
│   │
│   ├── PatientRegistration/                    BOUNDED CONTEXT 1
│   │   ├── Entities/
│   │   │   └── Patient.cs                      Aggregate Root
│   │   ├── ValueObjects/
│   │   │   ├── FullName.cs                     Immutable: FirstName + LastName
│   │   │   ├── ContactInfo.cs                  Immutable: Phone + Email
│   │   │   ├── Address.cs                      Immutable: Street, City, State, Zip
│   │   │   ├── EmergencyContact.cs             Immutable: Name, Phone, Relationship
│   │   │   └── InsuranceInfo.cs                Immutable: Provider, PolicyNo, Expiry
│   │   └── Events/
│   │       └── PatientRegisteredEvent.cs
│   │
│   ├── Clinical/                               BOUNDED CONTEXT 2
│   │   ├── Entities/
│   │   │   ├── MedicalRecord.cs                Aggregate Root (enforces allergy checks)
│   │   │   ├── Encounter.cs                    Child Entity (doctor visit)
│   │   │   └── Prescription.cs                 Child Entity (medication order)
│   │   ├── ValueObjects/
│   │   │   ├── Vitals.cs                       Immutable: BP, HeartRate, Temp, Weight
│   │   │   ├── Diagnosis.cs                    Immutable: ICD Code + Description
│   │   │   └── Medication.cs                   Immutable: Name, Dosage, Frequency
│   │   └── Events/
│   │       └── PrescriptionIssuedEvent.cs
│   │
│   └── Billing/                                BOUNDED CONTEXT 3
│       ├── Entities/
│       │   ├── Invoice.cs                      Aggregate Root (enforces payment rules)
│       │   └── LineItem.cs                     Child Entity (billable item)
│       ├── ValueObjects/
│       │   └── Money.cs                        Immutable: Amount + Currency
│       └── Events/
│           └── InvoicePaidEvent.cs
│
├── HospitalManagement.Application/             ← Use cases & interfaces
│   ├── PatientRegistration/
│   │   ├── IPatientRepository.cs               Repository interface
│   │   └── PatientRegistrationService.cs       Application service + request DTO
│   ├── Clinical/
│   │   ├── IMedicalRecordRepository.cs         Repository interface
│   │   └── ClinicalService.cs                  Application service + request DTOs
│   └── Billing/
│       ├── IInvoiceRepository.cs               Repository interface
│       └── BillingService.cs                   Application service + request DTO
│
├── HospitalManagement.Infrastructure/          ← Implementations
│   ├── Persistence/
│   │   ├── InMemoryPatientRepository.cs        ConcurrentDictionary-based store
│   │   ├── InMemoryMedicalRecordRepository.cs  ConcurrentDictionary-based store
│   │   └── InMemoryInvoiceRepository.cs        ConcurrentDictionary-based store
│   └── DependencyInjection.cs                  Service registration
│
└── HospitalManagement.Api/                     ← Presentation
    ├── Controllers/
    │   ├── PatientRegistrationController.cs    Registration context endpoints
    │   ├── ClinicalController.cs               Clinical context endpoints
    │   └── BillingController.cs                Billing context endpoints
    └── Program.cs                              Swagger + error handling + DI
```

---

## Domain Rules Enforced by Aggregates

| Rule | Aggregate Root | What Happens |
|---|---|---|
| Cannot prescribe medication patient is allergic to | `MedicalRecord` | Returns 400: "patient has a known allergy!" |
| At least one symptom required for encounter | `MedicalRecord` | Returns 400: "At least one symptom is required" |
| Blood pressure and heart rate must be positive | `Vitals` (Value Object) | Throws ArgumentException |
| Cannot add items to non-pending invoice | `Invoice` | Returns 400: "Cannot modify a finalized invoice" |
| Cannot pay an empty invoice | `Invoice` | Returns 400: "Cannot pay an invoice with no line items" |
| Cannot pay an already-paid invoice | `Invoice` | Returns 400: "Invoice is already paid" |
| Cannot cancel a paid invoice | `Invoice` | Returns 400: "Cannot cancel a paid invoice" |
| Money amount cannot be negative | `Money` (Value Object) | Throws ArgumentException |
| Cannot add different currencies | `Money` (Value Object) | Throws InvalidOperationException |

---

## Key DDD Concepts Demonstrated

| Concept | Definition | Where It's Used |
|---|---|---|
| **Bounded Context** | A boundary where a domain model applies; same word means different things in different contexts | 3 contexts: Registration ("Patient" = name+phone), Clinical ("Patient" = allergies+vitals), Billing ("Patient" = invoices+payments) |
| **Aggregate Root** | Single entry point for a cluster of objects; enforces all business rules | `Patient`, `MedicalRecord`, `Invoice` — all modifications go through the root |
| **Entity** | Object defined by identity (ID), not attributes; has a lifecycle | `Encounter` (doctor visit), `Prescription` (medication order), `LineItem` (billable item) |
| **Value Object** | Object defined by attributes, not identity; immutable and interchangeable | `Money`, `Vitals`, `Address`, `FullName`, `Diagnosis`, `Medication` |
| **Domain Event** | Something important that happened in the domain | `PatientRegisteredEvent`, `PrescriptionIssuedEvent`, `InvoicePaidEvent` |
| **Repository** | Abstracts data access; defined as interface in Application, implemented in Infrastructure | `IPatientRepository` → `InMemoryPatientRepository` |
| **Reference by ID** | Aggregates never hold direct object references to other aggregates | `MedicalRecord.PatientId` is a `Guid`, not a `Patient` object |

---

## When to Use DDD (and When NOT To)

### DDD is a Good Fit When

| Scenario | Why DDD Helps |
|---|---|
| **Complex business rules** — e.g., insurance claims, healthcare, banking, trading | Aggregates encapsulate and enforce rules in one place, preventing scattered validation logic |
| **Multiple teams working on the same system** | Bounded contexts give each team ownership of their own model — no stepping on each other |
| **The business domain is the core differentiator** | DDD forces you to model the real business, not just CRUD screens on top of database tables |
| **Domain experts are available** to collaborate with developers | Ubiquitous language bridges the gap between business and code — the code reads like the business talks |
| **Long-lived systems** that will evolve over years | Clean boundaries make it safe to change one area without breaking others |
| **Microservices architecture** | Each bounded context maps naturally to a microservice with its own data store |
| **Same word means different things** in different parts of the business | Bounded contexts prevent one bloated model from trying to be everything to everyone |

### DDD is NOT a Good Fit When

| Scenario | Why DDD is Overkill |
|---|---|
| **Simple CRUD applications** — basic forms over a database | DDD adds layers and abstractions that provide no value when there are few business rules |
| **Small projects or prototypes** with a short lifespan | The upfront cost of modeling aggregates and contexts isn't worth it for throwaway code |
| **Data-centric systems** — reporting, ETL, dashboards, analytics | These are read-heavy with little domain logic; a simple query layer is more appropriate |
| **Solo developer or very small team** | The overhead of bounded contexts and strict layering slows you down when one person owns everything |
| **No domain expert available** | Without business input, you'll guess at boundaries and model the wrong things |
| **Tight deadlines with well-understood requirements** | If the domain is simple and clear, DDD ceremony adds time without adding clarity |

### Decision Flowchart

```
Is the business logic complex?
├── NO → Skip DDD, use simple CRUD / Clean Architecture
└── YES
    └── Are there multiple subdomains with different meanings for the same terms?
        ├── NO → Use DDD tactical patterns (Entities, Value Objects) without Bounded Contexts
        └── YES
            └── Are multiple teams involved?
                ├── NO → Use Bounded Contexts in a modular monolith
                └── YES → Use Bounded Contexts as separate microservices
```

---

## Pros and Cons

### Pros

| Advantage | Explanation |
|---|---|
| **Business logic stays in one place** | Aggregates own all rules — no validation scattered across controllers, services, and stored procedures |
| **Code mirrors the business language** | A doctor says "start encounter", code says `record.StartEncounter()` — no translation needed |
| **Safe to change** | Bounded contexts are isolated — changing Billing cannot break Clinical |
| **Testable** | Domain layer has zero dependencies — unit test business rules without databases, HTTP, or frameworks |
| **Prevents invalid state** | Aggregates enforce invariants — you literally cannot create an `Invoice` with negative money or prescribe an allergen |
| **Scales with complexity** | As rules grow, they stay organized inside aggregates instead of becoming spaghetti |
| **Team autonomy** | Each team owns their bounded context end-to-end — schema, model, deployment |
| **Technology freedom** | Each context can use a different database, language, or framework if needed |

### Cons

| Disadvantage | Explanation |
|---|---|
| **Steep learning curve** | Concepts like aggregates, bounded contexts, and ubiquitous language take time to learn and apply correctly |
| **More code upfront** | Value objects, domain events, repository interfaces — DDD has more files than a simple CRUD app |
| **Over-engineering risk** | Teams often apply DDD to simple CRUD problems where it adds complexity without value |
| **Data duplication across contexts** | "Patient" exists in Registration, Clinical, and Billing — each with its own copy of needed data |
| **Eventual consistency** | Cross-context communication via events means data may not be immediately consistent |
| **Requires domain expertise** | Bad boundaries and wrong aggregates are worse than no DDD at all — garbage in, garbage out |
| **Harder for junior developers** | The patterns are abstract; juniors may struggle to know where logic belongs |
| **Cross-context queries are hard** | Joining data across bounded contexts (e.g., "show patient name + invoice total") requires composition at the API level |

### DDD vs Other Approaches

| Aspect | Simple CRUD | Clean Architecture | Domain-Driven Design |
|---|---|---|---|
| **Best for** | Forms over data, admin panels | Medium complexity, single domain | Complex domains, multiple subdomains |
| **Business rules live in** | Controllers / Services / DB | Application layer | Domain layer (Aggregates) |
| **Model design driven by** | Database tables | Use cases | Business domain & language |
| **Number of layers** | 1-2 (Controller + DB) | 3-4 (standard layers) | 4+ (with bounded contexts) |
| **Learning curve** | Low | Medium | High |
| **Team size** | 1-3 developers | 3-8 developers | 5+ developers, multiple teams |
| **Upfront cost** | Very low | Medium | High |
| **Long-term maintainability** | Degrades fast with complexity | Good | Excellent for complex domains |
| **Example** | Blog, todo app, admin panel | E-commerce, SaaS product | Healthcare, banking, insurance, logistics |

---

## Entity vs Value Object Comparison

| Aspect | Entity | Value Object |
|---|---|---|
| **Identity** | Has unique ID (`Guid`) | No ID — defined by attributes |
| **Equality** | Same ID = same entity | Same attributes = same value |
| **Mutability** | Can change over time | Immutable (create new instead of modifying) |
| **Lifecycle** | Created, modified, deleted | No lifecycle — just a value |
| **Example** | `Encounter { Id, DoctorId, Date, Vitals }` | `Money { Amount: 100, Currency: "USD" }` |
| **Test** | "Does it matter *which one*?" → YES | "Does it matter *which one*?" → NO |

---

## Bounded Context Comparison — "Patient" in Each Context

| Aspect | Registration Context | Clinical Context | Billing Context |
|---|---|---|---|
| **Model name** | `Patient` | `MedicalRecord` | `Invoice` |
| **What "Patient" means** | Person with name, phone, insurance | PatientId with allergies, encounters, prescriptions | PatientId with invoices, line items, balance |
| **Data it holds** | FullName, ContactInfo, Address, InsuranceInfo, EmergencyContact | Allergies, Encounters (Vitals, Diagnosis, Prescriptions) | LineItems (Description, ServiceCode, Money), TotalAmount, Status |
| **Data it does NOT hold** | No medical history, no invoices | No name, no address, no insurance | No allergies, no diagnosis, no prescriptions |
| **Aggregate Root** | `Patient` | `MedicalRecord` | `Invoice` |
| **Cross-context reference** | — | `PatientId` (Guid only) | `PatientId` (Guid only) |
