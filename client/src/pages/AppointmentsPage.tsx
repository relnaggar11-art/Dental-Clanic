import React, { useEffect, useState } from 'react';
import { Calendar, CalendarPlus, List } from 'lucide-react';
import { clinicApi } from '../api/clinicApi';
import { extractErrorMessage } from '../api/http';
import { useAuth } from '../context/AuthContext';
import { useToast } from '../context/ToastContext';
import type { Appointment, AppointmentReminder, AppointmentStatus, Doctor, PatientListItem, TimeSlot } from '../types/api';

function statusBadgeClass(status: AppointmentStatus): string {
  switch (status) {
    case 'CheckedIn':
      return 'badge-amber';
    case 'Completed':
      return 'badge-green';
    case 'Cancelled':
      return 'badge-gray';
    case 'NoShow':
      return 'badge-red';
    default:
      return 'badge-blue';
  }
}

export const AppointmentsPage: React.FC = () => {
  const { hasRole } = useAuth();
  const { showToast } = useToast();

  const [viewMode, setViewMode] = useState<'calendar' | 'list'>('calendar');
  const [appointments, setAppointments] = useState<Appointment[]>([]);
  const [reminders, setReminders] = useState<AppointmentReminder[]>([]);
  const [doctors, setDoctors] = useState<Doctor[]>([]);
  const [patients, setPatients] = useState<PatientListItem[]>([]);
  const [slots, setSlots] = useState<TimeSlot[]>([]);

  const [filterDate, setFilterDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [filterStatus, setFilterStatus] = useState<string>('');
  const [filterDoctorId, setFilterDoctorId] = useState<string>('');

  const [doctorId, setDoctorId] = useState('');
  const [patientId, setPatientId] = useState('');
  const [durationMinutes, setDurationMinutes] = useState(30);
  const [selectedSlot, setSelectedSlot] = useState('');
  const [reason, setReason] = useState('');

  // Reschedule modal
  const [rescheduleTarget, setRescheduleTarget] = useState<Appointment | null>(null);
  const [rescheduleStart, setRescheduleStart] = useState('');
  const [rescheduleDuration, setRescheduleDuration] = useState(30);

  const [error, setError] = useState<string | null>(null);
  const canBook = hasRole('Admin', 'Receptionist');

  const loadData = async (dateStr = filterDate, st = filterStatus, docFilter = filterDoctorId) => {
    setError(null);
    try {
      const fromUtc = `${dateStr}T00:00:00Z`;
      const toUtc = `${dateStr}T23:59:59Z`;

      const [apts, docs, pats] = await Promise.all([
        clinicApi.getAppointments({
          pageSize: 100,
          fromUtc: viewMode === 'calendar' ? fromUtc : undefined,
          toUtc: viewMode === 'calendar' ? toUtc : undefined,
          doctorId: docFilter || undefined,
          status: st ? (st as AppointmentStatus) : undefined
        }),
        clinicApi.getDoctors({ isActive: true, pageSize: 50 }),
        clinicApi.getPatients({ pageSize: 100 })
      ]);
      setAppointments(apts.items);
      setDoctors(docs.items);
      setPatients(pats.items);
      if (docs.items.length > 0 && !doctorId) setDoctorId(docs.items[0].id);
      if (pats.items.length > 0 && !patientId) setPatientId(pats.items[0].id);

      if (canBook) {
        const rem = await clinicApi.getUpcomingReminders(24);
        setReminders(rem);
      }
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  useEffect(() => {
    void loadData(filterDate, filterStatus, filterDoctorId);
  }, [viewMode, filterDate, filterStatus, filterDoctorId]);

  useEffect(() => {
    if (!doctorId || !filterDate) return;
    clinicApi.getDoctorAvailability(doctorId, filterDate, durationMinutes)
      .then((res) => {
        setSlots(res.availableSlots);
        setSelectedSlot(res.availableSlots[0]?.startTimeUtc ?? '');
      })
      .catch(() => setSlots([]));
  }, [doctorId, filterDate, durationMinutes]);

  const handleBook = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedSlot) return;
    setError(null);
    try {
      await clinicApi.createAppointment({
        patientId,
        doctorId,
        startTimeUtc: selectedSlot,
        durationMinutes,
        reason: reason || undefined
      });
      setReason('');
      showToast('Appointment booked successfully.');
      await loadData(filterDate, filterStatus);
      const avail = await clinicApi.getDoctorAvailability(doctorId, filterDate, durationMinutes);
      setSlots(avail.availableSlots);
      setSelectedSlot(avail.availableSlots[0]?.startTimeUtc ?? '');
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleStatus = async (apt: Appointment, status: AppointmentStatus) => {
    setError(null);
    let cancelReason: string | undefined;
    if (status === 'Cancelled') {
      const promptReason = window.prompt('Enter cancellation reason:', 'Cancelled at clinic desk');
      if (promptReason === null) return;
      cancelReason = promptReason.trim() || 'Cancelled at clinic desk';
    }
    try {
      await clinicApi.updateAppointmentStatus(apt.id, status, apt.rowVersion, cancelReason);
      showToast(`Appointment marked ${status}.`);
      await loadData(filterDate, filterStatus, filterDoctorId);
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleReschedule = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!rescheduleTarget || !rescheduleStart) return;
    setError(null);
    try {
      await clinicApi.rescheduleAppointment(rescheduleTarget.id, {
        startTimeUtc: new Date(rescheduleStart).toISOString(),
        durationMinutes: rescheduleDuration,
        rowVersion: rescheduleTarget.rowVersion
      });
      setRescheduleTarget(null);
      showToast('Appointment rescheduled.');
      await loadData(filterDate, filterStatus);
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  return (
    <div>
      <div className="page-header">
        <h1 className="page-title">Appointments &amp; Availability</h1>
        <div style={{ display: 'flex', gap: '0.45rem' }}>
          <button type="button" className={`btn btn-sm${viewMode === 'calendar' ? ' btn-primary' : ''}`} onClick={() => setViewMode('calendar')}>
            <Calendar size={14} /> Doctor Columns
          </button>
          <button type="button" className={`btn btn-sm${viewMode === 'list' ? ' btn-primary' : ''}`} onClick={() => setViewMode('list')}>
            <List size={14} /> List View
          </button>
        </div>
      </div>

      {error && <div className="error-banner">{error}</div>}

      {canBook && (
        <form onSubmit={handleBook} className="card" style={{ marginBottom: '1rem' }}>
          <h3 style={{ marginTop: 0 }}><CalendarPlus size={16} /> Book Appointment</h3>
          <div className="form-grid">
            <div>
              <label className="field-label" htmlFor="apt-patient">Patient</label>
              <select id="apt-patient" className="select" value={patientId} onChange={(e) => setPatientId(e.target.value)}>
                {patients.map((p) => <option key={p.id} value={p.id}>{p.patientCode} — {p.fullName}</option>)}
              </select>
            </div>
            <div>
              <label className="field-label" htmlFor="apt-doctor">Doctor</label>
              <select id="apt-doctor" className="select" value={doctorId} onChange={(e) => setDoctorId(e.target.value)}>
                {doctors.map((d) => <option key={d.id} value={d.id}>{d.fullName} ({d.specialization})</option>)}
              </select>
            </div>
            <div>
              <label className="field-label" htmlFor="apt-date">Date</label>
              <input id="apt-date" type="date" className="input" value={filterDate} onChange={(e) => setFilterDate(e.target.value)} />
            </div>
            <div>
              <label className="field-label" htmlFor="apt-dur">Duration</label>
              <select id="apt-dur" className="select" value={durationMinutes} onChange={(e) => setDurationMinutes(Number(e.target.value))}>
                <option value={15}>15 min</option>
                <option value={30}>30 min</option>
                <option value={45}>45 min</option>
                <option value={60}>60 min</option>
              </select>
            </div>
            <div>
              <label className="field-label" htmlFor="apt-slot">Available Slots</label>
              <select id="apt-slot" className="select" value={selectedSlot} onChange={(e) => setSelectedSlot(e.target.value)}>
                {slots.length === 0 && <option value="">No open slots on this date</option>}
                {slots.map((s) => (
                  <option key={s.startTimeUtc} value={s.startTimeUtc}>
                    {new Date(s.startTimeUtc).toISOString().slice(11, 16)} UTC
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="field-label" htmlFor="apt-reason">Reason</label>
              <input id="apt-reason" className="input" value={reason} onChange={(e) => setReason(e.target.value)} />
            </div>
          </div>
          <button type="submit" className="btn btn-primary" disabled={!selectedSlot} style={{ marginTop: '0.85rem' }}>
            Book Slot
          </button>
        </form>
      )}

      <div className="card" style={{ marginBottom: '1rem', display: 'flex', gap: '0.75rem', alignItems: 'center', flexWrap: 'wrap' }}>
        <div>
          <label className="field-label" htmlFor="flt-date">Filter Date</label>
          <input id="flt-date" type="date" className="input" value={filterDate} onChange={(e) => setFilterDate(e.target.value)} />
        </div>
        <div>
          <label className="field-label" htmlFor="flt-status">Filter Status</label>
          <select id="flt-status" className="select" value={filterStatus} onChange={(e) => setFilterStatus(e.target.value)}>
            <option value="">All Statuses</option>
            <option value="Scheduled">Scheduled</option>
            <option value="Confirmed">Confirmed</option>
            <option value="CheckedIn">CheckedIn</option>
            <option value="Completed">Completed</option>
            <option value="Cancelled">Cancelled</option>
            <option value="NoShow">NoShow</option>
          </select>
        </div>
        <div>
          <label className="field-label" htmlFor="flt-doc">Filter Doctor</label>
          <select id="flt-doc" className="select" value={filterDoctorId} onChange={(e) => setFilterDoctorId(e.target.value)}>
            <option value="">All Doctors</option>
            {doctors.map((d) => <option key={d.id} value={d.id}>{d.fullName}</option>)}
          </select>
        </div>
      </div>

      {viewMode === 'calendar' ? (
        <div className="calendar-grid">
          {doctors.map((doc) => {
            const docApts = appointments.filter((a) => a.doctorId === doc.id);
            return (
              <div key={doc.id} className="calendar-col">
                <div style={{ fontWeight: 700, borderBottom: '1px solid var(--border)', paddingBottom: '0.45rem' }}>
                  {doc.fullName}
                  <div style={{ fontSize: '0.78rem', color: 'var(--text-muted)', fontWeight: 400 }}>{doc.specialization}</div>
                </div>
                {docApts.length === 0 ? (
                  <div style={{ fontSize: '0.82rem', color: 'var(--text-muted)' }}>No appointments on {filterDate}.</div>
                ) : (
                  docApts.map((apt) => (
                    <div key={apt.id} className="calendar-slot-card">
                      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                        <strong>{new Date(apt.startTimeUtc).toISOString().slice(11, 16)}–{new Date(apt.endTimeUtc).toISOString().slice(11, 16)}</strong>
                        <span className={`badge ${statusBadgeClass(apt.status)}`}>{apt.status}</span>
                      </div>
                      <div style={{ fontWeight: 600, marginTop: '0.2rem' }}>{apt.patientName}</div>
                      {apt.reason && <div style={{ color: 'var(--text-muted)' }}>{apt.reason}</div>}
                      <div style={{ display: 'flex', gap: '0.25rem', flexWrap: 'wrap', marginTop: '0.45rem' }}>
                        {canBook && apt.status === 'Scheduled' && (
                          <button type="button" className="btn btn-sm" onClick={() => handleStatus(apt, 'Confirmed')}>Confirm</button>
                        )}
                        {canBook && (apt.status === 'Scheduled' || apt.status === 'Confirmed') && (
                          <button type="button" className="btn btn-sm btn-primary" onClick={() => handleStatus(apt, 'CheckedIn')}>Check In</button>
                        )}
                        {apt.status === 'CheckedIn' && (
                          <button type="button" className="btn btn-sm btn-primary" onClick={() => handleStatus(apt, 'Completed')}>Complete</button>
                        )}
                        {canBook && (apt.status === 'Scheduled' || apt.status === 'Confirmed') && (
                          <button
                            type="button"
                            className="btn btn-sm"
                            onClick={() => {
                              setRescheduleTarget(apt);
                              setRescheduleStart(new Date(apt.startTimeUtc).toISOString().slice(0, 16));
                              setRescheduleDuration(apt.durationMinutes);
                            }}
                          >
                            Reschedule
                          </button>
                        )}
                      </div>
                    </div>
                  ))
                )}
              </div>
            );
          })}
        </div>
      ) : (
        <div className="card table-wrap">
          <table>
            <thead>
              <tr><th>Time (UTC)</th><th>Patient</th><th>Doctor</th><th>Status</th><th>Actions</th></tr>
            </thead>
            <tbody>
              {appointments.map((apt) => (
                <tr key={apt.id}>
                  <td>{new Date(apt.startTimeUtc).toLocaleString()} ({apt.durationMinutes}m)</td>
                  <td>{apt.patientName} <span style={{ color: 'var(--text-muted)' }}>({apt.patientCode})</span></td>
                  <td>{apt.doctorName}</td>
                  <td><span className={`badge ${statusBadgeClass(apt.status)}`}>{apt.status}</span></td>
                  <td style={{ display: 'flex', gap: '0.35rem', flexWrap: 'wrap' }}>
                    {canBook && apt.status === 'Scheduled' && (
                      <button type="button" className="btn btn-sm" onClick={() => handleStatus(apt, 'Confirmed')}>Confirm</button>
                    )}
                    {canBook && (apt.status === 'Scheduled' || apt.status === 'Confirmed') && (
                      <button type="button" className="btn btn-sm btn-primary" onClick={() => handleStatus(apt, 'CheckedIn')}>Check In</button>
                    )}
                    {apt.status === 'CheckedIn' && (
                      <button type="button" className="btn btn-sm btn-primary" onClick={() => handleStatus(apt, 'Completed')}>Complete</button>
                    )}
                    {canBook && (apt.status === 'Scheduled' || apt.status === 'Confirmed') && (
                      <>
                        <button
                          type="button"
                          className="btn btn-sm"
                          onClick={() => {
                            setRescheduleTarget(apt);
                            setRescheduleStart(new Date(apt.startTimeUtc).toISOString().slice(0, 16));
                            setRescheduleDuration(apt.durationMinutes);
                          }}
                        >
                          Reschedule
                        </button>
                        <button type="button" className="btn btn-sm" onClick={() => handleStatus(apt, 'NoShow')}>No-Show</button>
                      </>
                    )}
                    {canBook && (apt.status === 'Scheduled' || apt.status === 'Confirmed' || apt.status === 'CheckedIn') && (
                      <button type="button" className="btn btn-sm btn-danger" onClick={() => handleStatus(apt, 'Cancelled')}>Cancel</button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {rescheduleTarget && (
        <div className="modal-backdrop">
          <form onSubmit={handleReschedule} className="card modal-panel">
            <h3 style={{ marginTop: 0 }}>Reschedule — {rescheduleTarget.patientName}</h3>
            <div className="form-grid">
              <div>
                <label className="field-label" htmlFor="rs-start">New Start (UTC)</label>
                <input id="rs-start" type="datetime-local" className="input" required value={rescheduleStart} onChange={(e) => setRescheduleStart(e.target.value)} />
              </div>
              <div>
                <label className="field-label" htmlFor="rs-dur">Duration (min)</label>
                <input id="rs-dur" type="number" min={10} max={240} className="input" value={rescheduleDuration} onChange={(e) => setRescheduleDuration(Number(e.target.value))} />
              </div>
            </div>
            <div style={{ display: 'flex', gap: '0.5rem', marginTop: '1rem' }}>
              <button type="submit" className="btn btn-primary">Confirm Reschedule</button>
              <button type="button" className="btn" onClick={() => setRescheduleTarget(null)}>Cancel</button>
            </div>
          </form>
        </div>
      )}

      {canBook && reminders.length > 0 && (
        <div className="card" style={{ marginTop: '1rem' }}>
          <h3 style={{ marginTop: 0 }}>Upcoming 24h Appointment Reminders ({reminders.length})</h3>
          <div style={{ display: 'flex', flexDirection: 'column', gap: '0.5rem' }}>
            {reminders.map((r) => (
              <div key={r.appointmentId} style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.75rem', padding: '0.55rem 0.75rem', background: 'var(--surface-alt)', borderRadius: '8px', flexWrap: 'wrap' }}>
                <div style={{ fontSize: '0.86rem' }}>
                  <strong>{r.patientName}</strong> ({r.patientPhone}) — {r.suggestedMessage}
                </div>
                <a
                  className="btn btn-sm btn-primary"
                  target="_blank"
                  rel="noreferrer"
                  href={`https://wa.me/${r.patientPhone.replace(/[^0-9]/g, '')}?text=${encodeURIComponent(r.suggestedMessage)}`}
                >
                  WhatsApp Reminder
                </a>
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
};
