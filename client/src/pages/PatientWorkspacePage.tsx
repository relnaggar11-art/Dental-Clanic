import React, { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { AlertTriangle, CheckCircle2, Edit3, FilePlus2, Plus, Trash2, Upload } from 'lucide-react';
import { clinicApi } from '../api/clinicApi';
import { extractErrorMessage } from '../api/http';
import { Odontogram } from '../components/Odontogram';
import { useAuth } from '../context/AuthContext';
import { useToast } from '../context/ToastContext';
import type {
  AttachmentCategory,
  Gender,
  Invoice,
  MedicalRecord,
  PatientAttachment,
  PatientDentalChart,
  PatientDetail,
  PatientTimelineEvent,
  Prescription,
  Procedure,
  TreatmentPlan,
  TreatmentPlanStatus
} from '../types/api';

type WorkspaceTab = 'overview' | 'timeline' | 'odontogram' | 'records' | 'plans' | 'prescriptions' | 'attachments' | 'billing';

interface DraftPlanItem {
  procedureId: string;
  fdiCode: string;
  surfaceCode: string;
  quantity: number;
  discountAmount: number;
}

export const PatientWorkspacePage: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { hasRole } = useAuth();
  const { showToast } = useToast();

  const [tab, setTab] = useState<WorkspaceTab>('overview');
  const [patient, setPatient] = useState<PatientDetail | null>(null);
  const [chart, setChart] = useState<PatientDentalChart | null>(null);
  const [records, setRecords] = useState<MedicalRecord[]>([]);
  const [plans, setPlans] = useState<TreatmentPlan[]>([]);
  const [prescriptions, setPrescriptions] = useState<Prescription[]>([]);
  const [attachments, setAttachments] = useState<PatientAttachment[]>([]);
  const [invoices, setInvoices] = useState<Invoice[]>([]);
  const [timeline, setTimeline] = useState<PatientTimelineEvent[]>([]);
  const [procedures, setProcedures] = useState<Procedure[]>([]);
  const [previewFile, setPreviewFile] = useState<{ url: string; title: string; isPdf: boolean } | null>(null);
  const [error, setError] = useState<string | null>(null);

  // Edit Patient Modal
  const [editingPatient, setEditingPatient] = useState(false);
  const [editForm, setEditForm] = useState({
    fullName: '', phone: '', email: '', address: '', allergies: '', chronicConditions: '', bloodType: '', gender: 'Male' as Gender, dateOfBirth: ''
  });

  // Medical Record Form + Addendum
  const [chiefComplaint, setChiefComplaint] = useState('');
  const [findings, setFindings] = useState('');
  const [diagTitle, setDiagTitle] = useState('');
  const [diagTooth, setDiagTooth] = useState('');
  const [finalizeNow, setFinalizeNow] = useState(false);
  const [addendumNotes, setAddendumNotes] = useState<Record<string, string>>({});
  const [editDraftRecord, setEditDraftRecord] = useState<MedicalRecord | null>(null);

  // Multi-item Treatment Plan Form
  const [planTitle, setPlanTitle] = useState('');
  const [draftItems, setDraftItems] = useState<DraftPlanItem[]>([]);
  const [selectedProcId, setSelectedProcId] = useState('');
  const [planTooth, setPlanTooth] = useState('36');
  const [planSurface, setPlanSurface] = useState('O');

  // Prescription Form
  const [medName, setMedName] = useState('');
  const [medDosage, setMedDosage] = useState('');
  const [medFreq, setMedFreq] = useState('Every 8 hours');
  const [medDuration, setMedDuration] = useState('5 days');

  const isDoctor = hasRole('Doctor');
  const canEditPatient = hasRole('Admin', 'Receptionist', 'Doctor');
  const canEditAlerts = hasRole('Admin', 'Doctor');
  const canViewClinical = hasRole('Admin', 'Doctor');
  const canViewBilling = hasRole('Admin', 'Accountant');

  const loadPatientCore = async () => {
    if (!id) return;
    setError(null);
    try {
      const p = await clinicApi.getPatientById(id);
      setPatient(p);
      setEditForm({
        fullName: p.fullName,
        phone: p.phone,
        email: p.email ?? '',
        address: p.address ?? '',
        allergies: p.allergies ?? '',
        chronicConditions: p.chronicConditions ?? '',
        bloodType: p.bloodType ?? '',
        gender: p.gender,
        dateOfBirth: p.dateOfBirth
      });

      const [planRes, tlRes] = await Promise.all([
        clinicApi.getTreatmentPlans({ patientId: id, pageSize: 50 }),
        clinicApi.getPatientTimeline(id)
      ]);
      setPlans(planRes.items);
      setTimeline(tlRes);

      if (canViewClinical) {
        const [ch, recs, rxs, atts, procs] = await Promise.all([
          clinicApi.getPatientDentalChart(id),
          clinicApi.getPatientMedicalRecords(id),
          clinicApi.getPatientPrescriptions(id),
          clinicApi.getAttachments(id),
          clinicApi.getProcedures()
        ]);
        setChart(ch);
        setRecords(recs);
        setPrescriptions(rxs);
        setAttachments(atts);
        setProcedures(procs.items);
        if (procs.items.length > 0 && !selectedProcId) {
          setSelectedProcId(procs.items[0].id);
        }
      }

      if (canViewBilling) {
        const invRes = await clinicApi.getInvoices({ patientId: id, pageSize: 50 });
        setInvoices(invRes.items);
      }
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  useEffect(() => {
    void loadPatientCore();
  }, [id]);

  const handleSavePatientEdit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!id) return;
    setError(null);
    try {
      await clinicApi.updatePatient(id, {
        fullName: editForm.fullName,
        phone: editForm.phone,
        email: editForm.email || undefined,
        dateOfBirth: editForm.dateOfBirth,
        gender: editForm.gender,
        bloodType: editForm.bloodType || undefined,
        address: editForm.address || undefined,
        allergies: canEditAlerts ? (editForm.allergies || undefined) : patient?.allergies || undefined,
        chronicConditions: canEditAlerts ? (editForm.chronicConditions || undefined) : patient?.chronicConditions || undefined
      });
      setEditingPatient(false);
      showToast('Patient profile updated.');
      await loadPatientCore();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleCreateRecord = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!id) return;
    setError(null);
    try {
      await clinicApi.createMedicalRecord({
        patientId: id,
        chiefComplaint,
        examinationFindings: findings || undefined,
        diagnoses: diagTitle
          ? [{ title: diagTitle, fdiToothCode: diagTooth ? Number(diagTooth) : undefined }]
          : undefined,
        finalizeNow
      });
      setChiefComplaint('');
      setFindings('');
      setDiagTitle('');
      setDiagTooth('');
      showToast(finalizeNow ? 'Clinical record created & finalized.' : 'Draft clinical record saved.');
      await loadPatientCore();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleFinalizeRecord = async (recordId: string) => {
    setError(null);
    try {
      await clinicApi.finalizeMedicalRecord(recordId);
      showToast('Medical record finalized and locked.');
      await loadPatientCore();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleAddAddendum = async (recordId: string) => {
    const note = addendumNotes[recordId]?.trim();
    if (!note) return;
    setError(null);
    try {
      await clinicApi.addMedicalAddendum(recordId, note);
      setAddendumNotes((prev) => ({ ...prev, [recordId]: '' }));
      showToast('Clinical addendum appended.');
      await loadPatientCore();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleAddDraftPlanItem = () => {
    if (!selectedProcId) return;
    setDraftItems((prev) => [
      ...prev,
      { procedureId: selectedProcId, fdiCode: planTooth, surfaceCode: planSurface, quantity: 1, discountAmount: 0 }
    ]);
  };

  const handleCreatePlan = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!id) return;
    const itemsToSubmit =
      draftItems.length > 0
        ? draftItems
        : selectedProcId
          ? [{ procedureId: selectedProcId, fdiCode: planTooth, surfaceCode: planSurface, quantity: 1, discountAmount: 0 }]
          : [];
    if (itemsToSubmit.length === 0) return;

    setError(null);
    try {
      await clinicApi.createTreatmentPlan({
        patientId: id,
        title: planTitle,
        initialStatus: 'Approved',
        items: itemsToSubmit.map((it) => ({
          procedureId: it.procedureId,
          fdiCode: it.fdiCode ? Number(it.fdiCode) : undefined,
          surfaceCode: it.surfaceCode || undefined,
          quantity: it.quantity,
          discountAmount: it.discountAmount
        }))
      });
      setPlanTitle('');
      setDraftItems([]);
      showToast('Treatment plan created with snapshotted prices.');
      await loadPatientCore();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleCreateInvoiceFromPlan = async (plan: TreatmentPlan) => {
    if (!id) return;
    const unbilled = plan.items.filter((i) => !i.isBilled && i.status !== 'Cancelled');
    if (unbilled.length === 0) {
      showToast('All active items in this plan are already billed.', 'info');
      return;
    }
    setError(null);
    try {
      await clinicApi.createInvoice({
        patientId: id,
        treatmentPlanId: plan.id,
        invoiceDiscountAmount: 0,
        issueImmediately: true,
        items: unbilled.map((i) => ({ treatmentItemId: i.id, quantity: i.quantity, discountAmount: i.discountAmount }))
      });
      showToast('Invoice issued from treatment plan.');
      await loadPatientCore();
      setTab('billing');
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleCreateRx = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!id) return;
    setError(null);
    try {
      await clinicApi.createPrescription({
        patientId: id,
        items: [{ medicationName: medName, dosage: medDosage, frequency: medFreq, duration: medDuration }]
      });
      setMedName('');
      setMedDosage('');
      showToast('Prescription issued.');
      await loadPatientCore();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleUploadAttachment = async (e: React.ChangeEvent<HTMLInputElement>) => {
    if (!id || !e.target.files?.length) return;
    setError(null);
    try {
      await clinicApi.uploadAttachment(id, e.target.files[0], 'XRay' as AttachmentCategory);
      showToast('File validated and uploaded securely.');
      await loadPatientCore();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  if (!patient) {
    return <div>{error ? <div className="error-banner">{error}</div> : 'Loading patient workspace...'}</div>;
  }

  return (
    <div>
      <div className="card" style={{ marginBottom: '1rem' }}>
        <div className="page-header" style={{ marginBottom: patient.allergies || patient.chronicConditions ? '0.75rem' : 0 }}>
          <div>
            <div style={{ display: 'flex', alignItems: 'center', gap: '0.6rem', flexWrap: 'wrap' }}>
              <h1 className="page-title">{patient.fullName}</h1>
              <span className="badge badge-blue">{patient.patientCode}</span>
              {canEditPatient && (
                <button type="button" className="btn btn-sm no-print" onClick={() => setEditingPatient(true)}>
                  <Edit3 size={13} /> Edit Profile
                </button>
              )}
            </div>
            <div style={{ color: 'var(--text-muted)', fontSize: '0.88rem' }}>
              {patient.gender} · {patient.ageYears} yrs ({patient.dateOfBirth}) · {patient.phone}
            </div>
          </div>
          <div style={{ textAlign: 'right' }}>
            <div className="kpi-label">Outstanding Balance</div>
            <div style={{ fontSize: '1.25rem', fontWeight: 700, color: patient.outstandingBalance > 0 ? '#b91c1c' : '#166534' }}>
              {patient.outstandingBalance.toFixed(2)}
            </div>
          </div>
        </div>

        {(patient.allergies || patient.chronicConditions) && (
          <div className="alert-banner">
            <AlertTriangle size={18} />
            <span>
              Medical Alerts — Allergies: {patient.allergies || 'None'} | Chronic Conditions: {patient.chronicConditions || 'None'}
            </span>
          </div>
        )}
      </div>

      {editingPatient && (
        <div className="modal-backdrop">
          <form onSubmit={handleSavePatientEdit} className="card modal-panel">
            <h3 style={{ marginTop: 0 }}>Edit Patient Profile</h3>
            <div className="form-grid">
              <div>
                <label className="field-label" htmlFor="ep-name">Full Name</label>
                <input id="ep-name" className="input" required value={editForm.fullName} onChange={(e) => setEditForm({ ...editForm, fullName: e.target.value })} />
              </div>
              <div>
                <label className="field-label" htmlFor="ep-phone">Phone</label>
                <input id="ep-phone" className="input" required value={editForm.phone} onChange={(e) => setEditForm({ ...editForm, phone: e.target.value })} />
              </div>
              <div>
                <label className="field-label" htmlFor="ep-email">Email</label>
                <input id="ep-email" type="email" className="input" value={editForm.email} onChange={(e) => setEditForm({ ...editForm, email: e.target.value })} />
              </div>
              <div>
                <label className="field-label" htmlFor="ep-addr">Address</label>
                <input id="ep-addr" className="input" value={editForm.address} onChange={(e) => setEditForm({ ...editForm, address: e.target.value })} />
              </div>
              {canEditAlerts && (
                <>
                  <div>
                    <label className="field-label" htmlFor="ep-all">Allergies (Doctor/Admin)</label>
                    <input id="ep-all" className="input" value={editForm.allergies} onChange={(e) => setEditForm({ ...editForm, allergies: e.target.value })} />
                  </div>
                  <div>
                    <label className="field-label" htmlFor="ep-chr">Chronic Conditions (Doctor/Admin)</label>
                    <input id="ep-chr" className="input" value={editForm.chronicConditions} onChange={(e) => setEditForm({ ...editForm, chronicConditions: e.target.value })} />
                  </div>
                </>
              )}
            </div>
            <div style={{ display: 'flex', gap: '0.5rem', marginTop: '1rem' }}>
              <button type="submit" className="btn btn-primary">Save Changes</button>
              <button type="button" className="btn" onClick={() => setEditingPatient(false)}>Cancel</button>
            </div>
          </form>
        </div>
      )}

      {error && <div className="error-banner">{error}</div>}

      <div className="tabs no-print">
        <button type="button" className={`tab-btn${tab === 'overview' ? ' active' : ''}`} onClick={() => setTab('overview')}>Overview</button>
        <button type="button" className={`tab-btn${tab === 'timeline' ? ' active' : ''}`} onClick={() => setTab('timeline')}>Timeline ({timeline.length})</button>
        {canViewClinical && (
          <button type="button" className={`tab-btn${tab === 'odontogram' ? ' active' : ''}`} onClick={() => setTab('odontogram')}>Dental Chart (FDI)</button>
        )}
        {canViewClinical && (
          <button type="button" className={`tab-btn${tab === 'records' ? ' active' : ''}`} onClick={() => setTab('records')}>Medical Records ({records.length})</button>
        )}
        <button type="button" className={`tab-btn${tab === 'plans' ? ' active' : ''}`} onClick={() => setTab('plans')}>Treatment Plans ({plans.length})</button>
        {canViewClinical && (
          <button type="button" className={`tab-btn${tab === 'prescriptions' ? ' active' : ''}`} onClick={() => setTab('prescriptions')}>Prescriptions ({prescriptions.length})</button>
        )}
        {canViewClinical && (
          <button type="button" className={`tab-btn${tab === 'attachments' ? ' active' : ''}`} onClick={() => setTab('attachments')}>X-Rays &amp; Files ({attachments.length})</button>
        )}
        {canViewBilling && (
          <button type="button" className={`tab-btn${tab === 'billing' ? ' active' : ''}`} onClick={() => setTab('billing')}>Invoices ({invoices.length})</button>
        )}
      </div>

      {tab === 'overview' && (
        <div className="card">
          <h3 style={{ marginTop: 0 }}>Demographics &amp; Summary</h3>
          <div className="form-grid">
            <div><span className="field-label">Email</span>{patient.email || '—'}</div>
            <div><span className="field-label">Address</span>{patient.address || '—'}</div>
            <div><span className="field-label">Blood Type</span>{patient.bloodType || '—'}</div>
            <div><span className="field-label">Emergency Contact</span>{patient.emergencyContactName ? `${patient.emergencyContactName} (${patient.emergencyContactPhone || ''})` : '—'}</div>
            <div><span className="field-label">Total Appointments</span>{patient.totalAppointments}</div>
            <div><span className="field-label">Upcoming Appointments</span>{patient.upcomingAppointments}</div>
            <div><span className="field-label">Active Treatment Plans</span>{patient.activeTreatmentPlans}</div>
          </div>
        </div>
      )}

      {tab === 'timeline' && (
        <div className="card">
          <h3 style={{ marginTop: 0 }}>Chronological Patient Timeline</h3>
          {timeline.length === 0 ? (
            <div style={{ color: 'var(--text-muted)' }}>No recorded events yet.</div>
          ) : (
            <div style={{ display: 'flex', flexDirection: 'column', gap: '0.65rem' }}>
              {timeline.map((ev) => (
                <div key={`${ev.eventType}-${ev.referenceId}`} style={{ padding: '0.65rem 0.85rem', borderLeft: '3px solid var(--primary)', background: 'var(--surface-alt)', borderRadius: '6px' }}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                    <strong>{ev.title}</strong>
                    <span className="badge badge-blue">{ev.eventType}{ev.status ? ` · ${ev.status}` : ''}</span>
                  </div>
                  <div style={{ fontSize: '0.88rem', marginTop: '0.2rem' }}>{ev.summary}</div>
                  <div style={{ fontSize: '0.78rem', color: 'var(--text-muted)', marginTop: '0.2rem' }}>
                    {new Date(ev.occurredAtUtc).toLocaleString()}
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      )}

      {tab === 'odontogram' && chart && (
        <Odontogram
          chart={chart}
          canEdit={isDoctor}
          onUpdated={async () => {
            showToast('Dental chart updated.');
            await loadPatientCore();
          }}
        />
      )}

      {tab === 'records' && canViewClinical && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
          {isDoctor && (
            <form onSubmit={handleCreateRecord} className="card">
              <h3 style={{ marginTop: 0 }}><FilePlus2 size={16} /> New Clinical Record</h3>
              <div className="form-grid">
                <div>
                  <label className="field-label" htmlFor="rec-cc">Chief Complaint *</label>
                  <input id="rec-cc" className="input" required value={chiefComplaint} onChange={(e) => setChiefComplaint(e.target.value)} />
                </div>
                <div>
                  <label className="field-label" htmlFor="rec-find">Examination Findings</label>
                  <input id="rec-find" className="input" value={findings} onChange={(e) => setFindings(e.target.value)} />
                </div>
                <div>
                  <label className="field-label" htmlFor="rec-diag">Primary Diagnosis (optional)</label>
                  <input id="rec-diag" className="input" placeholder="e.g. Dentin caries" value={diagTitle} onChange={(e) => setDiagTitle(e.target.value)} />
                </div>
                <div>
                  <label className="field-label" htmlFor="rec-tooth">FDI Tooth (optional)</label>
                  <input id="rec-tooth" className="input" placeholder="e.g. 36" value={diagTooth} onChange={(e) => setDiagTooth(e.target.value)} />
                </div>
              </div>
              <label style={{ display: 'flex', alignItems: 'center', gap: '0.4rem', marginTop: '0.75rem', fontSize: '0.88rem' }}>
                <input type="checkbox" checked={finalizeNow} onChange={(e) => setFinalizeNow(e.target.checked)} />
                Finalize immediately (locks clinical notes; future updates via addendum)
              </label>
              <button type="submit" className="btn btn-primary" style={{ marginTop: '0.75rem' }}>Save Record</button>
            </form>
          )}

          {records.map((rec) => (
            <div key={rec.id} className="card">
              <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: '0.4rem', gap: '0.5rem', flexWrap: 'wrap' }}>
                <strong>{rec.chiefComplaint}</strong>
                <div style={{ display: 'flex', gap: '0.4rem', alignItems: 'center' }}>
                  <span className={`badge ${rec.isFinalized ? 'badge-blue' : 'badge-amber'}`}>
                    {rec.isFinalized ? 'Finalized (Immutable)' : 'Draft'}
                  </span>
                  {isDoctor && !rec.isFinalized && (
                    <>
                      <button type="button" className="btn btn-sm" onClick={() => setEditDraftRecord(rec)}>
                        <Edit3 size={13} /> Edit Draft
                      </button>
                      <button type="button" className="btn btn-sm btn-primary" onClick={() => handleFinalizeRecord(rec.id)}>
                        <CheckCircle2 size={13} /> Finalize
                      </button>
                    </>
                  )}
                </div>
              </div>
              <div style={{ fontSize: '0.86rem', color: 'var(--text-muted)' }}>
                Dr. {rec.doctorName} · {new Date(rec.createdAtUtc).toLocaleString()}
              </div>
              {rec.examinationFindings && <p style={{ marginBottom: '0.35rem' }}>{rec.examinationFindings}</p>}
              {rec.diagnoses.length > 0 && (
                <div style={{ display: 'flex', gap: '0.35rem', flexWrap: 'wrap', marginTop: '0.4rem' }}>
                  {rec.diagnoses.map((d) => (
                    <span key={d.id} className="badge badge-red">
                      {d.title}{d.fdiToothCode ? ` (#${d.fdiToothCode}${d.surfaceCode ?? ''})` : ''}
                    </span>
                  ))}
                </div>
              )}
              {rec.addenda.length > 0 && (
                <div style={{ marginTop: '0.5rem', paddingTop: '0.5rem', borderTop: '1px solid var(--border)', fontSize: '0.83rem' }}>
                  <strong>Addenda:</strong>
                  {rec.addenda.map((a) => (
                    <div key={a.id}>• {a.note} ({a.doctorName}, {new Date(a.createdAtUtc).toLocaleDateString()})</div>
                  ))}
                </div>
              )}
              {isDoctor && rec.isFinalized && (
                <div style={{ display: 'flex', gap: '0.4rem', marginTop: '0.65rem' }}>
                  <input
                    className="input"
                    placeholder="Append clinical addendum..."
                    value={addendumNotes[rec.id] ?? ''}
                    onChange={(e) => setAddendumNotes((prev) => ({ ...prev, [rec.id]: e.target.value }))}
                  />
                  <button type="button" className="btn btn-sm" onClick={() => handleAddAddendum(rec.id)}>Add Addendum</button>
                </div>
              )}
            </div>
          ))}
        </div>
      )}

      {tab === 'plans' && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
          {isDoctor && (
            <form onSubmit={handleCreatePlan} className="card">
              <h3 style={{ marginTop: 0 }}>Create Treatment Plan</h3>
              <div className="form-grid">
                <div>
                  <label className="field-label" htmlFor="tp-title">Plan Title *</label>
                  <input id="tp-title" className="input" required value={planTitle} onChange={(e) => setPlanTitle(e.target.value)} />
                </div>
                <div>
                  <label className="field-label" htmlFor="tp-proc">Procedure</label>
                  <select id="tp-proc" className="select" value={selectedProcId} onChange={(e) => setSelectedProcId(e.target.value)}>
                    {procedures.map((p) => (
                      <option key={p.id} value={p.id}>{p.code} — {p.name} ({p.defaultPrice})</option>
                    ))}
                  </select>
                </div>
                <div>
                  <label className="field-label" htmlFor="tp-tooth">FDI Tooth</label>
                  <input id="tp-tooth" className="input" value={planTooth} onChange={(e) => setPlanTooth(e.target.value)} />
                </div>
                <div>
                  <label className="field-label" htmlFor="tp-surf">Surface</label>
                  <input id="tp-surf" className="input" value={planSurface} onChange={(e) => setPlanSurface(e.target.value)} />
                </div>
              </div>

              {draftItems.length > 0 && (
                <div style={{ marginTop: '0.75rem', fontSize: '0.84rem' }}>
                  <strong>Queued Items ({draftItems.length}):</strong>{' '}
                  {draftItems.map((di, idx) => {
                    const proc = procedures.find((p) => p.id === di.procedureId);
                    return (
                      <span key={`${di.procedureId}-${idx}`} className="badge badge-blue" style={{ marginRight: '0.35rem' }}>
                        {proc?.name} #{di.fdiCode}{di.surfaceCode}
                      </span>
                    );
                  })}
                </div>
              )}

              <div style={{ display: 'flex', gap: '0.5rem', marginTop: '0.75rem' }}>
                <button type="button" className="btn" onClick={handleAddDraftPlanItem}>
                  <Plus size={15} /> Add Procedure to Plan
                </button>
                <button type="submit" className="btn btn-primary">Save Treatment Plan</button>
              </div>
            </form>
          )}

          {plans.map((plan) => (
            <div key={plan.id} className="card">
              <div className="page-header" style={{ marginBottom: '0.5rem' }}>
                <div>
                  <strong>{plan.title}</strong> <span className="badge badge-blue">{plan.status}</span>
                  <div style={{ fontSize: '0.82rem', color: 'var(--text-muted)' }}>
                    Dr. {plan.doctorName} · Progress: {plan.completionPercentage}% · Est. Total: {plan.estimatedTotal.toFixed(2)}
                  </div>
                </div>
                {canViewBilling && (
                  <button type="button" className="btn btn-sm btn-primary" onClick={() => handleCreateInvoiceFromPlan(plan)}>
                    Issue Invoice for Unbilled Items
                  </button>
                )}
                {isDoctor && plan.status !== 'Completed' && plan.status !== 'Cancelled' && (
                  <div style={{ display: 'flex', gap: '0.35rem', flexWrap: 'wrap' }}>
                    {plan.status !== 'Approved' && (
                      <button
                        type="button"
                        className="btn btn-sm"
                        onClick={() => clinicApi.updateTreatmentPlan(plan.id, {
                          title: plan.title,
                          notes: plan.notes ?? undefined,
                          status: 'Approved' as TreatmentPlanStatus,
                          rowVersion: plan.rowVersion
                        }).then(() => {
                          showToast('Treatment plan approved.');
                          return loadPatientCore();
                        }).catch((e) => setError(extractErrorMessage(e)))}
                      >
                        Approve Plan
                      </button>
                    )}
                    <button
                      type="button"
                      className="btn btn-sm"
                      onClick={() => clinicApi.updateTreatmentPlan(plan.id, {
                        title: plan.title,
                        notes: plan.notes ?? undefined,
                        status: 'Completed' as TreatmentPlanStatus,
                        rowVersion: plan.rowVersion
                      }).then(() => {
                        showToast('Treatment plan marked Completed.');
                        return loadPatientCore();
                      }).catch((e) => setError(extractErrorMessage(e)))}
                    >
                      Complete Plan
                    </button>
                  </div>
                )}
              </div>
              <table>
                <thead>
                  <tr><th>Procedure</th><th>Tooth / Surface</th><th>Unit Snapshot</th><th>Net</th><th>Status</th><th>Action</th></tr>
                </thead>
                <tbody>
                  {plan.items.map((item) => (
                    <tr key={item.id}>
                      <td>{item.procedureName}</td>
                      <td>{item.fdiCode ? `#${item.fdiCode} ${item.surfaceCode || ''}` : 'General'}</td>
                      <td>{item.unitPriceSnapshot.toFixed(2)}</td>
                      <td>{item.netAmount.toFixed(2)}</td>
                      <td>
                        <span className="badge badge-gray">{item.status}</span>{' '}
                        {item.isBilled && <span className="badge badge-green">Billed</span>}
                      </td>
                      <td>
                        {isDoctor && item.status !== 'Completed' && item.status !== 'Cancelled' && (
                          <button
                            type="button"
                            className="btn btn-sm btn-primary"
                            onClick={() => clinicApi.updateTreatmentItemStatus(plan.id, item.id, 'Completed', true).then(() => {
                              showToast('Procedure completed and dental chart updated.');
                              return loadPatientCore();
                            })}
                          >
                            Mark Completed
                          </button>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ))}
        </div>
      )}

      {tab === 'prescriptions' && canViewClinical && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
          {isDoctor && (
            <form onSubmit={handleCreateRx} className="card no-print">
              <h3 style={{ marginTop: 0 }}>Issue Prescription</h3>
              <div className="form-grid">
                <input className="input" required placeholder="Medication (e.g. Amoxicillin)" value={medName} onChange={(e) => setMedName(e.target.value)} />
                <input className="input" required placeholder="Dosage (e.g. 500mg)" value={medDosage} onChange={(e) => setMedDosage(e.target.value)} />
                <input className="input" required placeholder="Frequency" value={medFreq} onChange={(e) => setMedFreq(e.target.value)} />
                <input className="input" required placeholder="Duration" value={medDuration} onChange={(e) => setMedDuration(e.target.value)} />
              </div>
              <button type="submit" className="btn btn-primary" style={{ marginTop: '0.75rem' }}>Issue Prescription</button>
            </form>
          )}
          {prescriptions.map((rx) => (
            <div key={rx.id} className="card">
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                <div style={{ fontWeight: 600 }}>Dr. {rx.doctorName} · {new Date(rx.issuedAtUtc).toLocaleDateString()}</div>
                <button type="button" className="btn btn-sm no-print" onClick={() => window.print()}>Print Rx</button>
              </div>
              {rx.items.map((i) => (
                <div key={i.id} style={{ fontSize: '0.88rem', marginTop: '0.35rem' }}>
                  • <strong>{i.medicationName}</strong> {i.dosage} — {i.frequency} for {i.duration}
                </div>
              ))}
            </div>
          ))}
        </div>
      )}

      {tab === 'attachments' && canViewClinical && (
        <div className="card">
          <label className="btn btn-primary" style={{ marginBottom: '1rem' }}>
            <Upload size={16} /> Upload X-Ray / Document (PNG, JPG, WEBP, PDF)
            <input type="file" accept=".png,.jpg,.jpeg,.webp,.pdf" hidden onChange={handleUploadAttachment} />
          </label>
          <table>
            <thead>
              <tr><th>File</th><th>Category</th><th>Size</th><th>Uploaded</th><th>Actions</th></tr>
            </thead>
            <tbody>
              {attachments.map((a) => (
                <tr key={a.id}>
                  <td>{a.originalFileName}</td>
                  <td><span className="badge badge-blue">{a.category}</span></td>
                  <td>{(a.fileSizeBytes / 1024).toFixed(1)} KB</td>
                  <td>{new Date(a.uploadedAtUtc).toLocaleDateString()}</td>
                  <td style={{ display: 'flex', gap: '0.35rem' }}>
                    <button
                      type="button"
                      className="btn btn-sm"
                      onClick={async () => {
                        if (!id) return;
                        try {
                          const blob = await clinicApi.downloadAttachmentBlob(id, a.id);
                          if (previewFile) URL.revokeObjectURL(previewFile.url);
                          setPreviewFile({
                            url: URL.createObjectURL(blob),
                            title: a.originalFileName,
                            isPdf: a.contentType === 'application/pdf'
                          });
                        } catch (err) {
                          setError(extractErrorMessage(err));
                        }
                      }}
                    >
                      View
                    </button>
                    <button
                      type="button"
                      className="btn btn-sm btn-danger"
                      onClick={async () => {
                        if (!id) return;
                        await clinicApi.deleteAttachment(id, a.id);
                        showToast('Attachment removed.');
                        await loadPatientCore();
                      }}
                    >
                      <Trash2 size={13} />
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
          {previewFile && (
            <div style={{ marginTop: '1rem', paddingTop: '1rem', borderTop: '1px solid var(--border)' }}>
              <div className="page-header" style={{ marginBottom: '0.5rem' }}>
                <strong>Preview: {previewFile.title}</strong>
                <button
                  type="button"
                  className="btn btn-sm"
                  onClick={() => {
                    URL.revokeObjectURL(previewFile.url);
                    setPreviewFile(null);
                  }}
                >
                  Close Viewer
                </button>
              </div>
              {previewFile.isPdf ? (
                <iframe title={previewFile.title} src={previewFile.url} style={{ width: '100%', height: '480px', border: '1px solid var(--border)', borderRadius: '8px' }} />
              ) : (
                <img src={previewFile.url} alt={previewFile.title} style={{ maxWidth: '100%', maxHeight: '420px', borderRadius: '8px', border: '1px solid var(--border)' }} />
              )}
            </div>
          )}
        </div>
      )}

      {tab === 'billing' && canViewBilling && (
        <div className="card table-wrap">
          <div className="page-header" style={{ marginBottom: '0.75rem' }}>
            <h3 style={{ margin: 0 }}>Patient Invoices</h3>
            <button type="button" className="btn btn-sm btn-primary" onClick={() => navigate('/billing')}>
              Open Full Billing Desk
            </button>
          </div>
          <table>
            <thead><tr><th>Invoice #</th><th>Total</th><th>Paid</th><th>Outstanding</th><th>Status</th></tr></thead>
            <tbody>
              {invoices.map((inv) => (
                <tr key={inv.id}>
                  <td><code>{inv.invoiceNumber}</code></td>
                  <td>{inv.totalAmount.toFixed(2)}</td>
                  <td>{inv.paidAmount.toFixed(2)}</td>
                  <td style={{ fontWeight: 700 }}>{inv.outstandingBalance.toFixed(2)}</td>
                  <td><span className="badge badge-blue">{inv.status}</span></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {editDraftRecord && (
        <div className="modal-backdrop">
          <form
            className="card modal-panel"
            onSubmit={async (e) => {
              e.preventDefault();
              setError(null);
              try {
                await clinicApi.updateMedicalRecord(editDraftRecord.id, {
                  chiefComplaint: editDraftRecord.chiefComplaint,
                  examinationFindings: editDraftRecord.examinationFindings ?? undefined,
                  clinicalNotes: editDraftRecord.clinicalNotes ?? undefined,
                  rowVersion: editDraftRecord.rowVersion
                });
                setEditDraftRecord(null);
                showToast('Draft medical record updated.');
                await loadPatientCore();
              } catch (err) {
                setError(extractErrorMessage(err));
              }
            }}
          >
            <h3 style={{ marginTop: 0 }}>Edit Draft Medical Record</h3>
            <div style={{ display: 'flex', flexDirection: 'column', gap: '0.65rem' }}>
              <div>
                <label className="field-label" htmlFor="ed-cc">Chief Complaint</label>
                <input id="ed-cc" className="input" required value={editDraftRecord.chiefComplaint} onChange={(e) => setEditDraftRecord({ ...editDraftRecord, chiefComplaint: e.target.value })} />
              </div>
              <div>
                <label className="field-label" htmlFor="ed-find">Examination Findings</label>
                <textarea id="ed-find" className="textarea" rows={3} value={editDraftRecord.examinationFindings ?? ''} onChange={(e) => setEditDraftRecord({ ...editDraftRecord, examinationFindings: e.target.value })} />
              </div>
              <div>
                <label className="field-label" htmlFor="ed-notes">Clinical Notes</label>
                <textarea id="ed-notes" className="textarea" rows={3} value={editDraftRecord.clinicalNotes ?? ''} onChange={(e) => setEditDraftRecord({ ...editDraftRecord, clinicalNotes: e.target.value })} />
              </div>
            </div>
            <div style={{ display: 'flex', gap: '0.5rem', marginTop: '0.85rem' }}>
              <button type="submit" className="btn btn-primary">Save Draft</button>
              <button type="button" className="btn" onClick={() => setEditDraftRecord(null)}>Cancel</button>
            </div>
          </form>
        </div>
      )}
    </div>
  );
};
