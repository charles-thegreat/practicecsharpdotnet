import { useState, type FormEvent } from 'react'
import { api, ApiError, errorMessage, PRIORITIES, todayIso, type EquipmentSummary, type Priority } from '../api.ts'

interface Props {
  equipment: EquipmentSummary[]
  onCreated: (id: number) => void
}

export function NewWorkOrderForm({ equipment, onCreated }: Props) {
  const [title, setTitle] = useState('')
  const [equipmentId, setEquipmentId] = useState('')
  const [priority, setPriority] = useState<Priority>('Medium')
  const [dueDate, setDueDate] = useState('')
  const [description, setDescription] = useState('')
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<ApiError | string | null>(null)

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setSaving(true)
    setError(null)
    try {
      const created = await api.createWorkOrder({
        title,
        description,
        priority,
        equipmentId: Number(equipmentId),
        dueDate: dueDate || null,
      })
      setTitle('')
      setEquipmentId('')
      setPriority('Medium')
      setDueDate('')
      setDescription('')
      onCreated(created.id)
    } catch (e) {
      setError(e instanceof ApiError ? e : errorMessage(e))
    } finally {
      setSaving(false)
    }
  }

  const fieldError = (field: string) =>
    error instanceof ApiError && error.errorsFor(field).length > 0 ? (
      <span className="field-error">{error.errorsFor(field).join(' ')}</span>
    ) : null

  const generalError =
    typeof error === 'string' ? error : error && Object.keys(error.fieldErrors).length === 0 ? error.message : null

  return (
    <form className="card form" onSubmit={handleSubmit} noValidate>
      <h2>New work order</h2>

      <label>
        Title
        <input value={title} onChange={(e) => setTitle(e.target.value)} placeholder="e.g. Hydraulic leak at press 2" />
        {fieldError('Title')}
      </label>

      <label>
        Equipment
        <select value={equipmentId} onChange={(e) => setEquipmentId(e.target.value)}>
          <option value="">Choose equipment…</option>
          {equipment
            .filter((e) => e.isActive)
            .map((e) => (
              <option key={e.id} value={e.id}>
                {e.assetTag} · {e.name} ({e.line})
              </option>
            ))}
        </select>
        {fieldError('EquipmentId')}
      </label>

      <div className="form-row">
        <label>
          Priority
          <select value={priority} onChange={(e) => setPriority(e.target.value as Priority)}>
            {PRIORITIES.map((p) => (
              <option key={p} value={p}>
                {p}
              </option>
            ))}
          </select>
          {fieldError('Priority')}
        </label>

        <label>
          Due date
          <input type="date" value={dueDate} min={todayIso()} onChange={(e) => setDueDate(e.target.value)} />
          {fieldError('DueDate')}
        </label>
      </div>

      <label>
        Description
        <textarea rows={4} value={description} onChange={(e) => setDescription(e.target.value)} />
        {fieldError('Description')}
      </label>

      {generalError && <p className="error">{generalError}</p>}

      <button type="submit" className="primary" disabled={saving}>
        {saving ? 'Saving…' : 'Create work order'}
      </button>
    </form>
  )
}
