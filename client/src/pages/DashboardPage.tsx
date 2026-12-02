import React, { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { AlertTriangle, ArrowRight } from 'lucide-react';
import { clinicApi } from '../api/clinicApi';
import { extractErrorMessage } from '../api/http';
import { useAuth } from '../context/AuthContext';
import type { Appointment, DashboardReport, InventoryItem, Invoice } from '../types/api';

export const DashboardPage: React.FC = () => {
  const { user, hasRole } = useAuth();
  const [data, setData] = useState<DashboardReport | null>(null);
  const [todayAppointments, setTodayAppointments] = useState<Appointment[]>([]);
  const [unpaidInvoices, setUnpaidInvoices] = useState<Invoice[]>([]);
  const [lowStockItems, setLowStockItems] = useState<InventoryItem[]>([]);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    setError(null);
    clinicApi.getDashboard()
      .then(setData)
      .catch((err) => setError(extractErrorMessage(err)));

    if (hasRole('Admin', 'Receptionist', 'Doctor')) {
      const today = new Date().toISOString().slice(0, 10);
      clinicApi.getAppointments({ fromUtc: `${today}T00:00:00Z`, toUtc: `${today}T23:59:59Z`, pageSize: 10 })
        .then((res) => setTodayAppointments(res.items))
        .catch(() => {});
    }

    if (hasRole('Admin', 'Accountant')) {
      clinicApi.getInvoices({ hasOutstandingBalance: true, pageSize: 8 })
        .then((res) => setUnpaidInvoices(res.items))
        .catch(() => {});
    }

    if (hasRole('Admin', 'Doctor')) {
      clinicApi.getLowStockInventory()
        .then(setLowStockItems)
        .catch(() => {});
    }
  }, []);

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <div className="page-header" style={{ marginBottom: 0 }}>
        <div>
          <h1 className="page-title">Welcome, {user?.fullName}</h1>
          <div style={{ color: 'var(--text-muted)', fontSize: '0.88rem' }}>Role Workspace: {user?.role}</div>
        </div>
      </div>

      {error && <div className="error-banner">{error}</div>}

      {lowStockItems.length > 0 && (
        <div className="alert-banner">
          <AlertTriangle size={18} />
          <span>
            Low Supply Stock ({lowStockItems.length}): {lowStockItems.map((i) => `${i.name} (${i.quantityOnHand})`).join(', ')}
          </span>
          <Link to="/inventory" className="btn btn-sm" style={{ marginLeft: 'auto' }}>Manage Inventory</Link>
        </div>
      )}

      {data && (
        <div className="grid-kpi" style={{ marginBottom: 0 }}>
          <div className="card">
            <div className="kpi-label">Total Active Patients</div>
            <div className="kpi-value">{data.totalPatients}</div>
            <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>+{data.newPatientsThisMonth} this month</div>
          </div>

          <div className="card">
            <div className="kpi-label">Today&apos;s Appointments</div>
            <div className="kpi-value">{data.todayAppointmentsTotal}</div>
            <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>
              {data.todayCheckedIn} Checked-In · {data.todayCompleted} Completed
            </div>
          </div>

          <div className="card">
            <div className="kpi-label">Scheduled / Cancelled Today</div>
            <div className="kpi-value">{data.todayScheduledOrConfirmed}</div>
            <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>
              {data.todayCancelledOrNoShow} Cancelled / No-Show
            </div>
          </div>

          {hasRole('Admin', 'Accountant') && (
            <>
              <div className="card">
                <div className="kpi-label">Billed This Month</div>
                <div className="kpi-value">{(data.totalBilledThisMonth ?? 0).toFixed(2)}</div>
                <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>
                  Collected: {(data.totalCollectedThisMonth ?? 0).toFixed(2)}
                </div>
              </div>

              <div className="card">
                <div className="kpi-label">Outstanding Receivables</div>
                <div className="kpi-value" style={{ color: '#b91c1c' }}>
                  {(data.totalOutstandingReceivables ?? 0).toFixed(2)}
                </div>
              </div>
            </>
          )}
        </div>
      )}

      {hasRole('Admin', 'Receptionist', 'Doctor') && (
        <div className="card table-wrap">
          <div className="page-header" style={{ marginBottom: '0.65rem' }}>
            <h3 style={{ margin: 0 }}>Today&apos;s Queue ({todayAppointments.length})</h3>
            <Link to="/appointments" className="btn btn-sm">Open Calendar <ArrowRight size={14} /></Link>
          </div>
          {todayAppointments.length === 0 ? (
            <div style={{ color: 'var(--text-muted)', fontSize: '0.88rem' }}>No appointments scheduled for today.</div>
          ) : (
            <table>
              <thead><tr><th>Time (UTC)</th><th>Patient</th><th>Doctor</th><th>Status</th><th>Workspace</th></tr></thead>
              <tbody>
                {todayAppointments.map((apt) => (
                  <tr key={apt.id}>
                    <td>{new Date(apt.startTimeUtc).toISOString().slice(11, 16)}</td>
                    <td style={{ fontWeight: 600 }}>{apt.patientName}</td>
                    <td>{apt.doctorName}</td>
                    <td><span className="badge badge-blue">{apt.status}</span></td>
                    <td><Link className="btn btn-sm" to={`/patients/${apt.patientId}`}>Open Patient</Link></td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </div>
      )}

      {hasRole('Admin', 'Accountant') && (
        <div className="card table-wrap">
          <div className="page-header" style={{ marginBottom: '0.65rem' }}>
            <h3 style={{ margin: 0 }}>Unpaid / Partially Paid Invoices ({unpaidInvoices.length})</h3>
            <Link to="/billing" className="btn btn-sm">Open Billing <ArrowRight size={14} /></Link>
          </div>
          {unpaidInvoices.length === 0 ? (
            <div style={{ color: 'var(--text-muted)', fontSize: '0.88rem' }}>All issued invoices are settled.</div>
          ) : (
            <table>
              <thead><tr><th>Invoice #</th><th>Patient</th><th>Total</th><th>Outstanding</th><th>Status</th></tr></thead>
              <tbody>
                {unpaidInvoices.map((inv) => (
                  <tr key={inv.id}>
                    <td><code>{inv.invoiceNumber}</code></td>
                    <td>{inv.patientName}</td>
                    <td>{inv.totalAmount.toFixed(2)}</td>
                    <td style={{ fontWeight: 700, color: '#b91c1c' }}>{inv.outstandingBalance.toFixed(2)}</td>
                    <td><span className="badge badge-amber">{inv.status}</span></td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </div>
      )}
    </div>
  );
};
