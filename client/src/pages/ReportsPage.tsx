import React, { useEffect, useState } from 'react';
import { clinicApi } from '../api/clinicApi';
import { extractErrorMessage } from '../api/http';
import { useAuth } from '../context/AuthContext';
import type { DoctorPerformanceItem, RevenueReport } from '../types/api';

export const ReportsPage: React.FC = () => {
  const { hasRole } = useAuth();
  const [revenue, setRevenue] = useState<RevenueReport | null>(null);
  const [doctors, setDoctors] = useState<DoctorPerformanceItem[]>([]);
  const [granularity, setGranularity] = useState<'monthly' | 'yearly'>('monthly');
  const [error, setError] = useState<string | null>(null);

  const canViewRevenue = hasRole('Admin', 'Accountant');
  const canViewDoctors = hasRole('Admin', 'Doctor');

  useEffect(() => {
    setError(null);
    if (canViewRevenue) {
      clinicApi.getRevenueReport(granularity).then(setRevenue).catch((e) => setError(extractErrorMessage(e)));
    }
    if (canViewDoctors) {
      clinicApi.getDoctorPerformance().then(setDoctors).catch((e) => setError(extractErrorMessage(e)));
    }
  }, [granularity, canViewRevenue, canViewDoctors]);

  const maxPeriodAmount = revenue
    ? Math.max(1, ...revenue.periods.map((p) => Math.max(p.billedAmount, p.collectedAmount)))
    : 1;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <div className="page-header">
        <h1 className="page-title">Reports &amp; Analytics</h1>
        {canViewRevenue && (
          <div style={{ display: 'flex', gap: '0.4rem' }}>
            <button type="button" className={`btn btn-sm${granularity === 'monthly' ? ' btn-primary' : ''}`} onClick={() => setGranularity('monthly')}>Monthly</button>
            <button type="button" className={`btn btn-sm${granularity === 'yearly' ? ' btn-primary' : ''}`} onClick={() => setGranularity('yearly')}>Yearly</button>
          </div>
        )}
      </div>

      {error && <div className="error-banner">{error}</div>}

      {revenue && (
        <div className="card" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
          <h3 style={{ margin: 0 }}>Revenue &amp; Collections ({revenue.granularity})</h3>
          <div className="grid-kpi" style={{ marginBottom: 0 }}>
            <div><div className="kpi-label">Total Billed</div><div className="kpi-value">{revenue.totalBilled.toFixed(2)}</div></div>
            <div><div className="kpi-label">Total Collected</div><div className="kpi-value" style={{ color: '#0f766e' }}>{revenue.totalCollected.toFixed(2)}</div></div>
            <div><div className="kpi-label">Outstanding</div><div className="kpi-value" style={{ color: '#b91c1c' }}>{revenue.totalOutstanding.toFixed(2)}</div></div>
          </div>

          {revenue.periods.length > 0 && (
            <div style={{ display: 'flex', flexDirection: 'column', gap: '0.55rem', paddingTop: '0.5rem', borderTop: '1px solid var(--border)' }}>
              <div className="field-label">Billed (Blue) vs. Collected (Teal) Chart</div>
              {revenue.periods.map((p) => (
                <div key={p.label} className="chart-bar-row">
                  <strong>{p.label}</strong>
                  <div style={{ display: 'flex', flexDirection: 'column', gap: '0.2rem' }}>
                    <div className="chart-track">
                      <div style={{ width: `${(p.billedAmount / maxPeriodAmount) * 100}%`, background: '#2563eb' }} />
                    </div>
                    <div className="chart-track">
                      <div style={{ width: `${(p.collectedAmount / maxPeriodAmount) * 100}%`, background: '#0f766e' }} />
                    </div>
                  </div>
                  <div style={{ fontSize: '0.78rem', textAlign: 'right' }}>
                    {p.billedAmount.toFixed(0)} / {p.collectedAmount.toFixed(0)}
                  </div>
                </div>
              ))}
            </div>
          )}

          {revenue.byPaymentMethod.length > 0 && (
            <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap', paddingTop: '0.5rem', borderTop: '1px solid var(--border)' }}>
              {revenue.byPaymentMethod.map((pm) => (
                <span key={pm.paymentMethod} className="badge badge-green" style={{ padding: '0.35rem 0.75rem' }}>
                  {pm.paymentMethod}: {pm.totalAmount.toFixed(2)} ({pm.paymentCount} tx)
                </span>
              ))}
            </div>
          )}

          <div className="table-wrap">
            <table>
              <thead>
                <tr><th>Period</th><th>Invoices</th><th>Billed</th><th>Payments</th><th>Collected</th></tr>
              </thead>
              <tbody>
                {revenue.periods.map((p) => (
                  <tr key={p.label}>
                    <td>{p.label}</td>
                    <td>{p.invoiceCount}</td>
                    <td>{p.billedAmount.toFixed(2)}</td>
                    <td>{p.paymentCount}</td>
                    <td>{p.collectedAmount.toFixed(2)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {doctors.length > 0 && (
        <div className="card table-wrap">
          <h3 style={{ marginTop: 0 }}>Doctor Performance</h3>
          <table>
            <thead>
              <tr>
                <th>Doctor</th>
                <th>Specialization</th>
                <th>Total Apts</th>
                <th>Completed (Rate)</th>
                <th>Cancelled / No-Show</th>
                <th>Completed Procedures</th>
                <th>Treatment Value</th>
              </tr>
            </thead>
            <tbody>
              {doctors.map((d) => {
                const rate = d.totalAppointments > 0 ? Math.round((d.completedAppointments / d.totalAppointments) * 100) : 0;
                return (
                  <tr key={d.doctorId}>
                    <td style={{ fontWeight: 600 }}>{d.doctorName}</td>
                    <td>{d.specialization}</td>
                    <td>{d.totalAppointments}</td>
                    <td>{d.completedAppointments} ({rate}%)</td>
                    <td>{d.cancelledAppointments} / {d.noShowAppointments}</td>
                    <td>{d.completedProcedures}</td>
                    <td style={{ fontWeight: 700 }}>{d.billedTreatmentValue.toFixed(2)}</td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
};
