import { useEffect, useState } from 'react'

const apiBaseUrl = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5227'

function App() {
  const [status, setStatus] = useState('Checking...')

  useEffect(() => {
    fetch(`${apiBaseUrl}/health`)
      .then((response) => response.text())
      .then(setStatus)
      .catch(() => setStatus('Unreachable'))
  }, [])

  return (
    <main style={{ padding: '2rem' }}>
      <h1>Attendance Monitoring System PoC</h1>
      <p>
        API status: <strong data-testid="api-status">{status}</strong>
      </p>
    </main>
  )
}

export default App
