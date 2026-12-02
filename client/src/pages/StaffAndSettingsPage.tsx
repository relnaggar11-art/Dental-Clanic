import React, { useEffect, useState } from 'react';
import { clinicApi } from '../api/clinicApi';
import { extractErrorMessage } from '../api/http';
import { useAuth } from '../context/AuthContext';
import { useToast } from '../context/ToastContext';
import type { AuditLogEntry, ClinicRole, ClinicSettings, Doctor, DoctorTimeOff, Employee, Procedure, UserSummary } from '../types/api';

const DAYS_OF_WEEK = ['Saturday', 'Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday'];

export const StaffAndSettingsPage: React.FC = () => {
  const { user, hasRole } = useAuth();
  const { showToast } = useToast();
  const isAdmin = hasRole('Admin');
  const isDoctor = hasRole('Doctor');

  const [doctors, setDoctors] = useState<Doctor[]>([]);
  const [users, setUsers] = useState<UserSummary[]>([]);
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [procedures, setProcedures] = useState<Procedure[]>([]);
  const [timeOffs, setTimeOffs] = useState<DoctorTimeOff[]>([]);
  const [settings, setSettings] = useState<ClinicSettings | null>(null);
  const [auditLogs, setAuditLogs] = useState<AuditLogEntry[]>([]);
  const [error, setError] = useState<string | null>(null);

  // New Doctor Form
  const [docName, setDocName] = useState('');
  const [docEmail, setDocEmail] = useState('');
  const [docUser, setDocUser] = useState('');
  const [docPass, setDocPass] = useState('');
  const [docSpec, setDocSpec] = useState('');
  const [docLicense, setDocLicense] = useState('');
  const [docFee, setDocFee] = useState('300');

  // Schedule & Time Off
  const [schedDoctorId, setSchedDoctorId] = useState('');
  const [schedDay, setSchedDay] = useState('Sunday');
  const [schedStart, setSchedStart] = useState('09:00');
  const [schedEnd, setSchedEnd] = useState('17:00');
  const [timeOffStart, setTimeOffStart] = useState('');
  const [timeOffEnd, setTimeOffEnd] = useState('');
  const [timeOffReason, setTimeOffReason] = useState('');

  // New Employee Form
  const [empName, setEmpName] = useState('');
  const [empEmail, setEmpEmail] = useState('');
  const [empUser, setEmpUser] = useState('');
  const [empPass, setEmpPass] = useState('');
  const [empRole, setEmpRole] = useState<ClinicRole>('Receptionist');
  const [empTitle, setEmpTitle] = useState('Front Desk Coordinator');
  const [empSalary, setEmpSalary] = useState('8000');

  // Reset Password Modal
  const [resetTarget, setResetTarget] = useState<UserSummary | null>(null);
  const [resetNewPassword, setResetNewPassword] = useState('');

  // Edit Doctor & Edit Procedure & Edit Employee Modals
  const [editDoctor, setEditDoctor] = useState<Doctor | null>(null);
  const [editProc, setEditProc] = useState<Procedure | null>(null);
  const [editEmployee, setEditEmployee] = useState<Employee | null>(null);
  const [auditSearch, setAuditSearch] = useState('');

  // New Procedure
  const [procCode, setProcCode] = useState('');
  const [procName, setProcName] = useState('');
  const [procCat, setProcCat] = useState('Restorative');
  const [procPrice, setProcPrice] = useState('500');

  const loadAll = async () => {
    setError(null);
    try {
      const [docRes, procRes] = await Promise.all([
        clinicApi.getDoctors({ pageSize: 50 }),
        clinicApi.getProcedures()
      ]);
      setDoctors(docRes.items);
      setProcedures(procRes.items);
      const activeDocId = schedDoctorId || user?.doctorId || docRes.items[0]?.id || '';
      if (activeDocId && !schedDoctorId) setSchedDoctorId(activeDocId);

      if (activeDocId) {
        const toList = await clinicApi.getDoctorTimeOffs(activeDocId);
        setTimeOffs(toList);
      }

      if (isAdmin) {
        const [userRes, empRes, cfgRes, auditRes] = await Promise.all([
          clinicApi.getUsers({ pageSize: 50 }),
          clinicApi.getEmployees({ pageSize: 50 }),
          clinicApi.getClinicSettings(),
          clinicApi.getAuditLogs({ pageSize: 20 })
        ]);
        setUsers(userRes.items);
        setEmployees(empRes.items);
        setSettings(cfgRes);
        setAuditLogs(auditRes.items);
      }
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  useEffect(() => {
    void loadAll();
  }, []);

  useEffect(() => {
    if (!schedDoctorId) return;
    clinicApi.getDoctorTimeOffs(schedDoctorId).then(setTimeOffs).catch(() => setTimeOffs([]));
  }, [schedDoctorId]);

  const handleCreateDoctor = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    try {
      await clinicApi.createDoctor({
        fullName: docName,
        email: docEmail,
        userName: docUser,
        password: docPass,
        specialization: docSpec,
        licenseNumber: docLicense,
        consultationFee: Number(docFee)
      });
      setDocName('');
      setDocEmail('');
      setDocUser('');
      setDocPass('');
      setDocSpec('');
      setDocLicense('');
      showToast('Doctor created successfully.');
      await loadAll();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleSaveSchedule = async (e: React.FormEvent) => {
    e.preventDefault();
    const targetDoc = doctors.find((d) => d.id === schedDoctorId);
    if (!targetDoc) return;
    setError(null);
    try {
      const remaining = targetDoc.schedules.filter((s) => s.dayOfWeek !== schedDay);
      await clinicApi.updateDoctorSchedules(schedDoctorId, [
        ...remaining,
        { dayOfWeek: schedDay, startTime: `${schedStart}:00`, endTime: `${schedEnd}:00`, slotDurationMinutes: 30, isActive: true }
      ]);
      showToast(`Updated ${schedDay} schedule for ${targetDoc.fullName}.`);
      await loadAll();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleAddTimeOff = async (e: React.FormEvent) => {
    e.preventDefault();
    const targetId = isDoctor && user?.doctorId ? user.doctorId : schedDoctorId;
    if (!targetId || !timeOffStart || !timeOffEnd) return;
    setError(null);
    try {
      await clinicApi.addDoctorTimeOff(targetId, {
        startDateTimeUtc: new Date(timeOffStart).toISOString(),
        endDateTimeUtc: new Date(timeOffEnd).toISOString(),
        reason: timeOffReason || undefined
      });
      setTimeOffReason('');
      showToast('Time-off block recorded.');
      await loadAll();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleCreateEmployee = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    try {
      await clinicApi.createEmployee({
        fullName: empName,
        email: empEmail,
        userName: empUser,
        password: empPass,
        role: empRole,
        jobTitle: empTitle,
        hireDate: new Date().toISOString().slice(0, 10),
        baseSalary: Number(empSalary)
      });
      setEmpName('');
      setEmpEmail('');
      setEmpUser('');
      setEmpPass('');
      showToast('Employee and user account created.');
      await loadAll();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleResetPassword = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!resetTarget || !resetNewPassword) return;
    setError(null);
    try {
      await clinicApi.resetUserPassword(resetTarget.id, resetNewPassword);
      setResetTarget(null);
      setResetNewPassword('');
      showToast(`Password reset for ${resetTarget.fullName}.`);
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleCreateProcedure = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    try {
      await clinicApi.createProcedure({
        code: procCode,
        name: procName,
        category: procCat,
        defaultPrice: Number(procPrice),
        estimatedMinutes: 30,
        requiresTooth: true
      });
      setProcCode('');
      setProcName('');
      showToast('Procedure added to catalog.');
      await loadAll();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <div className="page-header">
        <h1 className="page-title">Clinic Staff, Schedules &amp; Catalog</h1>
      </div>

      {error && <div className="error-banner">{error}</div>}

      <div className="card table-wrap">
        <h3 style={{ marginTop: 0 }}>Doctors &amp; Working Schedules</h3>
        <table>
          <thead>
            <tr><th>Name</th><th>Specialization</th><th>License</th><th>Fee</th><th>Weekly Schedule</th>{isAdmin && <th>Edit</th>}</tr>
          </thead>
          <tbody>
            {doctors.map((d) => (
              <tr key={d.id}>
                <td style={{ fontWeight: 600 }}>{d.fullName} {!d.isActive && <span className="badge badge-gray">Inactive</span>}</td>
                <td>{d.specialization}</td>
                <td><code>{d.licenseNumber}</code></td>
                <td>{d.consultationFee.toFixed(2)}</td>
                <td>
                  {d.schedules.length === 0
                    ? 'No schedule configured'
                    : d.schedules.map((s) => `${s.dayOfWeek} ${s.startTime.slice(0, 5)}-${s.endTime.slice(0, 5)}`).join(', ')}
                </td>
                {isAdmin && (
                  <td>
                    <button type="button" className="btn btn-sm" onClick={() => setEditDoctor(d)}>Edit</button>
                  </td>
                )}
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {isAdmin && (
        <div className="form-grid" style={{ gridTemplateColumns: 'repeat(auto-fit, minmax(320px, 1fr))' }}>
          <form onSubmit={handleCreateDoctor} className="card">
            <h3 style={{ marginTop: 0 }}>Add Doctor</h3>
            <div style={{ display: 'flex', flexDirection: 'column', gap: '0.55rem' }}>
              <input className="input" required placeholder="Full Name" value={docName} onChange={(e) => setDocName(e.target.value)} />
              <input className="input" required type="email" placeholder="Email" value={docEmail} onChange={(e) => setDocEmail(e.target.value)} />
              <input className="input" required placeholder="Username" value={docUser} onChange={(e) => setDocUser(e.target.value)} />
              <input className="input" required type="password" placeholder="Password (min 8 chars)" value={docPass} onChange={(e) => setDocPass(e.target.value)} />
              <input className="input" required placeholder="Specialization" value={docSpec} onChange={(e) => setDocSpec(e.target.value)} />
              <input className="input" required placeholder="License Number" value={docLicense} onChange={(e) => setDocLicense(e.target.value)} />
              <input className="input" required type="number" placeholder="Consultation Fee" value={docFee} onChange={(e) => setDocFee(e.target.value)} />
              <button type="submit" className="btn btn-primary">Create Doctor</button>
            </div>
          </form>

          <form onSubmit={handleSaveSchedule} className="card">
            <h3 style={{ marginTop: 0 }}>Set Doctor Working Day</h3>
            <div style={{ display: 'flex', flexDirection: 'column', gap: '0.55rem' }}>
              <select className="select" value={schedDoctorId} onChange={(e) => setSchedDoctorId(e.target.value)}>
                {doctors.map((d) => <option key={d.id} value={d.id}>{d.fullName}</option>)}
              </select>
              <select className="select" value={schedDay} onChange={(e) => setSchedDay(e.target.value)}>
                {DAYS_OF_WEEK.map((day) => <option key={day} value={day}>{day}</option>)}
              </select>
              <div className="form-grid" style={{ gridTemplateColumns: '1fr 1fr' }}>
                <input type="time" className="input" value={schedStart} onChange={(e) => setSchedStart(e.target.value)} />
                <input type="time" className="input" value={schedEnd} onChange={(e) => setSchedEnd(e.target.value)} />
              </div>
              <button type="submit" className="btn btn-primary">Save Working Hours</button>
            </div>
          </form>
        </div>
      )}

      {(isAdmin || isDoctor) && (
        <div className="card">
          <form onSubmit={handleAddTimeOff}>
            <h3 style={{ marginTop: 0 }}>Doctor Time Off</h3>
            <div className="form-grid">
              {isAdmin && (
                <div>
                  <label className="field-label" htmlFor="to-doc">Doctor</label>
                  <select id="to-doc" className="select" value={schedDoctorId} onChange={(e) => setSchedDoctorId(e.target.value)}>
                    {doctors.map((d) => <option key={d.id} value={d.id}>{d.fullName}</option>)}
                  </select>
                </div>
              )}
              <div>
                <label className="field-label" htmlFor="to-start">Start</label>
                <input id="to-start" type="datetime-local" className="input" required value={timeOffStart} onChange={(e) => setTimeOffStart(e.target.value)} />
              </div>
              <div>
                <label className="field-label" htmlFor="to-end">End</label>
                <input id="to-end" type="datetime-local" className="input" required value={timeOffEnd} onChange={(e) => setTimeOffEnd(e.target.value)} />
              </div>
              <div>
                <label className="field-label" htmlFor="to-reason">Reason</label>
                <input id="to-reason" className="input" value={timeOffReason} onChange={(e) => setTimeOffReason(e.target.value)} />
              </div>
            </div>
            <button type="submit" className="btn btn-primary" style={{ marginTop: '0.75rem' }}>Add Time Off</button>
          </form>

          {timeOffs.length > 0 && (
            <div style={{ marginTop: '0.85rem', fontSize: '0.84rem' }}>
              <strong>Scheduled Time-Off Blocks:</strong>
              {timeOffs.map((t) => (
                <div key={t.id}>
                  • {new Date(t.startDateTimeUtc).toLocaleString()} → {new Date(t.endDateTimeUtc).toLocaleString()} {t.reason ? `(${t.reason})` : ''}
                </div>
              ))}
            </div>
          )}
        </div>
      )}

      {isAdmin && (
        <div className="form-grid" style={{ gridTemplateColumns: 'repeat(auto-fit, minmax(340px, 1fr))' }}>
          <div className="card table-wrap">
            <h3 style={{ marginTop: 0 }}>Employees &amp; Staff Accounts ({employees.length})</h3>
            <form onSubmit={handleCreateEmployee} style={{ display: 'flex', flexDirection: 'column', gap: '0.45rem', marginBottom: '1rem' }}>
              <input className="input" required placeholder="Full Name" value={empName} onChange={(e) => setEmpName(e.target.value)} />
              <input className="input" required type="email" placeholder="Email" value={empEmail} onChange={(e) => setEmpEmail(e.target.value)} />
              <input className="input" required placeholder="Username" value={empUser} onChange={(e) => setEmpUser(e.target.value)} />
              <input className="input" required type="password" placeholder="Password" value={empPass} onChange={(e) => setEmpPass(e.target.value)} />
              <select className="select" value={empRole} onChange={(e) => setEmpRole(e.target.value as ClinicRole)}>
                <option value="Receptionist">Receptionist</option>
                <option value="Accountant">Accountant</option>
                <option value="Admin">Admin</option>
              </select>
              <input className="input" required placeholder="Job Title" value={empTitle} onChange={(e) => setEmpTitle(e.target.value)} />
              <input className="input" required type="number" placeholder="Base Salary" value={empSalary} onChange={(e) => setEmpSalary(e.target.value)} />
              <button type="submit" className="btn btn-primary">Create Employee</button>
            </form>
            <table>
              <thead><tr><th>Name</th><th>Role</th><th>Status</th><th>Actions</th></tr></thead>
              <tbody>
                {users.map((u) => (
                  <tr key={u.id}>
                    <td>{u.fullName}</td>
                    <td>{u.role}</td>
                    <td><span className={`badge ${u.isActive ? 'badge-green' : 'badge-gray'}`}>{u.isActive ? 'Active' : 'Inactive'}</span></td>
                    <td style={{ display: 'flex', gap: '0.3rem', flexWrap: 'wrap' }}>
                      {u.id !== user?.id && (
                        <button
                          type="button"
                          className="btn btn-sm"
                          onClick={() => clinicApi.setUserActiveStatus(u.id, !u.isActive).then(() => {
                            showToast('User status updated.');
                            return loadAll();
                          }).catch((e) => setError(extractErrorMessage(e)))}
                        >
                          {u.isActive ? 'Deactivate' : 'Activate'}
                        </button>
                      )}
                      <button type="button" className="btn btn-sm" onClick={() => setResetTarget(u)}>Reset PW</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="card table-wrap">
            <h3 style={{ marginTop: 0 }}>Procedure Catalog ({procedures.length})</h3>
            <form onSubmit={handleCreateProcedure} style={{ display: 'flex', flexDirection: 'column', gap: '0.45rem', marginBottom: '1rem' }}>
              <input className="input" required placeholder="Code (e.g. IMPL-01)" value={procCode} onChange={(e) => setProcCode(e.target.value)} />
              <input className="input" required placeholder="Procedure Name" value={procName} onChange={(e) => setProcName(e.target.value)} />
              <input className="input" required placeholder="Category" value={procCat} onChange={(e) => setProcCat(e.target.value)} />
              <input className="input" required type="number" placeholder="Default Price" value={procPrice} onChange={(e) => setProcPrice(e.target.value)} />
              <button type="submit" className="btn btn-primary">Add Procedure</button>
            </form>
            <table>
              <thead><tr><th>Code</th><th>Name</th><th>Price</th><th>Edit</th></tr></thead>
              <tbody>
                {procedures.map((p) => (
                  <tr key={p.id}>
                    <td><code>{p.code}</code></td>
                    <td>{p.name}</td>
                    <td>{p.defaultPrice.toFixed(2)}</td>
                    <td>
                      <button type="button" className="btn btn-sm" onClick={() => setEditProc(p)}>Edit</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {isAdmin && employees.length > 0 && (
        <div className="card table-wrap">
          <h3 style={{ marginTop: 0 }}>Employee Directory ({employees.length})</h3>
          <table>
            <thead><tr><th>Name</th><th>Job Title</th><th>Role</th><th>Hire Date</th><th>Base Salary</th><th>Status</th><th>Edit</th></tr></thead>
            <tbody>
              {employees.map((emp) => (
                <tr key={emp.id}>
                  <td style={{ fontWeight: 600 }}>{emp.fullName}</td>
                  <td>{emp.jobTitle}</td>
                  <td>{emp.role}</td>
                  <td>{emp.hireDate}</td>
                  <td>{emp.baseSalary.toFixed(2)}</td>
                  <td><span className={`badge ${emp.isActive ? 'badge-green' : 'badge-gray'}`}>{emp.isActive ? 'Active' : 'Inactive'}</span></td>
                  <td>
                    <button type="button" className="btn btn-sm" onClick={() => setEditEmployee(emp)}>Edit</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {editEmployee && (
        <div className="modal-backdrop">
          <form
            className="card modal-panel"
            onSubmit={async (e) => {
              e.preventDefault();
              setError(null);
              try {
                await clinicApi.updateEmployee(editEmployee.id, {
                  fullName: editEmployee.fullName,
                  jobTitle: editEmployee.jobTitle,
                  department: editEmployee.department ?? undefined,
                  baseSalary: editEmployee.baseSalary,
                  phone: editEmployee.phone ?? undefined,
                  isActive: editEmployee.isActive
                });
                setEditEmployee(null);
                showToast('Employee updated.');
                await loadAll();
              } catch (err) {
                setError(extractErrorMessage(err));
              }
            }}
          >
            <h3 style={{ marginTop: 0 }}>Edit Employee — {editEmployee.fullName}</h3>
            <div className="form-grid">
              <input className="input" required value={editEmployee.fullName} onChange={(e) => setEditEmployee({ ...editEmployee, fullName: e.target.value })} />
              <input className="input" required value={editEmployee.jobTitle} onChange={(e) => setEditEmployee({ ...editEmployee, jobTitle: e.target.value })} />
              <input className="input" type="number" step="0.01" required value={editEmployee.baseSalary} onChange={(e) => setEditEmployee({ ...editEmployee, baseSalary: Number(e.target.value) })} />
              <input className="input" placeholder="Phone" value={editEmployee.phone ?? ''} onChange={(e) => setEditEmployee({ ...editEmployee, phone: e.target.value })} />
            </div>
            <label style={{ display: 'flex', alignItems: 'center', gap: '0.4rem', marginTop: '0.75rem' }}>
              <input type="checkbox" checked={editEmployee.isActive} onChange={(e) => setEditEmployee({ ...editEmployee, isActive: e.target.checked })} />
              Active Employee
            </label>
            <div style={{ display: 'flex', gap: '0.5rem', marginTop: '0.85rem' }}>
              <button type="submit" className="btn btn-primary">Save</button>
              <button type="button" className="btn" onClick={() => setEditEmployee(null)}>Cancel</button>
            </div>
          </form>
        </div>
      )}

      {editDoctor && (
        <div className="modal-backdrop">
          <form
            className="card modal-panel"
            onSubmit={async (e) => {
              e.preventDefault();
              setError(null);
              try {
                await clinicApi.updateDoctor(editDoctor.id, {
                  fullName: editDoctor.fullName,
                  specialization: editDoctor.specialization,
                  licenseNumber: editDoctor.licenseNumber,
                  phone: editDoctor.phone ?? undefined,
                  consultationFee: editDoctor.consultationFee,
                  bio: editDoctor.bio ?? undefined,
                  isActive: editDoctor.isActive
                });
                setEditDoctor(null);
                showToast('Doctor updated.');
                await loadAll();
              } catch (err) {
                setError(extractErrorMessage(err));
              }
            }}
          >
            <h3 style={{ marginTop: 0 }}>Edit Doctor — {editDoctor.fullName}</h3>
            <div className="form-grid">
              <input className="input" required value={editDoctor.fullName} onChange={(e) => setEditDoctor({ ...editDoctor, fullName: e.target.value })} />
              <input className="input" required value={editDoctor.specialization} onChange={(e) => setEditDoctor({ ...editDoctor, specialization: e.target.value })} />
              <input className="input" required value={editDoctor.licenseNumber} onChange={(e) => setEditDoctor({ ...editDoctor, licenseNumber: e.target.value })} />
              <input className="input" type="number" step="0.01" required value={editDoctor.consultationFee} onChange={(e) => setEditDoctor({ ...editDoctor, consultationFee: Number(e.target.value) })} />
            </div>
            <label style={{ display: 'flex', alignItems: 'center', gap: '0.4rem', marginTop: '0.75rem' }}>
              <input type="checkbox" checked={editDoctor.isActive} onChange={(e) => setEditDoctor({ ...editDoctor, isActive: e.target.checked })} />
              Active Doctor
            </label>
            <div style={{ display: 'flex', gap: '0.5rem', marginTop: '0.85rem' }}>
              <button type="submit" className="btn btn-primary">Save</button>
              <button type="button" className="btn" onClick={() => setEditDoctor(null)}>Cancel</button>
            </div>
          </form>
        </div>
      )}

      {editProc && (
        <div className="modal-backdrop">
          <form
            className="card modal-panel"
            onSubmit={async (e) => {
              e.preventDefault();
              setError(null);
              try {
                await clinicApi.updateProcedure(editProc.id, {
                  name: editProc.name,
                  category: editProc.category,
                  defaultPrice: editProc.defaultPrice,
                  estimatedMinutes: editProc.estimatedMinutes,
                  requiresTooth: editProc.requiresTooth,
                  isActive: editProc.isActive
                });
                setEditProc(null);
                showToast('Procedure updated.');
                await loadAll();
              } catch (err) {
                setError(extractErrorMessage(err));
              }
            }}
          >
            <h3 style={{ marginTop: 0 }}>Edit Procedure — {editProc.code}</h3>
            <div className="form-grid">
              <input className="input" required value={editProc.name} onChange={(e) => setEditProc({ ...editProc, name: e.target.value })} />
              <input className="input" required value={editProc.category} onChange={(e) => setEditProc({ ...editProc, category: e.target.value })} />
              <input className="input" type="number" step="0.01" required value={editProc.defaultPrice} onChange={(e) => setEditProc({ ...editProc, defaultPrice: Number(e.target.value) })} />
              <input className="input" type="number" min={5} required value={editProc.estimatedMinutes} onChange={(e) => setEditProc({ ...editProc, estimatedMinutes: Number(e.target.value) })} />
            </div>
            <div style={{ display: 'flex', gap: '0.5rem', marginTop: '0.85rem' }}>
              <button type="submit" className="btn btn-primary">Save</button>
              <button type="button" className="btn" onClick={() => setEditProc(null)}>Cancel</button>
            </div>
          </form>
        </div>
      )}

      {resetTarget && (
        <div className="modal-backdrop">
          <form onSubmit={handleResetPassword} className="card modal-panel">
            <h3 style={{ marginTop: 0 }}>Reset Password — {resetTarget.fullName}</h3>
            <input
              type="password"
              required
              minLength={8}
              className="input"
              placeholder="New password (min 8 chars, mixed case + digit)"
              value={resetNewPassword}
              onChange={(e) => setResetNewPassword(e.target.value)}
            />
            <div style={{ display: 'flex', gap: '0.5rem', marginTop: '0.85rem' }}>
              <button type="submit" className="btn btn-primary">Confirm Reset</button>
              <button type="button" className="btn" onClick={() => setResetTarget(null)}>Cancel</button>
            </div>
          </form>
        </div>
      )}

      {isAdmin && settings && (
        <form
          className="card"
          onSubmit={async (e) => {
            e.preventDefault();
            setError(null);
            try {
              const updated = await clinicApi.updateClinicSettings({
                clinicName: settings.clinicName,
                phone: settings.phone,
                email: settings.email,
                address: settings.address,
                defaultSlotMinutes: settings.defaultSlotMinutes,
                currencyCode: settings.currencyCode,
                taxRatePercent: settings.taxRatePercent
              });
              setSettings(updated);
              showToast('Clinic settings updated.');
            } catch (err) {
              setError(extractErrorMessage(err));
            }
          }}
        >
          <h3 style={{ marginTop: 0 }}>Clinic Settings</h3>
          <div className="form-grid">
            <div>
              <label className="field-label" htmlFor="cfg-name">Clinic Name</label>
              <input id="cfg-name" className="input" required value={settings.clinicName} onChange={(e) => setSettings({ ...settings, clinicName: e.target.value })} />
            </div>
            <div>
              <label className="field-label" htmlFor="cfg-currency">Currency (ISO)</label>
              <input id="cfg-currency" className="input" required maxLength={3} value={settings.currencyCode} onChange={(e) => setSettings({ ...settings, currencyCode: e.target.value })} />
            </div>
            <div>
              <label className="field-label" htmlFor="cfg-tax">Tax Rate (%)</label>
              <input id="cfg-tax" type="number" step="0.01" className="input" value={settings.taxRatePercent} onChange={(e) => setSettings({ ...settings, taxRatePercent: Number(e.target.value) })} />
            </div>
            <div>
              <label className="field-label" htmlFor="cfg-phone">Phone</label>
              <input id="cfg-phone" className="input" value={settings.phone ?? ''} onChange={(e) => setSettings({ ...settings, phone: e.target.value })} />
            </div>
            <div>
              <label className="field-label" htmlFor="cfg-address">Address</label>
              <input id="cfg-address" className="input" value={settings.address ?? ''} onChange={(e) => setSettings({ ...settings, address: e.target.value })} />
            </div>
          </div>
          <button type="submit" className="btn btn-primary" style={{ marginTop: '0.75rem' }}>Save Settings</button>
        </form>
      )}

      {isAdmin && (
        <div className="card table-wrap">
          <div className="page-header" style={{ marginBottom: '0.65rem' }}>
            <h3 style={{ margin: 0 }}>Recent Security &amp; System Audit Logs</h3>
            <div style={{ display: 'flex', gap: '0.4rem' }}>
              <input
                className="input"
                placeholder="Filter by user, action, or entity..."
                value={auditSearch}
                onChange={(e) => setAuditSearch(e.target.value)}
              />
              <button
                type="button"
                className="btn btn-sm"
                onClick={() => clinicApi.getAuditLogs({ pageSize: 30, search: auditSearch || undefined })
                  .then((r) => setAuditLogs(r.items))
                  .catch((e) => setError(extractErrorMessage(e)))}
              >
                Filter
              </button>
            </div>
          </div>
          <table>
            <thead><tr><th>Time (UTC)</th><th>Actor</th><th>Action</th><th>Entity</th><th>IP</th></tr></thead>
            <tbody>
              {auditLogs.map((log) => (
                <tr key={log.id}>
                  <td>{new Date(log.occurredAtUtc).toLocaleString()}</td>
                  <td>{log.userEmail ?? 'System'}</td>
                  <td><code>{log.action}</code></td>
                  <td>{log.entityName}</td>
                  <td>{log.ipAddress ?? '—'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
};
