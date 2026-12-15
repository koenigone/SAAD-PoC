import { execFileSync } from 'node:child_process'
import { readFileSync } from 'node:fs'
import os from 'node:os'
import path from 'node:path'

// Puts the seeded students' entry for the session in progress back to Not recorded, so the journeys can run again.
// Reads the connection string from the API's user-secrets file (never printed) and runs psql.
const openSession = '00000000-0000-0000-0000-000000000506'

function connectionString(): string {
  const root = path.resolve(import.meta.dirname, '..', '..')
  const csproj = readFileSync(path.join(root, 'backend', 'AttendanceMonitoring.Api', 'AttendanceMonitoring.Api.csproj'), 'utf8')
  const id = /<UserSecretsId>(.+?)<\/UserSecretsId>/.exec(csproj)?.[1]
  const base = process.platform === 'win32'
    ? path.join(process.env.APPDATA ?? '', 'Microsoft', 'UserSecrets')
    : path.join(os.homedir(), '.microsoft', 'usersecrets')
  const secrets = JSON.parse(readFileSync(path.join(base, id ?? '', 'secrets.json'), 'utf8').replace(/^\uFEFF/, ''))
  const value = secrets['ConnectionStrings:AttendanceDb'] ?? secrets.ConnectionStrings?.AttendanceDb
  if (!value) throw new Error('The AttendanceDb user-secret is not set.')
  return value
}

export default function globalSetup() {
  if (process.env.E2E_SKIP_RESET) return
  const parts = Object.fromEntries(
    connectionString().split(';').filter(Boolean).map((kv) => {
      const i = kv.indexOf('=')
      return [kv.slice(0, i).trim().toLowerCase(), kv.slice(i + 1).trim()]
    }),
  )
  const psql = process.env.PSQL ?? 'C:\\Program Files\\PostgreSQL\\18\\bin\\psql.exe'
  execFileSync(psql, [
    '-h', parts.host ?? 'localhost', '-p', parts.port ?? '5432', '-U', parts.username ?? parts['user id'], '-d', parts.database,
    '-v', 'ON_ERROR_STOP=1', '-q', '-c',
    `UPDATE attendance.attendance_records SET status = 'NotRecorded', recorded_at = NULL WHERE session_id = '${openSession}'`,
  ], { env: { ...process.env, PGPASSWORD: parts.password }, stdio: 'ignore' })
}
