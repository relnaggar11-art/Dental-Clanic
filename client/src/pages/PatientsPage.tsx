import React, { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { AlertTriangle, Plus, Search, Trash2 } from 'lucide-react';
import { clinicApi } from '../api/clinicApi';
import { extractErrorMessage } from '../api/http';
import { useAuth } from '../context/AuthContext';
import { useToast } from '../context/ToastContext';
import type { Gender, PagedResult, PatientListItem } from '../types/api';

export const PatientsPage: React.FC = () => {
  const { hasRole } = useAuth();
  const { showToast } = useToast();
  const [pageData, setPageData] = useState<PagedResult<PatientListItem> | null>(null);
  const [pageNumber, setPageNumber] = useState(1);
  const [search, setSearch] = useState('');
  const [genderFilter, setGenderFilter] = useState<string>('');
  const [showForm, setShowForm] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [fullName, setFullName] = useState('');
  const [phone, setPhone] = useState('');
  const [email, setEmail] = useState('');
  const [nationalId, setNationalId] = useState('');
  const [dateOfBirth, setDateOfBirth] = useState('1995-01-01');
  const [gender, setGender] = useState<Gender>('Male');
  const [address, setAddress] = useState('');
  const [emergencyContactName, setEmergencyContactName] = useState('');
  const [emergencyContactPhone, setEmergencyContactPhone] = useState('');
  const [allergies, setAllergies] = useState('');
  const [chronicConditions, setChronicConditions] = useState('');

  const loadPatients = async (targetPage = pageNumber, query = search, gFilter = genderFilter) => {
    setError(null);
    try {
      const res = await clinicApi.getPatients({
        pageNumber: targetPage,
        pageSize: 15,
        search: query || undefined,
        gender: gFilter ? (gFilter as Gender) : undefined
      });
      setPageData(res);
      setPageNumber(targetPage);
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  useEffect(() => {
    void loadPatients(1, '', '');
  }, []);

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    try {
      await clinicApi.createPatient({
        fullName,
        phone,
        email: email || undefined,
        nationalId: nationalId || undefined,
        dateOfBirth,
        gender,
        address: address || undefined,
        emergencyContactName: emergencyContactName || undefined,
        emergencyContactPhone: emergencyContactPhone || undefined,
        allergies: allergies || undefined,
        chronicConditions: chronicConditions || undefined
      });
      setFullName('');
      setPhone('');
      setEmail('');
      setNationalId('');
      setAddress('');
      setEmergencyContactName('');
      setEmergencyContactPhone('');
      setAllergies('');
      setChronicConditions('');
      setShowForm(false);
      showToast('Patient registered successfully.');
      await loadPatients(1, search, genderFilter);
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleDelete = async (p: PatientListItem) => {
    if (!window.confirm(`Archive patient ${p.fullName} (${p.patientCode})?`)) return;
    setError(null);
    try {
      await clinicApi.deletePatient(p.id);
      showToast(`Archived ${p.fullName}.`);
      await loadPatients(pageNumber, search, genderFilter);
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  return (
    <div>
      <div className="page-header">
        <h1 className="page-title">Patients</h1>
        {hasRole('Admin', 'Receptionist', 'Doctor') && (
          <button type="button" className="btn btn-primary" onClick={() => setShowForm((v) => !v)}>
            <Plus size={16} /> New Patient
          </button>
        )}
      </div>

      {error && <div className="error-banner">{error}</div>}

      {showForm && (
        <form onSubmit={handleCreate} className="card" style={{ marginBottom: '1rem' }}>
          <h3 style={{ marginTop: 0 }}>Register New Patient</h3>
          <div className="form-grid">
            <div>
              <label className="field-label" htmlFor="p-name">Full Name *</label>
              <input id="p-name" className="input" required value={fullName} onChange={(e) => setFullName(e.target.value)} />
            </div>
            <div>
              <label className="field-label" htmlFor="p-phone">Phone *</label>
              <input id="p-phone" className="input" required value={phone} onChange={(e) => setPhone(e.target.value)} />
            </div>
            <div>
              <label className="field-label" htmlFor="p-email">Email</label>
              <input id="p-email" type="email" className="input" value={email} onChange={(e) => setEmail(e.target.value)} />
            </div>
            <div>
              <label className="field-label" htmlFor="p-nid">National ID</label>
              <input id="p-nid" className="input" value={nationalId} onChange={(e) => setNationalId(e.target.value)} />
            </div>
            <div>
              <label className="field-label" htmlFor="p-dob">Date of Birth *</label>
              <input id="p-dob" type="date" className="input" required value={dateOfBirth} onChange={(e) => setDateOfBirth(e.target.value)} />
            </div>
            <div>
              <label className="field-label" htmlFor="p-gender">Gender *</label>
              <select id="p-gender" className="select" value={gender} onChange={(e) => setGender(e.target.value as Gender)}>
                <option value="Male">Male</option>
                <option value="Female">Female</option>
              </select>
            </div>
            <div>
              <label className="field-label" htmlFor="p-address">Address</label>
              <input id="p-address" className="input" value={address} onChange={(e) => setAddress(e.target.value)} />
            </div>
            <div>
              <label className="field-label" htmlFor="p-ec-name">Emergency Contact Name</label>
              <input id="p-ec-name" className="input" value={emergencyContactName} onChange={(e) => setEmergencyContactName(e.target.value)} />
            </div>
            <div>
              <label className="field-label" htmlFor="p-ec-phone">Emergency Contact Phone</label>
              <input id="p-ec-phone" className="input" value={emergencyContactPhone} onChange={(e) => setEmergencyContactPhone(e.target.value)} />
            </div>
            <div>
              <label className="field-label" htmlFor="p-allergies">Allergies</label>
              <input id="p-allergies" className="input" value={allergies} onChange={(e) => setAllergies(e.target.value)} />
            </div>
            <div>
              <label className="field-label" htmlFor="p-chronic">Chronic Conditions</label>
              <input id="p-chronic" className="input" value={chronicConditions} onChange={(e) => setChronicConditions(e.target.value)} />
            </div>
          </div>
          <div style={{ marginTop: '0.85rem', display: 'flex', gap: '0.5rem' }}>
            <button type="submit" className="btn btn-primary">Save Patient</button>
            <button type="button" className="btn" onClick={() => setShowForm(false)}>Cancel</button>
          </div>
        </form>
      )}

      <div className="card">
        <div style={{ display: 'flex', gap: '0.5rem', marginBottom: '0.85rem', flexWrap: 'wrap' }}>
          <input
            className="input"
            style={{ flex: 1, minWidth: '220px' }}
            placeholder="Search by name, phone, code, or national ID..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            onKeyDown={(e) => {
              if (e.key === 'Enter') void loadPatients(1, search, genderFilter);
            }}
          />
          <select
            className="select"
            style={{ width: '150px' }}
            value={genderFilter}
            onChange={(e) => {
              const next = e.target.value;
              setGenderFilter(next);
              void loadPatients(1, search, next);
            }}
          >
            <option value="">All Genders</option>
            <option value="Male">Male</option>
            <option value="Female">Female</option>
          </select>
          <button type="button" className="btn" onClick={() => loadPatients(1, search, genderFilter)}>
            <Search size={16} /> Search
          </button>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Code</th>
                <th>Full Name</th>
                <th>Phone</th>
                <th>Gender</th>
                <th>DOB</th>
                <th>Alerts</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {(pageData?.items ?? []).map((p) => (
                <tr key={p.id}>
                  <td><code>{p.patientCode}</code></td>
                  <td style={{ fontWeight: 600 }}>{p.fullName}</td>
                  <td>{p.phone}</td>
                  <td>{p.gender}</td>
                  <td>{p.dateOfBirth}</td>
                  <td>
                    {p.hasMedicalAlerts ? (
                      <span className="badge badge-amber"><AlertTriangle size={12} /> Medical Alert</span>
                    ) : (
                      <span className="badge badge-gray">None</span>
                    )}
                  </td>
                  <td style={{ display: 'flex', gap: '0.4rem' }}>
                    <Link className="btn btn-sm btn-primary" to={`/patients/${p.id}`}>Open Workspace</Link>
                    {hasRole('Admin') && (
                      <button type="button" className="btn btn-sm btn-danger" onClick={() => handleDelete(p)} title="Archive Patient">
                        <Trash2 size={14} />
                      </button>
                    )}
                  </td>
                </tr>
              ))}
              {pageData && pageData.items.length === 0 && (
                <tr><td colSpan={7} style={{ textAlign: 'center', color: 'var(--text-muted)' }}>No patients matched your search.</td></tr>
              )}
            </tbody>
          </table>
        </div>

        {pageData && (
          <div className="pagination-bar">
            <span>
              Showing page {pageData.pageNumber} of {Math.max(1, pageData.totalPages)} ({pageData.totalCount} total patients)
            </span>
            <div style={{ display: 'flex', gap: '0.4rem' }}>
              <button
                type="button"
                className="btn btn-sm"
                disabled={!pageData.hasPreviousPage}
                onClick={() => loadPatients(pageNumber - 1, search, genderFilter)}
              >
                Previous
              </button>
              <button
                type="button"
                className="btn btn-sm"
                disabled={!pageData.hasNextPage}
                onClick={() => loadPatients(pageNumber + 1, search, genderFilter)}
              >
                Next
              </button>
            </div>
          </div>
        )}
      </div>
    </div>
  );
};
