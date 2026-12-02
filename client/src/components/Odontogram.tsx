import React, { useMemo, useState } from 'react';
import { clinicApi } from '../api/clinicApi';
import { extractErrorMessage } from '../api/http';
import type {
  DentitionType,
  PatientDentalChart,
  PatientToothChartItem,
  ToothConditionStatus,
  ToothConditionType,
  ToothStructuralStatus
} from '../types/api';

interface OdontogramProps {
  chart: PatientDentalChart;
  canEdit: boolean;
  onUpdated: () => Promise<void>;
}

const PERMANENT_UPPER_RIGHT = [18, 17, 16, 15, 14, 13, 12, 11];
const PERMANENT_UPPER_LEFT = [21, 22, 23, 24, 25, 26, 27, 28];
const PERMANENT_LOWER_RIGHT = [48, 47, 46, 45, 44, 43, 42, 41];
const PERMANENT_LOWER_LEFT = [31, 32, 33, 34, 35, 36, 37, 38];

const PRIMARY_UPPER_RIGHT = [55, 54, 53, 52, 51];
const PRIMARY_UPPER_LEFT = [61, 62, 63, 64, 65];
const PRIMARY_LOWER_RIGHT = [85, 84, 83, 82, 81];
const PRIMARY_LOWER_LEFT = [71, 72, 73, 74, 75];

const STRUCTURAL_STATUSES: ToothStructuralStatus[] = [
  'Present', 'Missing', 'Extracted', 'Impacted', 'Implant', 'Crown', 'RootCanalTreated'
];

const CONDITION_TYPES: ToothConditionType[] = [
  'Caries', 'Filling', 'Crown', 'RootCanal', 'Fracture', 'Sealant', 'Mobility', 'Abscess', 'ExtractionNeeded', 'Other'
];

const CONDITION_STATUSES: ToothConditionStatus[] = ['Planned', 'Existing', 'Completed', 'Resolved'];

function surfaceColor(tooth: PatientToothChartItem, surfaceCode: string): string {
  const match = tooth.conditions.find(
    (c) => c.surfaceCode === surfaceCode && c.conditionStatus !== 'Resolved'
  );
  if (!match) return '#ffffff';
  if (match.conditionStatus === 'Planned' || match.conditionType === 'Caries' || match.conditionType === 'Abscess' || match.conditionType === 'Fracture') {
    return '#ef4444';
  }
  return '#2563eb';
}

export const Odontogram: React.FC<OdontogramProps> = ({ chart, canEdit, onUpdated }) => {
  const [dentition, setDentition] = useState<DentitionType>('Permanent');
  const [selectedFdi, setSelectedFdi] = useState<number>(11);
  const [selectedSurface, setSelectedSurface] = useState<string>('O');
  const [conditionType, setConditionType] = useState<ToothConditionType>('Caries');
  const [conditionStatus, setConditionStatus] = useState<ToothConditionStatus>('Planned');
  const [material, setMaterial] = useState<string>('');
  const [notes, setNotes] = useState<string>('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const toothMap = useMemo(() => {
    const map = new Map<number, PatientToothChartItem>();
    chart.teeth.forEach((t) => map.set(t.fdiCode, t));
    return map;
  }, [chart]);

  const selectedTooth = toothMap.get(selectedFdi);

  const summary = useMemo(() => {
    let plannedOrActive = 0;
    let completedOrExisting = 0;
    let missingOrExtracted = 0;
    chart.teeth.forEach((t) => {
      if (t.structuralStatus === 'Missing' || t.structuralStatus === 'Extracted') missingOrExtracted++;
      t.conditions.forEach((c) => {
        if (c.conditionStatus === 'Resolved') return;
        if (c.conditionStatus === 'Planned' || c.conditionType === 'Caries' || c.conditionType === 'Abscess' || c.conditionType === 'Fracture') {
          plannedOrActive++;
        } else {
          completedOrExisting++;
        }
      });
    });
    return { plannedOrActive, completedOrExisting, missingOrExtracted };
  }, [chart]);

  const handleSelectTooth = (tooth: PatientToothChartItem) => {
    setSelectedFdi(tooth.fdiCode);
    setSelectedSurface(tooth.isAnterior ? 'I' : 'O');
    setError(null);
  };

  const handleStatusChange = async (newStatus: ToothStructuralStatus) => {
    if (!canEdit || !selectedTooth) return;
    setBusy(true);
    setError(null);
    try {
      await clinicApi.updateToothStatus(chart.patientId, selectedTooth.fdiCode, newStatus);
      await onUpdated();
    } catch (e) {
      setError(extractErrorMessage(e));
    } finally {
      setBusy(false);
    }
  };

  const handleAddCondition = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!canEdit || !selectedTooth) return;
    setBusy(true);
    setError(null);
    try {
      await clinicApi.recordToothCondition(chart.patientId, {
        fdiToothCode: selectedTooth.fdiCode,
        surfaceCode: selectedSurface || undefined,
        conditionType,
        conditionStatus,
        material: material || undefined,
        notes: notes || undefined
      });
      setMaterial('');
      setNotes('');
      await onUpdated();
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setBusy(false);
    }
  };

  const renderTooth = (fdi: number) => {
    const tooth = toothMap.get(fdi);
    if (!tooth) return null;

    const isMissing = tooth.structuralStatus === 'Missing' || tooth.structuralStatus === 'Extracted';
    const centerCode = tooth.isAnterior ? 'I' : 'O';
    const isRightQuadrant = tooth.quadrant === 1 || tooth.quadrant === 4 || tooth.quadrant === 5 || tooth.quadrant === 8;
    const leftCode = isRightQuadrant ? 'D' : 'M';
    const rightCode = isRightQuadrant ? 'M' : 'D';
    const topCode = tooth.arch === 'Maxillary' ? 'B' : 'L';
    const bottomCode = tooth.arch === 'Maxillary' ? 'P' : 'B';

    return (
      <button
        key={fdi}
        type="button"
        className={`tooth-tile${selectedFdi === fdi ? ' selected' : ''}`}
        onClick={() => handleSelectTooth(tooth)}
        aria-label={`Tooth ${fdi} - ${tooth.toothName} (${tooth.structuralStatus})`}
        title={`${fdi}: ${tooth.toothName} (${tooth.structuralStatus})`}
      >
        <svg width="36" height="36" viewBox="0 0 40 40" style={{ opacity: isMissing ? 0.35 : 1 }}>
          <polygon points="2,2 38,2 30,10 10,10" fill={surfaceColor(tooth, topCode)} stroke="#475569" strokeWidth="1.2" />
          <polygon points="10,30 30,30 38,38 2,38" fill={surfaceColor(tooth, bottomCode)} stroke="#475569" strokeWidth="1.2" />
          <polygon points="2,2 10,10 10,30 2,38" fill={surfaceColor(tooth, leftCode)} stroke="#475569" strokeWidth="1.2" />
          <polygon points="38,2 38,38 30,30 30,10" fill={surfaceColor(tooth, rightCode)} stroke="#475569" strokeWidth="1.2" />
          <rect x="10" y="10" width="20" height="20" fill={surfaceColor(tooth, centerCode)} stroke="#475569" strokeWidth="1.2" />
          {isMissing && (
            <>
              <line x1="4" y1="4" x2="36" y2="36" stroke="#b91c1c" strokeWidth="2.5" />
              <line x1="36" y1="4" x2="4" y2="36" stroke="#b91c1c" strokeWidth="2.5" />
            </>
          )}
        </svg>
        <span className="tooth-code">{fdi}</span>
      </button>
    );
  };

  const upperRight = dentition === 'Permanent' ? PERMANENT_UPPER_RIGHT : PRIMARY_UPPER_RIGHT;
  const upperLeft = dentition === 'Permanent' ? PERMANENT_UPPER_LEFT : PRIMARY_UPPER_LEFT;
  const lowerRight = dentition === 'Permanent' ? PERMANENT_LOWER_RIGHT : PRIMARY_LOWER_RIGHT;
  const lowerLeft = dentition === 'Permanent' ? PERMANENT_LOWER_LEFT : PRIMARY_LOWER_LEFT;

  const validSurfaces = selectedTooth?.isAnterior ? ['M', 'D', 'I', 'F', 'L', 'P'] : ['M', 'D', 'O', 'B', 'L', 'P'];

  return (
    <div className="odontogram-grid">
      <div className="card">
        <div className="page-header" style={{ marginBottom: '1rem' }}>
          <div style={{ display: 'flex', gap: '0.5rem' }}>
            <button
              type="button"
              className={`btn btn-sm${dentition === 'Permanent' ? ' btn-primary' : ''}`}
              onClick={() => {
                setDentition('Permanent');
                setSelectedFdi(11);
              }}
            >
              Permanent (11–48)
            </button>
            <button
              type="button"
              className={`btn btn-sm${dentition === 'Primary' ? ' btn-primary' : ''}`}
              onClick={() => {
                setDentition('Primary');
                setSelectedFdi(51);
              }}
            >
              Primary / Deciduous (51–85)
            </button>
          </div>
          <div style={{ display: 'flex', gap: '0.5rem', fontSize: '0.78rem', flexWrap: 'wrap' }}>
            <span className="badge badge-blue">Blue: Existing / Completed ({summary.completedOrExisting})</span>
            <span className="badge badge-red">Red: Planned / Caries ({summary.plannedOrActive})</span>
            <span className="badge badge-gray">X: Missing / Extracted ({summary.missingOrExtracted})</span>
          </div>
        </div>

        <div style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
          <div>
            <div className="field-label" style={{ textAlign: 'center', marginBottom: '0.5rem' }}>Maxillary (Upper Arch)</div>
            <div className="arch-row">
              {upperRight.map(renderTooth)}
              <div className="arch-divider" />
              {upperLeft.map(renderTooth)}
            </div>
          </div>

          <hr style={{ width: '100%', border: 0, borderTop: '1px dashed var(--border)' }} />

          <div>
            <div className="arch-row">
              {lowerRight.map(renderTooth)}
              <div className="arch-divider" />
              {lowerLeft.map(renderTooth)}
            </div>
            <div className="field-label" style={{ textAlign: 'center', marginTop: '0.5rem' }}>Mandibular (Lower Arch)</div>
          </div>
        </div>
      </div>

      <div className="card">
        {selectedTooth ? (
          <>
            <h3 style={{ marginTop: 0, marginBottom: '0.25rem' }}>Tooth {selectedTooth.fdiCode}</h3>
            <div style={{ color: 'var(--text-muted)', fontSize: '0.85rem', marginBottom: '0.85rem' }}>
              {selectedTooth.toothName} ({selectedTooth.arch})
            </div>

            {error && <div className="error-banner">{error}</div>}

            <div style={{ marginBottom: '1rem' }}>
              <label className="field-label" htmlFor="tooth-struct">Structural Status</label>
              <select
                id="tooth-struct"
                className="select"
                disabled={!canEdit || busy}
                value={selectedTooth.structuralStatus}
                onChange={(e) => handleStatusChange(e.target.value as ToothStructuralStatus)}
              >
                {STRUCTURAL_STATUSES.map((s) => (
                  <option key={s} value={s}>{s}</option>
                ))}
              </select>
            </div>

            {canEdit && (
              <form onSubmit={handleAddCondition} style={{ display: 'flex', flexDirection: 'column', gap: '0.65rem', marginBottom: '1rem', paddingTop: '0.75rem', borderTop: '1px solid var(--border)' }}>
                <div style={{ fontWeight: 600, fontSize: '0.9rem' }}>Record Surface Condition</div>

                <div>
                  <label className="field-label" htmlFor="surface-select">Surface</label>
                  <select id="surface-select" className="select" value={selectedSurface} onChange={(e) => setSelectedSurface(e.target.value)}>
                    <option value="">Whole Tooth</option>
                    {validSurfaces.map((sf) => (
                      <option key={sf} value={sf}>{sf}</option>
                    ))}
                  </select>
                </div>

                <div className="form-grid" style={{ gridTemplateColumns: '1fr 1fr' }}>
                  <div>
                    <label className="field-label" htmlFor="cond-type">Condition</label>
                    <select id="cond-type" className="select" value={conditionType} onChange={(e) => setConditionType(e.target.value as ToothConditionType)}>
                      {CONDITION_TYPES.map((t) => <option key={t} value={t}>{t}</option>)}
                    </select>
                  </div>
                  <div>
                    <label className="field-label" htmlFor="cond-status">Status</label>
                    <select id="cond-status" className="select" value={conditionStatus} onChange={(e) => setConditionStatus(e.target.value as ToothConditionStatus)}>
                      {CONDITION_STATUSES.map((s) => <option key={s} value={s}>{s}</option>)}
                    </select>
                  </div>
                </div>

                <input
                  className="input"
                  placeholder="Material (e.g. Composite, Zirconia)"
                  value={material}
                  onChange={(e) => setMaterial(e.target.value)}
                />
                <input
                  className="input"
                  placeholder="Clinical note..."
                  value={notes}
                  onChange={(e) => setNotes(e.target.value)}
                />
                <button type="submit" className="btn btn-primary" disabled={busy}>
                  {busy ? 'Saving...' : 'Save Condition'}
                </button>
              </form>
            )}

            <div style={{ borderTop: '1px solid var(--border)', paddingTop: '0.75rem' }}>
              <div style={{ fontWeight: 600, fontSize: '0.88rem', marginBottom: '0.5rem' }}>
                History ({selectedTooth.conditions.length})
              </div>
              {selectedTooth.conditions.length === 0 ? (
                <div style={{ fontSize: '0.83rem', color: 'var(--text-muted)' }}>No recorded conditions for this tooth.</div>
              ) : (
                <div style={{ display: 'flex', flexDirection: 'column', gap: '0.45rem', maxHeight: '230px', overflowY: 'auto' }}>
                  {selectedTooth.conditions.map((c) => (
                    <div key={c.id} style={{ padding: '0.5rem', background: 'var(--surface-alt)', borderRadius: '6px', fontSize: '0.8rem' }}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', fontWeight: 600 }}>
                        <span>{c.conditionType}{c.surfaceCode ? ` (${c.surfaceCode})` : ''}</span>
                        <span className={`badge ${c.conditionStatus === 'Planned' ? 'badge-red' : 'badge-blue'}`}>{c.conditionStatus}</span>
                      </div>
                      {c.material && <div>Material: {c.material}</div>}
                      {c.notes && <div style={{ color: 'var(--text-muted)' }}>{c.notes}</div>}
                      <div style={{ color: 'var(--text-muted)', fontSize: '0.74rem', marginTop: '0.2rem' }}>
                        Dr. {c.doctorName} · {new Date(c.recordedAtUtc).toLocaleDateString()}
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>
          </>
        ) : (
          <div>Select a tooth on the chart.</div>
        )}
      </div>
    </div>
  );
};
