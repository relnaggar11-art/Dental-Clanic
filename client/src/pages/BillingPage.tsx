import React, { useEffect, useState } from 'react';
import { Plus, Printer } from 'lucide-react';
import { clinicApi } from '../api/clinicApi';
import { extractErrorMessage } from '../api/http';
import { useToast } from '../context/ToastContext';
import type { Invoice, PatientListItem, Payment, PaymentMethod, PrintableInvoice, Procedure } from '../types/api';

export const BillingPage: React.FC = () => {
  const { showToast } = useToast();
  const [tab, setTab] = useState<'invoices' | 'payments'>('invoices');
  const [outstandingOnly, setOutstandingOnly] = useState(false);

  const [invoices, setInvoices] = useState<Invoice[]>([]);
  const [payments, setPayments] = useState<Payment[]>([]);
  const [patients, setPatients] = useState<PatientListItem[]>([]);
  const [procedures, setProcedures] = useState<Procedure[]>([]);

  const [showCreateInvoice, setShowCreateInvoice] = useState(false);
  const [newInvPatientId, setNewInvPatientId] = useState('');
  const [newInvProcId, setNewInvProcId] = useState('');
  const [newInvQty, setNewInvQty] = useState(1);
  const [newInvDiscount, setNewInvDiscount] = useState(0);
  const [issueImmediately, setIssueImmediately] = useState(true);

  const [selectedInvoice, setSelectedInvoice] = useState<Invoice | null>(null);
  const [printable, setPrintable] = useState<PrintableInvoice | null>(null);
  const [amount, setAmount] = useState('');
  const [method, setMethod] = useState<PaymentMethod>('Cash');
  const [reference, setReference] = useState('');
  const [error, setError] = useState<string | null>(null);

  const loadAll = async (outstanding = outstandingOnly) => {
    setError(null);
    try {
      const [invRes, payRes, patRes, procRes] = await Promise.all([
        clinicApi.getInvoices({ pageSize: 50, hasOutstandingBalance: outstanding || undefined }),
        clinicApi.getPayments({ pageSize: 50 }),
        clinicApi.getPatients({ pageSize: 100 }),
        clinicApi.getProcedures()
      ]);
      setInvoices(invRes.items);
      setPayments(payRes.items);
      setPatients(patRes.items);
      setProcedures(procRes.items);
      if (patRes.items.length > 0 && !newInvPatientId) setNewInvPatientId(patRes.items[0].id);
      if (procRes.items.length > 0 && !newInvProcId) setNewInvProcId(procRes.items[0].id);
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  useEffect(() => {
    void loadAll(outstandingOnly);
  }, [outstandingOnly]);

  const handleCreateInvoice = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!newInvPatientId || !newInvProcId) return;
    setError(null);
    try {
      await clinicApi.createInvoice({
        patientId: newInvPatientId,
        invoiceDiscountAmount: newInvDiscount,
        issueImmediately,
        items: [{ procedureId: newInvProcId, quantity: newInvQty, discountAmount: 0 }]
      });
      setShowCreateInvoice(false);
      showToast('Invoice created.');
      await loadAll();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleIssue = async (invoiceId: string) => {
    setError(null);
    try {
      await clinicApi.issueInvoice(invoiceId);
      showToast('Draft invoice issued.');
      await loadAll();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleVoid = async (inv: Invoice) => {
    const reason = window.prompt(`Enter void reason for ${inv.invoiceNumber}:`);
    if (!reason) return;
    setError(null);
    try {
      await clinicApi.voidInvoice(inv.id, reason);
      showToast('Invoice voided.');
      await loadAll();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handlePay = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedInvoice) return;
    setError(null);
    try {
      await clinicApi.recordPayment({
        invoiceId: selectedInvoice.id,
        amount: Number(amount),
        paymentMethod: method,
        referenceNumber: reference || undefined
      });
      setAmount('');
      setReference('');
      setSelectedInvoice(null);
      showToast('Payment posted.');
      await loadAll();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleOpenPrint = async (invoiceId: string) => {
    setError(null);
    try {
      const dto = await clinicApi.getPrintableInvoice(invoiceId);
      setPrintable(dto);
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  return (
    <div>
      <div className="page-header no-print">
        <h1 className="page-title">Billing &amp; Payments</h1>
        <button type="button" className="btn btn-primary" onClick={() => setShowCreateInvoice((v) => !v)}>
          <Plus size={16} /> New Invoice
        </button>
      </div>

      {error && <div className="error-banner no-print">{error}</div>}

      {showCreateInvoice && (
        <form onSubmit={handleCreateInvoice} className="card no-print" style={{ marginBottom: '1rem' }}>
          <h3 style={{ marginTop: 0 }}>Create Invoice</h3>
          <div className="form-grid">
            <div>
              <label className="field-label" htmlFor="inv-pat">Patient</label>
              <select id="inv-pat" className="select" value={newInvPatientId} onChange={(e) => setNewInvPatientId(e.target.value)}>
                {patients.map((p) => <option key={p.id} value={p.id}>{p.patientCode} — {p.fullName}</option>)}
              </select>
            </div>
            <div>
              <label className="field-label" htmlFor="inv-proc">Procedure</label>
              <select id="inv-proc" className="select" value={newInvProcId} onChange={(e) => setNewInvProcId(e.target.value)}>
                {procedures.map((pr) => <option key={pr.id} value={pr.id}>{pr.name} ({pr.defaultPrice})</option>)}
              </select>
            </div>
            <div>
              <label className="field-label" htmlFor="inv-qty">Qty</label>
              <input id="inv-qty" type="number" min={1} className="input" value={newInvQty} onChange={(e) => setNewInvQty(Number(e.target.value))} />
            </div>
            <div>
              <label className="field-label" htmlFor="inv-disc">Invoice Discount</label>
              <input id="inv-disc" type="number" min={0} step="0.01" className="input" value={newInvDiscount} onChange={(e) => setNewInvDiscount(Number(e.target.value))} />
            </div>
          </div>
          <label style={{ display: 'flex', alignItems: 'center', gap: '0.4rem', marginTop: '0.75rem', fontSize: '0.88rem' }}>
            <input type="checkbox" checked={issueImmediately} onChange={(e) => setIssueImmediately(e.target.checked)} />
            Issue immediately (uncheck to save as Draft)
          </label>
          <div style={{ display: 'flex', gap: '0.5rem', marginTop: '0.75rem' }}>
            <button type="submit" className="btn btn-primary">Create Invoice</button>
            <button type="button" className="btn" onClick={() => setShowCreateInvoice(false)}>Cancel</button>
          </div>
        </form>
      )}

      {printable && (
        <div className="card" style={{ marginBottom: '1.25rem' }}>
          <div className="page-header no-print">
            <strong>Printable Invoice Preview</strong>
            <div style={{ display: 'flex', gap: '0.5rem' }}>
              <button type="button" className="btn btn-primary btn-sm" onClick={() => window.print()}>
                <Printer size={14} /> Print
              </button>
              <button type="button" className="btn btn-sm" onClick={() => setPrintable(null)}>Close</button>
            </div>
          </div>

          <h2 style={{ marginTop: 0 }}>{printable.clinicName}</h2>
          <div>{printable.clinicAddress} · {printable.clinicPhone}</div>
          <hr />
          <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: '0.75rem' }}>
            <div>
              <div><strong>Patient:</strong> {printable.patientName} ({printable.patientCode})</div>
              <div><strong>Phone:</strong> {printable.patientPhone}</div>
            </div>
            <div style={{ textAlign: 'right' }}>
              <div><strong>Invoice #:</strong> {printable.invoiceNumber}</div>
              <div><strong>Status:</strong> {printable.status}</div>
            </div>
          </div>
          <table>
            <thead>
              <tr><th>Description</th><th>Tooth</th><th>Qty</th><th>Unit</th><th>Discount</th><th>Line Total</th></tr>
            </thead>
            <tbody>
              {printable.items.map((it) => (
                <tr key={it.id}>
                  <td>{it.description}</td>
                  <td>{it.fdiCode ?? '—'}</td>
                  <td>{it.quantity}</td>
                  <td>{it.unitPrice.toFixed(2)}</td>
                  <td>{it.discountAmount.toFixed(2)}</td>
                  <td>{it.lineTotal.toFixed(2)}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <div style={{ textAlign: 'right', marginTop: '0.75rem' }}>
            <div>Subtotal: {printable.subtotal.toFixed(2)} {printable.currencyCode}</div>
            <div>Tax: {printable.taxAmount.toFixed(2)} {printable.currencyCode}</div>
            <div><strong>Total: {printable.totalAmount.toFixed(2)} {printable.currencyCode}</strong></div>
            <div>Paid: {printable.paidAmount.toFixed(2)} {printable.currencyCode}</div>
            <div style={{ fontWeight: 700 }}>Balance Due: {printable.outstandingBalance.toFixed(2)} {printable.currencyCode}</div>
          </div>
        </div>
      )}

      {selectedInvoice && (
        <form onSubmit={handlePay} className="card no-print" style={{ marginBottom: '1rem' }}>
          <h3 style={{ marginTop: 0 }}>
            Record Payment — {selectedInvoice.invoiceNumber} (Outstanding: {selectedInvoice.outstandingBalance.toFixed(2)})
          </h3>
          <div className="form-grid">
            <div>
              <label className="field-label" htmlFor="pay-amount">Amount</label>
              <input
                id="pay-amount"
                type="number"
                step="0.01"
                max={selectedInvoice.outstandingBalance}
                className="input"
                required
                value={amount}
                onChange={(e) => setAmount(e.target.value)}
              />
            </div>
            <div>
              <label className="field-label" htmlFor="pay-method">Method</label>
              <select id="pay-method" className="select" value={method} onChange={(e) => setMethod(e.target.value as PaymentMethod)}>
                <option value="Cash">Cash</option>
                <option value="Card">Card</option>
                <option value="BankTransfer">BankTransfer</option>
                <option value="MobileWallet">MobileWallet</option>
              </select>
            </div>
            <div>
              <label className="field-label" htmlFor="pay-ref">Reference #</label>
              <input id="pay-ref" className="input" value={reference} onChange={(e) => setReference(e.target.value)} />
            </div>
          </div>
          <div style={{ display: 'flex', gap: '0.5rem', marginTop: '0.85rem' }}>
            <button type="submit" className="btn btn-primary">Post Payment</button>
            <button type="button" className="btn" onClick={() => setSelectedInvoice(null)}>Cancel</button>
          </div>
        </form>
      )}

      <div className="tabs no-print">
        <button type="button" className={`tab-btn${tab === 'invoices' ? ' active' : ''}`} onClick={() => setTab('invoices')}>Invoices ({invoices.length})</button>
        <button type="button" className={`tab-btn${tab === 'payments' ? ' active' : ''}`} onClick={() => setTab('payments')}>Payments Ledger ({payments.length})</button>
      </div>

      {tab === 'invoices' && (
        <div className="card table-wrap no-print">
          <label style={{ display: 'inline-flex', alignItems: 'center', gap: '0.4rem', marginBottom: '0.75rem', fontSize: '0.86rem' }}>
            <input type="checkbox" checked={outstandingOnly} onChange={(e) => setOutstandingOnly(e.target.checked)} />
            Show Outstanding Balances Only
          </label>
          <table>
            <thead>
              <tr><th>Invoice #</th><th>Patient</th><th>Total</th><th>Paid</th><th>Outstanding</th><th>Status</th><th>Actions</th></tr>
            </thead>
            <tbody>
              {invoices.map((inv) => (
                <tr key={inv.id}>
                  <td><code>{inv.invoiceNumber}</code></td>
                  <td>{inv.patientName}</td>
                  <td>{inv.totalAmount.toFixed(2)}</td>
                  <td>{inv.paidAmount.toFixed(2)}</td>
                  <td style={{ fontWeight: 700 }}>{inv.outstandingBalance.toFixed(2)}</td>
                  <td><span className="badge badge-blue">{inv.status}</span></td>
                  <td style={{ display: 'flex', gap: '0.35rem', flexWrap: 'wrap' }}>
                    {inv.status === 'Draft' && (
                      <button type="button" className="btn btn-sm btn-primary" onClick={() => handleIssue(inv.id)}>Issue</button>
                    )}
                    {(inv.status === 'Issued' || inv.status === 'PartiallyPaid') && (
                      <button
                        type="button"
                        className="btn btn-sm btn-primary"
                        onClick={() => {
                          setSelectedInvoice(inv);
                          setAmount(inv.outstandingBalance.toFixed(2));
                        }}
                      >
                        Pay
                      </button>
                    )}
                    {(inv.status === 'Draft' || (inv.status === 'Issued' && inv.paidAmount === 0)) && (
                      <button type="button" className="btn btn-sm btn-danger" onClick={() => handleVoid(inv)}>Void</button>
                    )}
                    <button type="button" className="btn btn-sm" onClick={() => handleOpenPrint(inv.id)}>
                      <Printer size={14} /> Print
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {tab === 'payments' && (
        <div className="card table-wrap no-print">
          <table>
            <thead>
              <tr><th>Paid At</th><th>Invoice #</th><th>Patient</th><th>Method</th><th>Amount</th><th>Reference</th></tr>
            </thead>
            <tbody>
              {payments.map((p) => (
                <tr key={p.id}>
                  <td>{new Date(p.paidAtUtc).toLocaleString()}</td>
                  <td><code>{p.invoiceNumber}</code></td>
                  <td>{p.patientName}</td>
                  <td><span className="badge badge-green">{p.paymentMethod}</span></td>
                  <td style={{ fontWeight: 700 }}>{p.amount.toFixed(2)}</td>
                  <td>{p.referenceNumber ?? '—'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
};
