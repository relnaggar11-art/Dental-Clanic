import React, { useState } from 'react';
import { NavLink, Outlet, useNavigate } from 'react-router-dom';
import { Calendar, DollarSign, FileBarChart2, KeyRound, LayoutDashboard, LogOut, Package, ShieldCheck, Stethoscope, Users } from 'lucide-react';
import { clinicApi } from '../api/clinicApi';
import { extractErrorMessage } from '../api/http';
import { useAuth } from '../context/AuthContext';
import { useToast } from '../context/ToastContext';

export const Layout: React.FC = () => {
  const { user, logout, hasRole } = useAuth();
  const { showToast } = useToast();
  const navigate = useNavigate();

  const [showChangePw, setShowChangePw] = useState(false);
  const [currentPw, setCurrentPw] = useState('');
  const [newPw, setNewPw] = useState('');
  const [pwError, setPwError] = useState<string | null>(null);

  const handleLogout = async () => {
    await logout();
    navigate('/login');
  };

  const handleChangePassword = async (e: React.FormEvent) => {
    e.preventDefault();
    setPwError(null);
    try {
      await clinicApi.changePassword(currentPw, newPw);
      setShowChangePw(false);
      setCurrentPw('');
      setNewPw('');
      showToast('Password updated. Please sign in again with your new password.', 'info');
      await logout();
      navigate('/login');
    } catch (err) {
      setPwError(extractErrorMessage(err));
    }
  };

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="brand">
          <Stethoscope size={22} color="#2dd4bf" />
          <span>DCMS Dental</span>
        </div>

        <nav className="nav-links" aria-label="Primary Navigation">
          <NavLink to="/" end className={({ isActive }) => `nav-item${isActive ? ' active' : ''}`}>
            <LayoutDashboard size={18} />
            <span>Dashboard</span>
          </NavLink>

          <NavLink to="/patients" className={({ isActive }) => `nav-item${isActive ? ' active' : ''}`}>
            <Users size={18} />
            <span>Patients</span>
          </NavLink>

          {hasRole('Admin', 'Receptionist', 'Doctor') && (
            <NavLink to="/appointments" className={({ isActive }) => `nav-item${isActive ? ' active' : ''}`}>
              <Calendar size={18} />
              <span>Appointments</span>
            </NavLink>
          )}

          {hasRole('Admin', 'Accountant') && (
            <NavLink to="/billing" className={({ isActive }) => `nav-item${isActive ? ' active' : ''}`}>
              <DollarSign size={18} />
              <span>Billing &amp; Payments</span>
            </NavLink>
          )}

          {hasRole('Admin', 'Accountant', 'Doctor') && (
            <NavLink to="/reports" className={({ isActive }) => `nav-item${isActive ? ' active' : ''}`}>
              <FileBarChart2 size={18} />
              <span>Reports</span>
            </NavLink>
          )}

          {hasRole('Admin', 'Doctor') && (
            <NavLink to="/inventory" className={({ isActive }) => `nav-item${isActive ? ' active' : ''}`}>
              <Package size={18} />
              <span>Inventory</span>
            </NavLink>
          )}

          {hasRole('Admin', 'Doctor') && (
            <NavLink to="/staff" className={({ isActive }) => `nav-item${isActive ? ' active' : ''}`}>
              <ShieldCheck size={18} />
              <span>Staff &amp; Catalog</span>
            </NavLink>
          )}
        </nav>

        <div className="sidebar-footer">
          <div>
            <div style={{ fontWeight: 600, color: '#fff' }}>{user?.fullName}</div>
            <div style={{ color: '#94a3b8' }}>{user?.role}</div>
          </div>
          <button type="button" className="btn btn-sm" onClick={() => setShowChangePw(true)}>
            <KeyRound size={14} /> Change Password
          </button>
          <button type="button" className="btn btn-sm" onClick={handleLogout}>
            <LogOut size={14} /> Sign Out
          </button>
        </div>
      </aside>

      <main className="main-content">
        <Outlet />
      </main>

      {showChangePw && (
        <div className="modal-backdrop">
          <form onSubmit={handleChangePassword} className="card modal-panel">
            <h3 style={{ marginTop: 0 }}>Change My Password</h3>
            {pwError && <div className="error-banner">{pwError}</div>}
            <div style={{ display: 'flex', flexDirection: 'column', gap: '0.65rem' }}>
              <input type="password" required className="input" placeholder="Current Password" value={currentPw} onChange={(e) => setCurrentPw(e.target.value)} />
              <input type="password" required minLength={8} className="input" placeholder="New Password (min 8 chars)" value={newPw} onChange={(e) => setNewPw(e.target.value)} />
            </div>
            <div style={{ display: 'flex', gap: '0.5rem', marginTop: '0.85rem' }}>
              <button type="submit" className="btn btn-primary">Update Password</button>
              <button type="button" className="btn" onClick={() => setShowChangePw(false)}>Cancel</button>
            </div>
          </form>
        </div>
      )}
    </div>
  );
};
