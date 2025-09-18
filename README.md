# Real-Time Sensor Analytics Dashboard

## Prerequisites
- .NET 7 SDK
- Node.js 18+

## Setup
```bash
# Backend
cd SensorApi
 dotnet build
 dotnet run
# backend runs at http://localhost:5103

# Frontend
cd ../frontend/sensor-dashboard
 npm install
 npm run dev
# open the printed localhost:5173 URL
```

## Features
- SignalR live stream (~1000 readings/sec)
- Live Chart.js line chart with Luxon time scale
- Alerts panel for values > 150
- Stats (avg/min/max/count over last 1 minute)
- Historical fetch: buttons load last 5k/20k points

## Notes
- SQLite database file is created alongside the API executable as `sensordata.db`
- Old data auto-purged after 24h (background service)
- CORS allows `http://localhost:5173`
