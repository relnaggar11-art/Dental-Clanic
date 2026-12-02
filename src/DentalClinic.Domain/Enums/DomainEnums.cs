namespace DentalClinic.Domain.Enums;

public static class ClinicRoles
{
    public const string Admin = "Admin";
    public const string Receptionist = "Receptionist";
    public const string Doctor = "Doctor";
    public const string Accountant = "Accountant";

    public static readonly string[] All = [Admin, Receptionist, Doctor, Accountant];
}

public enum Gender : byte
{
    Male = 1,
    Female = 2
}

public enum AppointmentStatus : byte
{
    Scheduled = 1,
    Confirmed = 2,
    CheckedIn = 3,
    Completed = 4,
    Cancelled = 5,
    NoShow = 6
}

public enum DentitionType : byte
{
    Permanent = 1,
    Primary = 2
}

public enum DentalArch : byte
{
    Maxillary = 1,
    Mandibular = 2
}

public enum ToothStructuralStatus : byte
{
    Present = 1,
    Missing = 2,
    Extracted = 3,
    Impacted = 4,
    Implant = 5,
    Crown = 6,
    RootCanalTreated = 7
}

public enum ToothConditionType : byte
{
    Caries = 1,
    Filling = 2,
    Crown = 3,
    RootCanal = 4,
    Fracture = 5,
    Sealant = 6,
    Mobility = 7,
    Abscess = 8,
    ExtractionNeeded = 9,
    Other = 10
}

public enum ToothConditionStatus : byte
{
    Existing = 1,
    Planned = 2,
    Completed = 3,
    Resolved = 4
}

public enum AttachmentCategory : byte
{
    XRay = 1,
    LabReport = 2,
    Consent = 3,
    Other = 4
}

public enum TreatmentPlanStatus : byte
{
    Draft = 1,
    Proposed = 2,
    Approved = 3,
    InProgress = 4,
    Completed = 5,
    Cancelled = 6
}

public enum TreatmentItemStatus : byte
{
    Pending = 1,
    Scheduled = 2,
    InProgress = 3,
    Completed = 4,
    Cancelled = 5
}

public enum InvoiceStatus : byte
{
    Draft = 1,
    Issued = 2,
    PartiallyPaid = 3,
    Paid = 4,
    Voided = 5
}

public enum PaymentMethod : byte
{
    Cash = 1,
    Card = 2,
    BankTransfer = 3,
    MobileWallet = 4
}
