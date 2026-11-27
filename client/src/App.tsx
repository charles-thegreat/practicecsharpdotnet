import { useEffect, useState } from 'react'
import { api, errorMessage, type EquipmentSummary, type TechnicianSummary } from './api.ts'
import { DashboardCards } from './components/DashboardCards.tsx'
import { EquipmentTable } from './components/EquipmentTable.tsx'
import { NewWorkOrderForm } from './components/NewWorkOrderForm.tsx'
import { RepairTimeTable } from './components/RepairTimeTable.tsx'
import { WorkOrderDetailPanel } from './components/WorkOrderDetailPanel.tsx'
import { WorkOrderList } from './components/WorkOrderList.tsx'

type Tab = 'workOrders' | 'new' | 'equipment' | 'reports'

const TABS: [Tab, string][] = [
  ['workOrders', 'Work orders'],
  ['new', 'New work order'],
  ['equipment', 'Equipment'],
  ['reports', 'Reports'],
]

export default function App() {
  const [tab, setTab] = useState<Tab>('workOrders')
  const [selectedId, setSelectedId] = useState<number | null>(null)
  const [equipmentFilter, setEquipmentFilter] = useState<number | undefined>()
  const [equipment, setEquipment] = useState<EquipmentSummary[]>([])
  const [technicians, setTechnicians] = useState<TechnicianSummary[]>([])
  const [error, setError] = useState<string | null>(null)
  // Bumped after every change so each panel refetches its data.
  const [version, setVersion] = useState(0)
  const reload = () => setVersion((v) => v + 1)

  useEffect(() => {
    let ignore = false
    Promise.all([api.listEquipment(), api.listTechnicians()])
      .then(([e, t]) => {
        if (ignore) return
        setEquipment(e)
        setTechnicians(t)
      })
      .catch((e) => !ignore && setError(errorMessage(e)))
    return () => {
      ignore = true
    }
  }, [version])

  return (
    <main>
      <header>
        <h1>Plant Maintenance</h1>
        <nav>
          {TABS.map(([key, label]) => (
            <button key={key} type="button" className={tab === key ? 'tab active' : 'tab'} onClick={() => setTab(key)}>
              {label}
            </button>
          ))}
        </nav>
      </header>

      {error && (
        <p className="error banner" role="alert">
          {error}
          <button type="button" onClick={() => setError(null)}>
            Dismiss
          </button>
        </p>
      )}

      <DashboardCards version={version} onError={setError} />

      {tab === 'workOrders' && (
        <div className={selectedId ? 'split' : ''}>
          <WorkOrderList
            key={equipmentFilter ?? 'all'}
            equipment={equipment}
            technicians={technicians}
            selectedId={selectedId}
            presetEquipmentId={equipmentFilter}
            version={version}
            onSelect={setSelectedId}
            onError={setError}
          />
          {selectedId && (
            <WorkOrderDetailPanel
              key={selectedId}
              id={selectedId}
              technicians={technicians}
              version={version}
              onChanged={reload}
              onClose={() => setSelectedId(null)}
            />
          )}
        </div>
      )}

      {tab === 'new' && (
        <NewWorkOrderForm
          equipment={equipment}
          onCreated={(id) => {
            reload()
            setEquipmentFilter(undefined)
            setSelectedId(id)
            setTab('workOrders')
          }}
        />
      )}

      {tab === 'equipment' && (
        <EquipmentTable
          equipment={equipment}
          onShowWorkOrders={(id) => {
            setEquipmentFilter(id)
            setSelectedId(null)
            setTab('workOrders')
          }}
        />
      )}

      {tab === 'reports' && <RepairTimeTable version={version} onError={setError} />}
    </main>
  )
}
