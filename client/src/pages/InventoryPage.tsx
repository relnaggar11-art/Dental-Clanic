import React, { useEffect, useState } from 'react';
import { AlertTriangle, PackagePlus } from 'lucide-react';
import { clinicApi } from '../api/clinicApi';
import { extractErrorMessage } from '../api/http';
import { useAuth } from '../context/AuthContext';
import type { InventoryItem, InventoryTransaction, InventoryTransactionType } from '../types/api';

export const InventoryPage: React.FC = () => {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('Admin');

  const [items, setItems] = useState<InventoryItem[]>([]);
  const [lowStock, setLowStock] = useState<InventoryItem[]>([]);
  const [historyTarget, setHistoryTarget] = useState<{ item: InventoryItem; txs: InventoryTransaction[] } | null>(null);
  const [error, setError] = useState<string | null>(null);

  const [sku, setSku] = useState('');
  const [name, setName] = useState('');
  const [category, setCategory] = useState('Consumables');
  const [unit, setUnit] = useState('Box');
  const [initialQty, setInitialQty] = useState('20');
  const [reorderLevel, setReorderLevel] = useState('5');
  const [unitCost, setUnitCost] = useState('150');

  const loadInventory = async () => {
    setError(null);
    try {
      const [allRes, lowRes] = await Promise.all([
        clinicApi.getInventory({ pageSize: 100 }),
        clinicApi.getLowStockInventory()
      ]);
      setItems(allRes.items);
      setLowStock(lowRes);
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  useEffect(() => {
    void loadInventory();
  }, []);

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    try {
      await clinicApi.createInventoryItem({
        sku,
        name,
        category,
        unit,
        initialQuantity: Number(initialQty),
        reorderLevel: Number(reorderLevel),
        unitCost: Number(unitCost)
      });
      setSku('');
      setName('');
      await loadInventory();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleAdjust = async (itemId: string, transactionType: InventoryTransactionType, quantityDelta: number) => {
    setError(null);
    try {
      await clinicApi.adjustInventoryStock(itemId, { transactionType, quantityDelta });
      await loadInventory();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <div className="page-header">
        <h1 className="page-title">Dental Supply Inventory</h1>
      </div>

      {error && <div className="error-banner">{error}</div>}

      {lowStock.length > 0 && (
        <div className="alert-banner">
          <AlertTriangle size={18} />
          <span>
            Low Stock Alert: {lowStock.map((i) => `${i.name} (${i.quantityOnHand} ${i.unit} left)`).join(', ')}
          </span>
        </div>
      )}

      {isAdmin && (
        <form onSubmit={handleCreate} className="card">
          <h3 style={{ marginTop: 0 }}><PackagePlus size={16} /> Add Supply Item</h3>
          <div className="form-grid">
            <input className="input" required placeholder="SKU (e.g. COMP-A2)" value={sku} onChange={(e) => setSku(e.target.value)} />
            <input className="input" required placeholder="Item Name" value={name} onChange={(e) => setName(e.target.value)} />
            <input className="input" required placeholder="Category" value={category} onChange={(e) => setCategory(e.target.value)} />
            <input className="input" required placeholder="Unit (Box, Syringe)" value={unit} onChange={(e) => setUnit(e.target.value)} />
            <input className="input" required type="number" placeholder="Initial Qty" value={initialQty} onChange={(e) => setInitialQty(e.target.value)} />
            <input className="input" required type="number" placeholder="Reorder Level" value={reorderLevel} onChange={(e) => setReorderLevel(e.target.value)} />
            <input className="input" required type="number" step="0.01" placeholder="Unit Cost" value={unitCost} onChange={(e) => setUnitCost(e.target.value)} />
          </div>
          <button type="submit" className="btn btn-primary" style={{ marginTop: '0.75rem' }}>Add Item</button>
        </form>
      )}

      <div className="card table-wrap">
        <table>
          <thead>
            <tr><th>SKU</th><th>Item</th><th>Category</th><th>On Hand</th><th>Reorder At</th><th>Status</th><th>Quick Adjust</th></tr>
          </thead>
          <tbody>
            {items.map((item) => (
              <tr key={item.id}>
                <td><code>{item.sku}</code></td>
                <td style={{ fontWeight: 600 }}>{item.name}</td>
                <td>{item.category}</td>
                <td>{item.quantityOnHand} {item.unit}</td>
                <td>{item.reorderLevel}</td>
                <td>
                  {item.isLowStock
                    ? <span className="badge badge-red">Low Stock</span>
                    : <span className="badge badge-green">In Stock</span>}
                </td>
                <td style={{ display: 'flex', gap: '0.35rem' }}>
                  <button type="button" className="btn btn-sm" onClick={() => handleAdjust(item.id, 'StockOut', 1)}>-1 Used</button>
                  <button type="button" className="btn btn-sm btn-primary" onClick={() => handleAdjust(item.id, 'StockIn', 5)}>+5 Restock</button>
                  <button
                    type="button"
                    className="btn btn-sm"
                    onClick={async () => {
                      setError(null);
                      try {
                        const txs = await clinicApi.getInventoryTransactions(item.id);
                        setHistoryTarget({ item, txs });
                      } catch (err) {
                        setError(extractErrorMessage(err));
                      }
                    }}
                  >
                    History
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {historyTarget && (
        <div className="modal-backdrop">
          <div className="card modal-panel">
            <div className="page-header" style={{ marginBottom: '0.75rem' }}>
              <h3 style={{ margin: 0 }}>Stock Ledger — {historyTarget.item.name}</h3>
              <button type="button" className="btn btn-sm" onClick={() => setHistoryTarget(null)}>Close</button>
            </div>
            {historyTarget.txs.length === 0 ? (
              <div style={{ color: 'var(--text-muted)' }}>No transactions recorded.</div>
            ) : (
              <table>
                <thead><tr><th>Time</th><th>Type</th><th>Delta</th><th>Balance</th><th>Notes</th></tr></thead>
                <tbody>
                  {historyTarget.txs.map((tx) => (
                    <tr key={tx.id}>
                      <td>{new Date(tx.occurredAtUtc).toLocaleString()}</td>
                      <td>{tx.transactionType}</td>
                      <td>{tx.quantityChange > 0 ? `+${tx.quantityChange}` : tx.quantityChange}</td>
                      <td>{tx.balanceAfter}</td>
                      <td>{tx.notes ?? '—'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </div>
        </div>
      )}
    </div>
  );
};
