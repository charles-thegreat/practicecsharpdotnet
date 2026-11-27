import { useEffect, useState } from 'react'
import {
  api,
  ApiError,
  errorMessage,
  formatDate,
  formatDateTime,
  statusLabel,
  type Status,
  type TechnicianSummary,
  type WorkOrderDetail,
} from '../api.ts'

interface Props {
  id: number
  technicians: TechnicianSummary[]
  version: number
  onChanged: () => void
  onClose: () => void
}

const ACTION_LABELS: Record<Status, string> = {
  Open: 'Reopen',
  InProgress: 'Start work',
  OnHold: 'Put on hold',
  Completed: 'Complete',
  Cancelled: 'Cancel',
}

export function WorkOrderDetailPanel({ id, technicians, version, onChanged, onClose }: Props) {
  const [workOrder, setWorkOrder] = useState<WorkOrderDetail | null>(null)
  const [loadError, setLoadError] = useState<string | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)
  const [technicianId, setTechnicianId] = useState('')
  const [downtime, setDowntime] = useState('')
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    let ignore = false
    api
      .getWorkOrder(id)
      .then((w) => {
        if (ignore) return
        setWorkOrder(w)
        setTechnicianId(w.technician ? String(w.technician.id) : '')
        setLoadError(null)
      })
      .catch((e) => !ignore && setLoadError(errorMessage(e)))
    return () => {
      ignore = true
    }
  }, [id, version])

  async function run(action: () => Promise<WorkOrderDetail>) {
    setBusy(true)
    setActionError(null)
    try {
      setWorkOrder(await action())
      onChanged()
    } catch (e) {
      setActionError(e instanceof ApiError ? e.message : errorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  if (loadError) {
    return (
      <aside className="card detail">
        <PanelHeader title={`Work order #${id}`} onClose={onClose} />
        <p className="error">Couldn't load this work order: {loadError}</p>
      </aside>
    )
  }

  if (!workOrder) {
    return (
      <aside className="card detail">
        <PanelHeader title={`Work order #${id}`} onClose={onClose} />
        <p className="muted">Loading…</p>
      </aside>
    )
  }

  const isOpen = workOrder.allowedNextStatuses.length > 0
  const activeTechnicians = technicians.filter((t) => t.isActive)

  return (
    <aside className="card detail">
      <PanelHeader title={`#${workOrder.id} ${workOrder.title}`} onClose={onClose} />
      <p>
        <span className={`badge status-${workOrder.status}`}>{statusLabel(workOrder.status)}</span>{' '}
        <span className={`chip priority-${workOrder.priority}`}>{workOrder.priority}</span>{' '}
        {workOrder.isOverdue && <span className="chip overdue-chip">Overdue</span>}
      </p>
      {workOrder.description && <p>{workOrder.description}</p>}

      <dl>
        <dt>Equipment</dt>
        <dd>
          <span className="mono">{workOrder.equipment.assetTag}</span> {workOrder.equipment.name} ({workOrder.equipment.line})
        </dd>
        <dt>Technician</dt>
        <dd>{workOrder.technician?.name ?? 'Unassigned'}</dd>
        <dt>Reported</dt>
        <dd>{formatDateTime(workOrder.reportedAt)}</dd>
        <dt>Due</dt>
        <dd>{formatDate(workOrder.dueDate)}</dd>
        <dt>Started</dt>
        <dd>{formatDateTime(workOrder.startedAt)}</dd>
        <dt>Completed</dt>
        <dd>{formatDateTime(workOrder.completedAt)}</dd>
        {workOrder.downtimeMinutes !== null && (
          <>
            <dt>Downtime</dt>
            <dd>{workOrder.downtimeMinutes} min</dd>
          </>
        )}
      </dl>

      {isOpen && (
        <>
          <h3>Technician</h3>
          <div className="row">
            <select aria-label="Assign technician" value={technicianId} onChange={(e) => setTechnicianId(e.target.value)}>
              <option value="">Unassigned</option>
              {activeTechnicians.map((t) => (
                <option key={t.id} value={t.id}>
                  {t.name} · {t.specialty}, {t.shift} ({t.openAssignments} open)
                </option>
              ))}
            </select>
            <button
              type="button"
              disabled={busy || technicianId === String(workOrder.technician?.id ?? '')}
              onClick={() => run(() => api.assignTechnician(workOrder.id, technicianId ? Number(technicianId) : null))}
            >
              Save
            </button>
          </div>

          <h3>Status</h3>
          {workOrder.allowedNextStatuses.includes('Completed') && (
            <label className="row">
              Downtime (minutes)
              <input
                type="number"
                min={0}
                value={downtime}
                onChange={(e) => setDowntime(e.target.value)}
                placeholder="0 if none"
                className="short"
              />
            </label>
          )}
          <div className="row">
            {workOrder.allowedNextStatuses.map((next) => (
              <button
                key={next}
                type="button"
                disabled={busy}
                className={next === 'Completed' ? 'primary' : ''}
                onClick={() =>
                  run(() =>
                    api.changeStatus(
                      workOrder.id,
                      next,
                      next === 'Completed' && downtime !== '' ? Number(downtime) : undefined,
                    ),
                  )
                }
              >
                {ACTION_LABELS[next]}
              </button>
            ))}
          </div>
        </>
      )}

      {actionError && <p className="error">{actionError}</p>}
    </aside>
  )
}

function PanelHeader({ title, onClose }: { title: string; onClose: () => void }) {
  return (
    <div className="toolbar">
      <h2>{title}</h2>
      <button type="button" onClick={onClose} aria-label="Close">
        ✕
      </button>
    </div>
  )
}
