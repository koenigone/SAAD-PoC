import MyAttendancePage from './pages/MyAttendancePage'

const apiBaseUrl = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5227'

// TEMPORARY until there is a module list: the seeded module occurrence (Development seed data).
const seededModule = {
  id: '00000000-0000-0000-0000-000000000401',
  name: 'SAAD5001 Software Architecture and Design',
}

function App() {
  return (
    <main>
      <MyAttendancePage apiBaseUrl={apiBaseUrl} moduleOccurrenceId={seededModule.id} moduleName={seededModule.name} />
    </main>
  )
}

export default App
