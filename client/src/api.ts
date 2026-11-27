export type Priority = 'Low' | 'Medium' | 'High' | 'Critical'
export type Status = 'Open' | 'InProgress' | 'OnHold' | 'Completed' | 'Cancelled'

export const PRIORITIES: Priority[] = ['Critical', 'High', 'Medium', 'Low']
export const STATUSES: Status[] = ['Open', 'InProgress', 'OnHold', 'Completed', 'Cancelled']

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export interface WorkOrderListItem {
  id: number
  title: string
  priority: Priority
  status: Status
  assetTag: string
  equipmentName: string
  line: string
  technicianName: string | null
  reportedAt: string
  dueDate: string | null
  isOverdue: boolean
}

export interface WorkOrderDetail {
  id: number
  title: string
  description: string
  priority: Priority
  status: Status
  equipment: { id: number; assetTag: string; name: string; line: string }
  technician: { id: number; name: string } | null
  reportedAt: string
  dueDate: string | null
  startedAt: string | null
  completedAt: string | null
  downtimeMinutes: number | null
  isOverdue: boolean
  allowedNextStatuses: Status[]
}

export interface WorkOrderFilters {
  status?: Status
  priority?: Priority
  equipmentId?: number
  technicianId?: number
  unassigned?: boolean
  page: number
  pageSize: number
}

export interface NewWorkOrder {
  title: string
  description: string
  priority: Priority
  equipmentId: number
  dueDate: string | null
}

export interface EquipmentSummary {
  id: number
  assetTag: string
  name: string
  line: string
  type: string
  isActive: boolean
  openWorkOrders: number
  downtimeMinutesLast90Days: number
}

export interface TechnicianSummary {
  id: number
  name: string
  specialty: string
  shift: string
  isActive: boolean
  openAssignments: number
}

export interface CountByKey {
  key: string
  count: number
}

export interface Dashboard {
  open: number
  inProgress: number
  onHold: number
  overdue: number
  unassigned: number
  completedLast7Days: number
  openByPriority: CountByKey[]
  openByLine: CountByKey[]
}

export interface RepairTimeReport {
  days: number
  averageRepairHours: number | null
  byEquipment: {
    equipmentId: number
    assetTag: string
    equipmentName: string
    line: string
    completedCount: number
    averageRepairHours: number
  }[]
}

const baseUrl = import.meta.env.VITE_API_URL ?? 'http://localhost:5080'

/** An error response from the API. `fieldErrors` holds validation messages keyed by field. */
export class ApiError extends Error {
  readonly status: number
  readonly fieldErrors: Record<string, string[]>

  constructor(status: number, message: string, fieldErrors: Record<string, string[]> = {}) {
    super(message)
    this.status = status
    this.fieldErrors = fieldErrors
  }

  /** Messages for one field, matching the API's key case-insensitively. */
  errorsFor(field: string): string[] {
    const key = Object.keys(this.fieldErrors).find((k) => k.toLowerCase() === field.toLowerCase())
    return key ? this.fieldErrors[key] : []
  }
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${baseUrl}${path}`, {
    ...init,
    headers: { 'Content-Type': 'application/json', ...init?.headers },
  })

  if (!response.ok) {
    let message = `${response.status} ${response.statusText}`
    let fieldErrors: Record<string, string[]> = {}
    try {
      const problem = (await response.json()) as { title?: string; detail?: string; errors?: Record<string, string[]> }
      fieldErrors = problem.errors ?? {}
      message = problem.detail ?? (Object.values(fieldErrors).flat().join(' ') || problem.title || message)
    } catch {
      // Not a JSON body; keep the status line.
    }
    throw new ApiError(response.status, message, fieldErrors)
  }

  return (await response.json()) as T
}

function toQuery(filters: WorkOrderFilters): string {
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(filters)) {
    if (value !== undefined && value !== false && value !== '') {
      params.set(key, String(value))
    }
  }
  return params.toString()
}

const json = (body: unknown) => JSON.stringify(body)

export const api = {
  listWorkOrders: (filters: WorkOrderFilters) =>
    request<PagedResult<WorkOrderListItem>>(`/api/work-orders?${toQuery(filters)}`),
  getWorkOrder: (id: number) => request<WorkOrderDetail>(`/api/work-orders/${id}`),
  createWorkOrder: (body: NewWorkOrder) =>
    request<WorkOrderDetail>('/api/work-orders', { method: 'POST', body: json(body) }),
  assignTechnician: (id: number, technicianId: number | null) =>
    request<WorkOrderDetail>(`/api/work-orders/${id}/technician`, { method: 'PUT', body: json({ technicianId }) }),
  changeStatus: (id: number, status: Status, downtimeMinutes?: number) =>
    request<WorkOrderDetail>(`/api/work-orders/${id}/status`, { method: 'PUT', body: json({ status, downtimeMinutes }) }),
  listEquipment: () => request<EquipmentSummary[]>('/api/equipment'),
  listTechnicians: () => request<TechnicianSummary[]>('/api/technicians'),
  getDashboard: () => request<Dashboard>('/api/reports/dashboard'),
  getRepairTime: (days: number) => request<RepairTimeReport>(`/api/reports/repair-time?days=${days}`),
}

export function statusLabel(status: Status): string {
  return status === 'InProgress' ? 'In progress' : status === 'OnHold' ? 'On hold' : status
}

export function errorMessage(error: unknown): string {
  return error instanceof Error ? error.message : String(error)
}

export function formatDateTime(iso: string | null): string {
  return iso ? new Date(iso).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' }) : '—'
}

export function formatDate(isoDate: string | null): string {
  if (!isoDate) return '—'
  const [y, m, d] = isoDate.split('-').map(Number)
  return new Date(y, m - 1, d).toLocaleDateString(undefined, { dateStyle: 'medium' })
}

export function todayIso(): string {
  const now = new Date()
  const local = new Date(now.getTime() - now.getTimezoneOffset() * 60_000)
  return local.toISOString().slice(0, 10)
}
