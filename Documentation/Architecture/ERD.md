# Entity-Relationship Diagram (ERD) — DCMS

> **Database Engine:** Microsoft SQL Server  
> **Notes:** Includes all core prompt entities plus research-refined clinical & billing entities (`Employee`, `ClinicSettings`, `ToothCatalog`, `SurfaceCatalog`, `PatientToothStatus`, `ToothCondition`, `MedicalRecordAddendum`, `InvoiceItem`).

```mermaid
erDiagram
    ApplicationUser ||--o{ RefreshToken : "owns"
    ApplicationUser ||--o| Doctor : "links_1_to_1"
    ApplicationUser ||--o| Employee : "links_1_to_1"
    ApplicationUser ||--o{ AuditLog : "triggers"
    ApplicationRole }o--o{ ApplicationUser : "IdentityUserRole"

    Doctor ||--o{ DoctorSchedule : "has_weekly"
    Doctor ||--o{ DoctorTimeOff : "takes_leave"
    Doctor ||--o{ Appointment : "attends"
    Doctor ||--o{ MedicalRecord : "authors"
    Doctor ||--o{ TreatmentPlan : "owns"
    Doctor ||--o{ Prescription : "issues"
    Doctor ||--o{ ToothCondition : "records"

    Patient ||--o{ Appointment : "books"
    Patient ||--o{ MedicalRecord : "has_history"
    Patient ||--o{ PatientAttachment : "owns_files"
    Patient ||--o{ PatientToothStatus : "has_tooth_state"
    Patient ||--o{ ToothCondition : "has_conditions"
    Patient ||--o{ TreatmentPlan : "receives"
    Patient ||--o{ Prescription : "receives"
    Patient ||--o{ Invoice : "billed_for"

    Appointment ||--o| MedicalRecord : "results_in"
    Appointment ||--o{ Prescription : "may_issue"

    MedicalRecord ||--o{ Diagnosis : "contains"
    MedicalRecord ||--o{ MedicalRecordAddendum : "appends"
    MedicalRecord ||--o{ PatientAttachment : "links"
    MedicalRecord ||--o{ ToothCondition : "documents"

    ToothCatalog ||--o{ PatientToothStatus : "defines"
    ToothCatalog ||--o{ ToothCondition : "identifies"
    ToothCatalog ||--o{ Diagnosis : "localizes"
    ToothCatalog ||--o{ TreatmentItem : "targets"
    SurfaceCatalog ||--o{ ToothCondition : "localizes_surface"
    SurfaceCatalog ||--o{ Diagnosis : "localizes_surface"
    SurfaceCatalog ||--o{ TreatmentItem : "targets_surface"

    Procedure ||--o{ TreatmentItem : "templated_by"
    Procedure ||--o{ InvoiceItem : "billed_as"

    TreatmentPlan ||--o{ TreatmentItem : "contains"
    TreatmentPlan ||--o{ Invoice : "associated_with"
    TreatmentItem ||--o{ ToothCondition : "updates_chart"
    TreatmentItem ||--o| InvoiceItem : "billed_once_in"

    Prescription ||--o{ PrescriptionItem : "contains"

    Invoice ||--o{ InvoiceItem : "itemized_by"
    Invoice ||--o{ Payment : "settled_by"
    InventoryItem ||--o{ InventoryTransaction : "tracks"

    ApplicationUser {
        uniqueidentifier Id PK
        nvarchar UserName UK
        nvarchar Email UK
        nvarchar FullName
        bit IsActive
        datetime2 CreatedAtUtc
    }

    Doctor {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK,UK
        nvarchar Specialization
        nvarchar LicenseNumber UK
        decimal ConsultationFee
        bit IsActive
    }

    Employee {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK,UK
        nvarchar JobTitle
        nvarchar Department
        date HireDate
        decimal BaseSalary
        bit IsActive
    }

    Patient {
        uniqueidentifier Id PK
        nvarchar PatientCode UK
        nvarchar FullName
        nvarchar Phone
        nvarchar NationalId
        date DateOfBirth
        tinyint Gender
        nvarchar Allergies
        nvarchar ChronicConditions
        bit IsDeleted
    }

    Appointment {
        uniqueidentifier Id PK
        uniqueidentifier PatientId FK
        uniqueidentifier DoctorId FK
        datetime2 StartTimeUtc
        datetime2 EndTimeUtc
        int DurationMinutes
        tinyint Status
        rowversion RowVersion
    }

    MedicalRecord {
        uniqueidentifier Id PK
        uniqueidentifier PatientId FK
        uniqueidentifier DoctorId FK
        uniqueidentifier AppointmentId FK
        nvarchar ChiefComplaint
        nvarchar ExaminationFindings
        bit IsFinalized
        datetime2 FinalizedAtUtc
        rowversion RowVersion
    }

    ToothCatalog {
        int FdiCode PK
        tinyint DentitionType
        tinyint Quadrant
        tinyint Arch
        nvarchar ToothName
        bit IsAnterior
    }

    SurfaceCatalog {
        varchar SurfaceCode PK
        nvarchar SurfaceName
    }

    PatientToothStatus {
        uniqueidentifier Id PK
        uniqueidentifier PatientId FK
        int FdiCode FK
        tinyint StructuralStatus
        datetime2 UpdatedAtUtc
    }

    ToothCondition {
        uniqueidentifier Id PK
        uniqueidentifier PatientId FK
        int FdiCode FK
        varchar SurfaceCode FK
        uniqueidentifier DoctorId FK
        uniqueidentifier MedicalRecordId FK
        uniqueidentifier TreatmentItemId FK
        tinyint ConditionType
        tinyint ConditionStatus
        nvarchar Material
        datetime2 RecordedAtUtc
    }

    TreatmentPlan {
        uniqueidentifier Id PK
        uniqueidentifier PatientId FK
        uniqueidentifier DoctorId FK
        nvarchar Title
        tinyint Status
        rowversion RowVersion
    }

    TreatmentItem {
        uniqueidentifier Id PK
        uniqueidentifier TreatmentPlanId FK
        uniqueidentifier ProcedureId FK
        int FdiCode FK
        varchar SurfaceCode FK
        decimal UnitPriceSnapshot
        decimal DiscountAmount
        int Quantity
        tinyint Status
    }

    Invoice {
        uniqueidentifier Id PK
        nvarchar InvoiceNumber UK
        uniqueidentifier PatientId FK
        uniqueidentifier TreatmentPlanId FK
        decimal Subtotal
        decimal DiscountAmount
        decimal TaxAmount
        decimal TotalAmount
        decimal PaidAmount
        tinyint Status
        rowversion RowVersion
    }

    InvoiceItem {
        uniqueidentifier Id PK
        uniqueidentifier InvoiceId FK
        uniqueidentifier TreatmentItemId FK
        uniqueidentifier ProcedureId FK
        int FdiCode
        int Quantity
        decimal UnitPrice
        decimal DiscountAmount
        decimal LineTotal
    }

    Payment {
        uniqueidentifier Id PK
        uniqueidentifier InvoiceId FK
        decimal Amount
        tinyint PaymentMethod
        nvarchar ReferenceNumber
        datetime2 PaidAtUtc
        uniqueidentifier RecordedByUserId FK
    }
```
