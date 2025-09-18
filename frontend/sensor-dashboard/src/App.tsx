import { useEffect, useMemo, useRef, useState } from 'react'
import './App.css'
import {
  Chart,
  LineController,
  LineElement,
  PointElement,
  LinearScale,
  TimeScale,
  Tooltip,
  Legend,
} from 'chart.js'
import 'chartjs-adapter-luxon'
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'

Chart.register(LineController, LineElement, PointElement, LinearScale, TimeScale, Tooltip, Legend)

type SensorReading = {
  id?: number
  sensorId: string
  value: number
  timestamp: string
}

const API_BASE = import.meta.env.VITE_API_BASE as string

function App() {
  const canvasRef = useRef<HTMLCanvasElement | null>(null)
  const chartRef = useRef<Chart<'line'> | null>(null)
  const [alerts, setAlerts] = useState<SensorReading[]>([])
  const [stats, setStats] = useState<{ count: number; avg: number; max: number; min: number } | null>(null)

  // Init chart once
  useEffect(() => {
    if (!canvasRef.current) return
    const ctx = canvasRef.current.getContext('2d')!
    const chart = new Chart(ctx, {
      type: 'line',
      data: {
        datasets: [
          {
            label: 'Sensor Values',
            data: [],
            parsing: false,
            borderColor: '#4f46e5',
            borderWidth: 1,
            pointRadius: 0,
            tension: 0.2,
          },
        ],
      },
      options: {
        animation: false,
        normalized: true,
        responsive: true,
        maintainAspectRatio: false,
        plugins: {
          legend: { display: false },
        },
        scales: {
          x: {
            type: 'time',
            time: { unit: 'second', tooltipFormat: "HH:mm:ss" },
            adapters: {},
          },
          y: {
            type: 'linear',
            beginAtZero: true,
            suggestedMax: 200,
          },
        },
      },
    })
    chartRef.current = chart
    return () => chart.destroy()
  }, [])

  // Connect SignalR
  useEffect(() => {
    const conn = new HubConnectionBuilder()
      .withUrl(`${API_BASE}/hub/sensors`)
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Error)
      .build()

    const onReadings = (batch: SensorReading[]) => {
      const chart = chartRef.current
      if (!chart) return
      const dataset = chart.data.datasets[0]
      const newPoints = batch.map(r => ({ x: new Date(r.timestamp), y: r.value }))

      // Keep at most 100k points
      const data = dataset.data as any[]
      data.push(...newPoints)
      if (data.length > 100000) {
        data.splice(0, data.length - 100000)
      }

      // Alerts
      const anomalies = batch.filter(r => r.value > 150)
      if (anomalies.length) {
        setAlerts(prev => {
          const merged = [...anomalies.map(a => ({ ...a })), ...prev]
          return merged.slice(0, 100)
        })
      }

      chart.update('none')
    }

    conn.on('reading', onReadings)
    conn.start().catch(console.error)
    return () => {
      conn.off('reading', onReadings)
      conn.stop()
    }
  }, [])

  // Poll stats every 2s
  useEffect(() => {
    const tick = async () => {
      try {
        const res = await fetch(`${API_BASE}/api/readings/stats?minutes=1`)
        if (res.ok) setStats(await res.json())
      } catch {
        // ignore
      }
    }
    tick()
    const id = setInterval(tick, 2000)
    return () => clearInterval(id)
  }, [])

  const loadRecent = async (limit: number) => {
    try {
      const res = await fetch(`${API_BASE}/api/readings/recent?limit=${limit}`)
      if (!res.ok) return
      const data: SensorReading[] = await res.json()
      const points = data.map(r => ({ x: new Date(r.timestamp), y: r.value }))
      const chart = chartRef.current
      if (!chart) return
      const dataset = chart.data.datasets[0]
      ;(dataset.data as any[]) = points
      chart.update('none')
    } catch {}
  }

  return (
    <div style={{ display: 'grid', gridTemplateColumns: '2fr 1fr', gap: 16, height: '100vh', padding: 16 }}>
      <div style={{ display: 'grid', gridTemplateRows: '1fr auto', gap: 12 }}>
        <div style={{ position: 'relative', background: '#0b1020', border: '1px solid #1f2a44', borderRadius: 8 }}>
          <canvas ref={canvasRef} />
        </div>
        <div style={{ display: 'flex', gap: 16 }}>
          <Stat title="Avg" value={stats?.avg?.toFixed(1) ?? '-'} />
          <Stat title="Min" value={stats?.min?.toFixed(1) ?? '-'} />
          <Stat title="Max" value={stats?.max?.toFixed(1) ?? '-'} />
          <Stat title="Count(1m)" value={stats?.count?.toString() ?? '-'} />
          <button onClick={() => loadRecent(5000)}>Load last 5k</button>
          <button onClick={() => loadRecent(20000)}>Last 20k</button>
        </div>
      </div>
      <div>
        <h3>Alerts value greater than 150</h3>
        <div style={{ maxHeight: '90vh', overflow: 'auto', border: '1px solid #1f2a44', borderRadius: 8, padding: 8 }}>
          {alerts.length === 0 && <div>No alerts</div>}
          {alerts.map((a, i) => (
            <div key={i} style={{ display: 'flex', justifyContent: 'space-between', padding: '6px 4px', borderBottom: '1px solid #1f2a44' }}>
              <span>{a.sensorId}</span>
              <span>{new Date(a.timestamp).toLocaleTimeString()}</span>
              <strong style={{ color: '#ef4444' }}>{a.value.toFixed(2)}</strong>
            </div>
          ))}
        </div>
      </div>
    </div>
  )
}

function Stat({ title, value }: { title: string; value: string }) {
  return (
    <div style={{ background: '#0b1020', border: '1px solid #1f2a44', borderRadius: 8, padding: 12, minWidth: 120 }}>
      <div style={{ fontSize: 12, opacity: 0.7 }}>{title}</div>
      <div style={{ fontSize: 20, fontWeight: 600 }}>{value}</div>
    </div>
  )
}

export default App
