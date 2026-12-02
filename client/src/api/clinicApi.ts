import { http } from './http';
import type {
  Appointment,
  AppointmentReminder,
  AppointmentStatus,
  AttachmentCategory,
  AuditLogEntry,
  AuthResponse,
  ClinicSettings,
  DashboardReport,
  Doctor,
  DoctorAvailability,
  DoctorPerformanceItem,
  DoctorTimeOff,
  Employee,
  Gender,
  InventoryItem,
  InventoryTransaction,
  InventoryTransactionType,
  Invoice,
  MedicalRecord,
  PagedResult,
  PatientAttachment,
  PatientDentalChart,
  PatientDetail,
  PatientListItem,
  PatientTimelineEvent,
  PatientToothChartItem,
  Payment,
  PaymentMethod,
  Prescription,
  PrintableInvoice,
  Procedure,
  RevenueReport,
  ToothCondition,
  ToothConditionStatus,
  ToothConditionType,
  ToothStructuralStatus,
  TreatmentItemStatus,
  TreatmentPlan,
  TreatmentPlanStatus,
  UserSummary
} from '../types/api';

export const clinicApi = {
  login: (emailOrUserName: string, password: string) =>
    http.post<AuthResponse>('/api/auth/login', { emailOrUserName, password }).then((r) => r.data),

  logout: (refreshToken: string) =>
    http.post('/api/auth/logout', { refreshToken }),

  changePassword: (currentPassword: string, newPassword: string) =>
    http.post('/api/auth/change-password', { currentPassword, newPassword }),

  getDashboard: () =>
    http.get<DashboardReport>('/api/reports/dashboard').then((r) => r.data),

  getRevenueReport: (granularity: 'monthly' | 'yearly') =>
    http.get<RevenueReport>('/api/reports/revenue', { params: { granularity } }).then((r) => r.data),

  getDoctorPerformance: () =>
    http.get<DoctorPerformanceItem[]>('/api/reports/doctors').then((r) => r.data),

  getPatients: (params: { pageNumber?: number; pageSize?: number; search?: string; gender?: Gender }) =>
    http.get<PagedResult<PatientListItem>>('/api/patients', { params }).then((r) => r.data),

  getPatientById: (id: string) =>
    http.get<PatientDetail>(`/api/patients/${id}`).then((r) => r.data),

  createPatient: (payload: {
    fullName: string;
    phone: string;
    email?: string;
    nationalId?: string;
    dateOfBirth: string;
    gender: Gender;
    bloodType?: string;
    address?: string;
    emergencyContactName?: string;
    emergencyContactPhone?: string;
    allergies?: string;
    chronicConditions?: string;
    notes?: string;
  }) => http.post<PatientDetail>('/api/patients', payload).then((r) => r.data),

  updatePatient: (
    id: string,
    payload: {
      fullName: string;
      phone: string;
      email?: string;
      nationalId?: string;
      dateOfBirth: string;
      gender: Gender;
      bloodType?: string;
      address?: string;
      emergencyContactName?: string;
      emergencyContactPhone?: string;
      allergies?: string;
      chronicConditions?: string;
      notes?: string;
    }
  ) => http.put<PatientDetail>(`/api/patients/${id}`, payload).then((r) => r.data),

  deletePatient: (id: string) =>
    http.delete(`/api/patients/${id}`),

  getDoctors: (params?: { pageNumber?: number; pageSize?: number; isActive?: boolean }) =>
    http.get<PagedResult<Doctor>>('/api/doctors', { params }).then((r) => r.data),

  createDoctor: (payload: {
    fullName: string;
    email: string;
    userName: string;
    password: string;
    specialization: string;
    licenseNumber: string;
    phone?: string;
    consultationFee: number;
  }) => http.post<Doctor>('/api/doctors', payload).then((r) => r.data),

  getDoctorAvailability: (doctorId: string, date: string, durationMinutes = 30) =>
    http.get<DoctorAvailability>(`/api/doctors/${doctorId}/availability`, { params: { date, durationMinutes } }).then((r) => r.data),

  getUsers: (params?: { pageNumber?: number; pageSize?: number }) =>
    http.get<PagedResult<UserSummary>>('/api/users', { params }).then((r) => r.data),

  createUser: (payload: {
    fullName: string;
    email: string;
    userName: string;
    password: string;
    role: string;
    phone?: string;
  }) => http.post<UserSummary>('/api/users', payload).then((r) => r.data),

  setUserActiveStatus: (userId: string, isActive: boolean) =>
    http.patch<UserSummary>(`/api/users/${userId}/status`, { isActive }).then((r) => r.data),

  resetUserPassword: (userId: string, newPassword: string) =>
    http.post(`/api/users/${userId}/reset-password`, { newPassword }),

  getEmployees: (params?: { pageNumber?: number; pageSize?: number; isActive?: boolean }) =>
    http.get<PagedResult<Employee>>('/api/employees', { params }).then((r) => r.data),

  createEmployee: (payload: {
    fullName: string;
    email: string;
    userName: string;
    password: string;
    role: string;
    jobTitle: string;
    department?: string;
    hireDate: string;
    baseSalary: number;
    phone?: string;
  }) => http.post<Employee>('/api/employees', payload).then((r) => r.data),

  updateEmployee: (
    id: string,
    payload: { fullName: string; jobTitle: string; department?: string; baseSalary: number; phone?: string; isActive: boolean }
  ) => http.put<Employee>(`/api/employees/${id}`, payload).then((r) => r.data),

  updateDoctor: (
    id: string,
    payload: { fullName: string; specialization: string; licenseNumber: string; phone?: string; consultationFee: number; bio?: string; isActive: boolean }
  ) => http.put<Doctor>(`/api/doctors/${id}`, payload).then((r) => r.data),

  updateDoctorSchedules: (
    doctorId: string,
    schedules: { dayOfWeek: string; startTime: string; endTime: string; slotDurationMinutes: number; isActive: boolean }[]
  ) => http.put<Doctor>(`/api/doctors/${doctorId}/schedules`, { schedules }).then((r) => r.data),

  getDoctorTimeOffs: (doctorId: string, fromUtc?: string) =>
    http.get<DoctorTimeOff[]>(`/api/doctors/${doctorId}/time-off`, { params: { fromUtc } }).then((r) => r.data),

  addDoctorTimeOff: (doctorId: string, payload: { startDateTimeUtc: string; endDateTimeUtc: string; reason?: string }) =>
    http.post<DoctorTimeOff>(`/api/doctors/${doctorId}/time-off`, payload).then((r) => r.data),

  createProcedure: (payload: {
    code: string;
    name: string;
    category: string;
    defaultPrice: number;
    estimatedMinutes: number;
    requiresTooth: boolean;
  }) => http.post<Procedure>('/api/procedures', payload).then((r) => r.data),

  updateProcedure: (
    id: string,
    payload: { name: string; category: string; defaultPrice: number; estimatedMinutes: number; requiresTooth: boolean; isActive: boolean }
  ) => http.put<Procedure>(`/api/procedures/${id}`, payload).then((r) => r.data),

  getAppointments: (params?: { pageNumber?: number; pageSize?: number; fromUtc?: string; toUtc?: string; doctorId?: string; patientId?: string; status?: AppointmentStatus }) =>
    http.get<PagedResult<Appointment>>('/api/appointments', { params }).then((r) => r.data),

  createAppointment: (payload: {
    patientId: string;
    doctorId: string;
    startTimeUtc: string;
    durationMinutes: number;
    reason?: string;
    notes?: string;
  }) => http.post<Appointment>('/api/appointments', payload).then((r) => r.data),

  rescheduleAppointment: (
    id: string,
    payload: { startTimeUtc: string; durationMinutes: number; reason?: string; notes?: string; rowVersion: string }
  ) => http.put<Appointment>(`/api/appointments/${id}`, payload).then((r) => r.data),

  updateAppointmentStatus: (id: string, status: AppointmentStatus, rowVersion: string, cancellationReason?: string) =>
    http.patch<Appointment>(`/api/appointments/${id}/status`, { status, cancellationReason, rowVersion }).then((r) => r.data),

  getPatientMedicalRecords: (patientId: string) =>
    http.get<MedicalRecord[]>(`/api/patients/${patientId}/medical-records`).then((r) => r.data),

  createMedicalRecord: (payload: {
    patientId: string;
    appointmentId?: string;
    chiefComplaint: string;
    examinationFindings?: string;
    clinicalNotes?: string;
    diagnoses?: { title: string; code?: string; fdiToothCode?: number; surfaceCode?: string }[];
    finalizeNow: boolean;
  }) => http.post<MedicalRecord>('/api/medical-records', payload).then((r) => r.data),

  updateMedicalRecord: (
    recordId: string,
    payload: {
      chiefComplaint: string;
      examinationFindings?: string;
      clinicalNotes?: string;
      diagnoses?: { title: string; code?: string; fdiToothCode?: number; surfaceCode?: string }[];
      rowVersion: string;
    }
  ) => http.put<MedicalRecord>(`/api/medical-records/${recordId}`, payload).then((r) => r.data),

  finalizeMedicalRecord: (recordId: string) =>
    http.post<MedicalRecord>(`/api/medical-records/${recordId}/finalize`).then((r) => r.data),

  addMedicalAddendum: (recordId: string, note: string) =>
    http.post<MedicalRecord>(`/api/medical-records/${recordId}/addenda`, { note }).then((r) => r.data),

  getPatientDentalChart: (patientId: string) =>
    http.get<PatientDentalChart>(`/api/patients/${patientId}/dental-chart`).then((r) => r.data),

  updateToothStatus: (patientId: string, fdiCode: number, structuralStatus: ToothStructuralStatus) =>
    http.put<PatientToothChartItem>(`/api/patients/${patientId}/dental-chart/teeth/${fdiCode}/status`, { structuralStatus }).then((r) => r.data),

  recordToothCondition: (
    patientId: string,
    payload: {
      fdiToothCode: number;
      surfaceCode?: string;
      conditionType: ToothConditionType;
      conditionStatus: ToothConditionStatus;
      material?: string;
      notes?: string;
    }
  ) => http.post<ToothCondition>(`/api/patients/${patientId}/dental-chart/conditions`, payload).then((r) => r.data),

  getAttachments: (patientId: string) =>
    http.get<PatientAttachment[]>(`/api/patients/${patientId}/attachments`).then((r) => r.data),

  uploadAttachment: (patientId: string, file: File, category: AttachmentCategory, notes?: string) => {
    const formData = new FormData();
    formData.append('file', file);
    formData.append('category', category);
    if (notes) formData.append('notes', notes);
    return http.post<PatientAttachment>(`/api/patients/${patientId}/attachments`, formData, {
      headers: { 'Content-Type': 'multipart/form-data' }
    }).then((r) => r.data);
  },

  getProcedures: () =>
    http.get<PagedResult<Procedure>>('/api/procedures', { params: { pageSize: 100, isActive: true } }).then((r) => r.data),

  getTreatmentPlans: (params?: { patientId?: string; pageSize?: number }) =>
    http.get<PagedResult<TreatmentPlan>>('/api/treatment-plans', { params }).then((r) => r.data),

  createTreatmentPlan: (payload: {
    patientId: string;
    title: string;
    notes?: string;
    initialStatus: TreatmentPlanStatus;
    items: { procedureId: string; fdiCode?: number; surfaceCode?: string; quantity: number; discountAmount: number }[];
  }) => http.post<TreatmentPlan>('/api/treatment-plans', payload).then((r) => r.data),

  updateTreatmentPlan: (
    planId: string,
    payload: { title: string; notes?: string; status: TreatmentPlanStatus; rowVersion: string }
  ) => http.put<TreatmentPlan>(`/api/treatment-plans/${planId}`, payload).then((r) => r.data),

  updateTreatmentItemStatus: (planId: string, itemId: string, status: TreatmentItemStatus, updateDentalChartOnCompletion = true) =>
    http.patch<TreatmentPlan>(`/api/treatment-plans/${planId}/items/${itemId}/status`, { status, updateDentalChartOnCompletion }).then((r) => r.data),

  getPatientPrescriptions: (patientId: string) =>
    http.get<Prescription[]>(`/api/patients/${patientId}/prescriptions`).then((r) => r.data),

  createPrescription: (payload: {
    patientId: string;
    notes?: string;
    items: { medicationName: string; dosage: string; frequency: string; duration: string; instructions?: string }[];
  }) => http.post<Prescription>('/api/prescriptions', payload).then((r) => r.data),

  getInvoices: (params?: { patientId?: string; hasOutstandingBalance?: boolean; pageSize?: number }) =>
    http.get<PagedResult<Invoice>>('/api/invoices', { params }).then((r) => r.data),

  getPrintableInvoice: (invoiceId: string) =>
    http.get<PrintableInvoice>(`/api/invoices/${invoiceId}/print`).then((r) => r.data),

  createInvoice: (payload: {
    patientId: string;
    treatmentPlanId?: string;
    invoiceDiscountAmount: number;
    dueDate?: string;
    notes?: string;
    issueImmediately: boolean;
    items: { treatmentItemId?: string; procedureId?: string; quantity: number; discountAmount: number; description?: string }[];
  }) => http.post<Invoice>('/api/invoices', payload).then((r) => r.data),

  issueInvoice: (invoiceId: string) =>
    http.post<Invoice>(`/api/invoices/${invoiceId}/issue`).then((r) => r.data),

  voidInvoice: (invoiceId: string, reason: string) =>
    http.post<Invoice>(`/api/invoices/${invoiceId}/void`, { reason }).then((r) => r.data),

  getPayments: (params?: { invoiceId?: string; patientId?: string; paymentMethod?: PaymentMethod; pageNumber?: number; pageSize?: number }) =>
    http.get<PagedResult<Payment>>('/api/payments', { params }).then((r) => r.data),

  recordPayment: (payload: {
    invoiceId: string;
    amount: number;
    paymentMethod: PaymentMethod;
    referenceNumber?: string;
    notes?: string;
  }) => http.post<Payment>('/api/payments', payload).then((r) => r.data),

  getPatientTimeline: (patientId: string) =>
    http.get<PatientTimelineEvent[]>(`/api/patients/${patientId}/timeline`).then((r) => r.data),

  downloadAttachmentBlob: (patientId: string, attachmentId: string) =>
    http.get<Blob>(`/api/patients/${patientId}/attachments/${attachmentId}/download`, { responseType: 'blob' }).then((r) => r.data),

  deleteAttachment: (patientId: string, attachmentId: string) =>
    http.delete(`/api/patients/${patientId}/attachments/${attachmentId}`),

  getInventory: (params?: { pageSize?: number; lowStockOnly?: boolean }) =>
    http.get<PagedResult<InventoryItem>>('/api/inventory', { params }).then((r) => r.data),

  getLowStockInventory: () =>
    http.get<InventoryItem[]>('/api/inventory/low-stock').then((r) => r.data),

  getInventoryTransactions: (itemId: string) =>
    http.get<InventoryTransaction[]>(`/api/inventory/${itemId}/transactions`).then((r) => r.data),

  createInventoryItem: (payload: {
    sku: string;
    name: string;
    category: string;
    unit: string;
    initialQuantity: number;
    reorderLevel: number;
    unitCost: number;
  }) => http.post<InventoryItem>('/api/inventory', payload).then((r) => r.data),

  adjustInventoryStock: (itemId: string, payload: { transactionType: InventoryTransactionType; quantityDelta: number; notes?: string }) =>
    http.post<InventoryItem>(`/api/inventory/${itemId}/adjust`, payload).then((r) => r.data),

  getUpcomingReminders: (hoursAhead = 24) =>
    http.get<AppointmentReminder[]>('/api/appointments/upcoming-reminders', { params: { hoursAhead } }).then((r) => r.data),

  getClinicSettings: () =>
    http.get<ClinicSettings>('/api/clinic-settings').then((r) => r.data),

  updateClinicSettings: (payload: Omit<ClinicSettings, 'id'>) =>
    http.put<ClinicSettings>('/api/clinic-settings', payload).then((r) => r.data),

  getAuditLogs: (params?: { pageSize?: number; entityName?: string; action?: string; search?: string }) =>
    http.get<PagedResult<AuditLogEntry>>('/api/audit-logs', { params }).then((r) => r.data)
};
