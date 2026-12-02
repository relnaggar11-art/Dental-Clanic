export type ClinicRole = 'Admin' | 'Receptionist' | 'Doctor' | 'Accountant';
export type Gender = 'Male' | 'Female';
export type AppointmentStatus = 'Scheduled' | 'Confirmed' | 'CheckedIn' | 'Completed' | 'Cancelled' | 'NoShow';
export type DentitionType = 'Permanent' | 'Primary';
export type DentalArch = 'Maxillary' | 'Mandibular';
export type ToothStructuralStatus = 'Present' | 'Missing' | 'Extracted' | 'Impacted' | 'Implant' | 'Crown' | 'RootCanalTreated';
export type ToothConditionType = 'Caries' | 'Filling' | 'Crown' | 'RootCanal' | 'Fracture' | 'Sealant' | 'Mobility' | 'Abscess' | 'ExtractionNeeded' | 'Other';
export type ToothConditionStatus = 'Existing' | 'Planned' | 'Completed' | 'Resolved';
export type AttachmentCategory = 'XRay' | 'LabReport' | 'Consent' | 'Other';
export type TreatmentPlanStatus = 'Draft' | 'Proposed' | 'Approved' | 'InProgress' | 'Completed' | 'Cancelled';
export type TreatmentItemStatus = 'Pending' | 'Scheduled' | 'InProgress' | 'Completed' | 'Cancelled';
export type InvoiceStatus = 'Draft' | 'Issued' | 'PartiallyPaid' | 'Paid' | 'Voided';
export type PaymentMethod = 'Cash' | 'Card' | 'BankTransfer' | 'MobileWallet';

export interface PagedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

export interface AuthenticatedUser {
  id: string;
  fullName: string;
  email: string;
  userName: string;
  role: ClinicRole;
  doctorId: string | null;
}

export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  refreshToken: string;
  user: AuthenticatedUser;
}

export interface UserSummary {
  id: string;
  fullName: string;
  email: string;
  userName: string;
  role: ClinicRole;
  isActive: boolean;
  createdAtUtc: string;
  lastLoginAtUtc: string | null;
  doctorId: string | null;
}

export interface PatientListItem {
  id: string;
  patientCode: string;
  fullName: string;
  phone: string;
  dateOfBirth: string;
  gender: Gender;
  hasMedicalAlerts: boolean;
  createdAtUtc: string;
}

export interface PatientDetail {
  id: string;
  patientCode: string;
  fullName: string;
  phone: string;
  email: string | null;
  nationalId: string | null;
  dateOfBirth: string;
  ageYears: number;
  gender: Gender;
  bloodType: string | null;
  address: string | null;
  emergencyContactName: string | null;
  emergencyContactPhone: string | null;
  allergies: string | null;
  chronicConditions: string | null;
  notes: string | null;
  totalAppointments: number;
  upcomingAppointments: number;
  activeTreatmentPlans: number;
  outstandingBalance: number;
  createdAtUtc: string;
}

export interface PatientAttachment {
  id: string;
  patientId: string;
  medicalRecordId: string | null;
  category: AttachmentCategory;
  originalFileName: string;
  contentType: string;
  fileSizeBytes: number;
  notes: string | null;
  uploadedAtUtc: string;
}

export interface DoctorScheduleItem {
  dayOfWeek: string;
  startTime: string;
  endTime: string;
  slotDurationMinutes: number;
  isActive: boolean;
}

export interface Doctor {
  id: string;
  userId: string;
  fullName: string;
  specialization: string;
  licenseNumber: string;
  phone: string | null;
  consultationFee: number;
  bio: string | null;
  isActive: boolean;
  schedules: DoctorScheduleItem[];
}

export interface TimeSlot {
  startTimeUtc: string;
  endTimeUtc: string;
}

export interface DoctorAvailability {
  doctorId: string;
  date: string;
  durationMinutes: number;
  availableSlots: TimeSlot[];
}

export interface Appointment {
  id: string;
  patientId: string;
  patientCode: string;
  patientName: string;
  patientPhone: string;
  doctorId: string;
  doctorName: string;
  doctorSpecialization: string;
  startTimeUtc: string;
  endTimeUtc: string;
  durationMinutes: number;
  status: AppointmentStatus;
  reason: string | null;
  notes: string | null;
  cancellationReason: string | null;
  rowVersion: string;
}

export interface Diagnosis {
  id: string;
  code: string | null;
  title: string;
  description: string | null;
  fdiToothCode: number | null;
  surfaceCode: string | null;
}

export interface MedicalRecordAddendum {
  id: string;
  doctorId: string;
  doctorName: string;
  note: string;
  createdAtUtc: string;
}

export interface MedicalRecord {
  id: string;
  patientId: string;
  patientName: string;
  doctorId: string;
  doctorName: string;
  appointmentId: string | null;
  chiefComplaint: string;
  examinationFindings: string | null;
  clinicalNotes: string | null;
  isFinalized: boolean;
  finalizedAtUtc: string | null;
  createdAtUtc: string;
  rowVersion: string;
  diagnoses: Diagnosis[];
  addenda: MedicalRecordAddendum[];
}

export interface ToothCondition {
  id: string;
  fdiCode: number;
  surfaceCode: string | null;
  doctorId: string;
  doctorName: string;
  medicalRecordId: string | null;
  treatmentItemId: string | null;
  conditionType: ToothConditionType;
  conditionStatus: ToothConditionStatus;
  material: string | null;
  notes: string | null;
  recordedAtUtc: string;
}

export interface PatientToothChartItem {
  fdiCode: number;
  dentitionType: DentitionType;
  quadrant: number;
  arch: DentalArch;
  toothName: string;
  isAnterior: boolean;
  structuralStatus: ToothStructuralStatus;
  lastUpdatedAtUtc: string | null;
  conditions: ToothCondition[];
}

export interface PatientDentalChart {
  patientId: string;
  patientName: string;
  teeth: PatientToothChartItem[];
}

export interface Procedure {
  id: string;
  code: string;
  name: string;
  category: string;
  defaultPrice: number;
  estimatedMinutes: number;
  requiresTooth: boolean;
  isActive: boolean;
}

export interface TreatmentItem {
  id: string;
  procedureId: string;
  procedureCode: string;
  procedureName: string;
  fdiCode: number | null;
  surfaceCode: string | null;
  unitPriceSnapshot: number;
  quantity: number;
  discountAmount: number;
  netAmount: number;
  status: TreatmentItemStatus;
  completedAtUtc: string | null;
  appointmentId: string | null;
  notes: string | null;
  isBilled: boolean;
}

export interface TreatmentPlan {
  id: string;
  patientId: string;
  patientName: string;
  doctorId: string;
  doctorName: string;
  title: string;
  notes: string | null;
  status: TreatmentPlanStatus;
  estimatedTotal: number;
  completionPercentage: number;
  createdAtUtc: string;
  rowVersion: string;
  items: TreatmentItem[];
}

export interface PrescriptionItem {
  id: string;
  medicationName: string;
  dosage: string;
  frequency: string;
  duration: string;
  instructions: string | null;
}

export interface Prescription {
  id: string;
  patientId: string;
  patientName: string;
  doctorId: string;
  doctorName: string;
  appointmentId: string | null;
  medicalRecordId: string | null;
  notes: string | null;
  issuedAtUtc: string;
  items: PrescriptionItem[];
}

export interface InvoiceItem {
  id: string;
  treatmentItemId: string | null;
  procedureId: string;
  description: string;
  fdiCode: number | null;
  quantity: number;
  unitPrice: number;
  discountAmount: number;
  lineTotal: number;
}

export interface Payment {
  id: string;
  invoiceId: string;
  invoiceNumber: string;
  patientId: string;
  patientName: string;
  amount: number;
  paymentMethod: PaymentMethod;
  referenceNumber: string | null;
  notes: string | null;
  paidAtUtc: string;
  recordedByUserId: string;
}

export interface Invoice {
  id: string;
  invoiceNumber: string;
  patientId: string;
  patientName: string;
  treatmentPlanId: string | null;
  subtotal: number;
  discountAmount: number;
  taxAmount: number;
  totalAmount: number;
  paidAmount: number;
  outstandingBalance: number;
  status: InvoiceStatus;
  issuedAtUtc: string | null;
  dueDate: string | null;
  voidReason: string | null;
  notes: string | null;
  createdAtUtc: string;
  rowVersion: string;
  items: InvoiceItem[];
  payments: Payment[];
}

export interface PrintableInvoice {
  clinicName: string;
  clinicPhone: string | null;
  clinicAddress: string | null;
  currencyCode: string;
  invoiceNumber: string;
  issuedAtUtc: string | null;
  dueDate: string | null;
  status: InvoiceStatus;
  patientCode: string;
  patientName: string;
  patientPhone: string;
  subtotal: number;
  discountAmount: number;
  taxAmount: number;
  totalAmount: number;
  paidAmount: number;
  outstandingBalance: number;
  items: InvoiceItem[];
  payments: Payment[];
}

export interface DashboardReport {
  totalPatients: number;
  newPatientsThisMonth: number;
  todayAppointmentsTotal: number;
  todayScheduledOrConfirmed: number;
  todayCheckedIn: number;
  todayCompleted: number;
  todayCancelledOrNoShow: number;
  totalBilledThisMonth: number | null;
  totalCollectedThisMonth: number | null;
  totalOutstandingReceivables: number | null;
}

export interface RevenuePeriodItem {
  year: number;
  month: number | null;
  label: string;
  billedAmount: number;
  collectedAmount: number;
  invoiceCount: number;
  paymentCount: number;
}

export interface RevenueReport {
  granularity: string;
  fromUtc: string;
  toUtc: string;
  totalBilled: number;
  totalCollected: number;
  totalOutstanding: number;
  periods: RevenuePeriodItem[];
  byPaymentMethod: { paymentMethod: PaymentMethod; totalAmount: number; paymentCount: number }[];
}

export interface DoctorPerformanceItem {
  doctorId: string;
  doctorName: string;
  specialization: string;
  totalAppointments: number;
  completedAppointments: number;
  cancelledAppointments: number;
  noShowAppointments: number;
  completedProcedures: number;
  billedTreatmentValue: number;
}

export type InventoryTransactionType = 'StockIn' | 'StockOut' | 'Adjustment';

export interface InventoryItem {
  id: string;
  sku: string;
  name: string;
  category: string;
  unit: string;
  quantityOnHand: number;
  reorderLevel: number;
  unitCost: number;
  isLowStock: boolean;
  isActive: boolean;
}

export interface InventoryTransaction {
  id: string;
  inventoryItemId: string;
  transactionType: InventoryTransactionType;
  quantityChange: number;
  balanceAfter: number;
  notes: string | null;
  occurredAtUtc: string;
}

export interface PatientTimelineEvent {
  eventType: string;
  title: string;
  summary: string;
  occurredAtUtc: string;
  referenceId: string;
  status: string | null;
}

export interface AppointmentReminder {
  appointmentId: string;
  patientId: string;
  patientName: string;
  patientPhone: string;
  doctorName: string;
  startTimeUtc: string;
  status: AppointmentStatus;
  suggestedMessage: string;
}

export interface ClinicSettings {
  id: string;
  clinicName: string;
  phone: string | null;
  email: string | null;
  address: string | null;
  defaultSlotMinutes: number;
  currencyCode: string;
  taxRatePercent: number;
}

export interface AuditLogEntry {
  id: string;
  userId: string | null;
  userEmail: string | null;
  action: string;
  entityName: string;
  entityId: string | null;
  ipAddress: string | null;
  occurredAtUtc: string;
}

export interface Employee {
  id: string;
  userId: string;
  fullName: string;
  jobTitle: string;
  department: string | null;
  hireDate: string;
  baseSalary: number;
  phone: string | null;
  isActive: boolean;
  role: string;
}

export interface DoctorTimeOff {
  id: string;
  doctorId: string;
  startDateTimeUtc: string;
  endDateTimeUtc: string;
  reason: string | null;
}
