// Creates or removes the load-test students used by register-peak.js (development only).
//
//   node tests/load/load-users.mjs prepare 200   creates lt0001..lt0200 in Keycloak and the database,
//                                                 enrols them in Group A of Software Architecture and Design
//                                                 and gives each a Not recorded entry for the session in progress
//   node tests/load/load-users.mjs cleanup       removes every lt* user from Keycloak and the database
//
// Passwords come from the git-ignored .tools/poc-secrets.json (the test-user password) and the database
// connection string from the API's user-secrets. Nothing is printed or written to the repository.
import { execFileSync } from 'node:child_process'
import { readFileSync } from 'node:fs'
import path from 'node:path'

const root = path.resolve(import.meta.dirname, '..', '..')
const keycloak = process.env.KEYCLOAK_URL ?? 'http://localhost:8180'
const realm = 'attendance'
const openSession = '00000000-0000-0000-0000-000000000506' // the practical always in progress (seed)
const saadModule = '00000000-0000-0000-0000-000000000401'
const secrets = JSON.parse(readFileSync(path.join(root, '.tools', 'poc-secrets.json'), 'utf8').replace(/^\uFEFF/, ''))

const [command, countArg] = process.argv.slice(2)
const username = (i) => `lt${String(i).padStart(4, '0')}`

async function adminToken() {
  const response = await fetch(`${keycloak}/realms/master/protocol/openid-connect/token`, {
    method: 'POST',
    body: new URLSearchParams({ grant_type: 'password', client_id: 'admin-cli', username: 'admin', password: secrets.keycloakAdminPassword }),
  })
  if (!response.ok) throw new Error(`Keycloak admin sign-in failed: ${response.status}`)
  return (await response.json()).access_token
}

async function admin(token, method, url, body) {
  const response = await fetch(`${keycloak}/admin/realms/${realm}${url}`, {
    method,
    headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
    body: body && JSON.stringify(body),
  })
  if (!response.ok && response.status !== 409) throw new Error(`Keycloak ${method} ${url}: ${response.status}`)
  return response.status === 204 || response.status === 201 ? null : response.json()
}

function psql(sql) {
  const csproj = readFileSync(path.join(root, 'backend', 'AttendanceMonitoring.Api', 'AttendanceMonitoring.Api.csproj'), 'utf8')
  const id = /<UserSecretsId>(.+?)<\/UserSecretsId>/.exec(csproj)[1]
  const file = path.join(process.env.APPDATA ?? '', 'Microsoft', 'UserSecrets', id, 'secrets.json')
  const userSecrets = JSON.parse(readFileSync(file, 'utf8').replace(/^\uFEFF/, ''))
  const parts = Object.fromEntries((userSecrets['ConnectionStrings:AttendanceDb'] ?? '').split(';').filter(Boolean).map((kv) => {
    const i = kv.indexOf('=')
    return [kv.slice(0, i).trim().toLowerCase(), kv.slice(i + 1).trim()]
  }))
  const exe = process.env.PSQL ?? 'C:\\Program Files\\PostgreSQL\\18\\bin\\psql.exe'
  execFileSync(exe, ['-h', parts.host ?? 'localhost', '-p', parts.port ?? '5432', '-U', parts.username, '-d', parts.database,
    '-v', 'ON_ERROR_STOP=1', '-q'], { input: sql, env: { ...process.env, PGPASSWORD: parts.password }, stdio: ['pipe', 'ignore', 'inherit'] })
}

async function prepare(count) {
  const token = await adminToken()
  const rows = []
  for (let i = 1; i <= count; i++) {
    const name = username(i)
    let [user] = await admin(token, 'GET', `/users?username=${name}&exact=true`)
    if (!user) {
      await admin(token, 'POST', '/users', {
        username: name, firstName: 'Load', lastName: `Test ${i}`, email: `${name}@loadtest.example`,
        emailVerified: true, enabled: true,
        credentials: [{ type: 'password', value: secrets.testUserPassword, temporary: false }],
      })
      ;[user] = await admin(token, 'GET', `/users?username=${name}&exact=true`)
    }
    rows.push(`('${user.id}', '${name.toUpperCase()}', 'Load Test ${i}', '${name}@loadtest.example')`)
  }

  psql(`
BEGIN;
CREATE TEMP TABLE lt (id uuid, university_id text, display_name text, email text);
INSERT INTO lt VALUES ${rows.join(',\n')};
INSERT INTO identity.users (id, university_id, display_name, email) SELECT id, university_id, display_name, email FROM lt
  ON CONFLICT (id) DO NOTHING;
INSERT INTO identity.role_assignments (id, user_id, role) SELECT gen_random_uuid(), id, 'Student' FROM lt
  ON CONFLICT DO NOTHING;
INSERT INTO academic.enrolments (module_occurrence_id, student_id, teaching_group) SELECT '${saadModule}', id, 'A' FROM lt
  ON CONFLICT DO NOTHING;
INSERT INTO attendance.attendance_records (id, student_id, session_id, status) SELECT gen_random_uuid(), id, '${openSession}', 'NotRecorded' FROM lt
  ON CONFLICT (student_id, session_id) DO UPDATE SET status = 'NotRecorded', recorded_at = NULL;
COMMIT;`)
  console.log(`Prepared ${count} load-test students (lt0001 to ${username(count)}).`)
}

async function cleanup() {
  psql(`
BEGIN;
CREATE TEMP TABLE lt AS SELECT id FROM identity.users WHERE university_id LIKE 'LT____';
DELETE FROM attendance.attendance_records WHERE student_id IN (SELECT id FROM lt);
DELETE FROM academic.enrolments WHERE student_id IN (SELECT id FROM lt);
DELETE FROM identity.role_assignments WHERE user_id IN (SELECT id FROM lt);
DELETE FROM identity.users WHERE id IN (SELECT id FROM lt);
COMMIT;`)
  const token = await adminToken()
  const users = await admin(token, 'GET', '/users?search=lt&max=1000')
  const loadUsers = users.filter((u) => /^lt\d{4}$/.test(u.username))
  for (const user of loadUsers) await admin(token, 'DELETE', `/users/${user.id}`)
  console.log(`Removed ${loadUsers.length} load-test students.`)
}

if (command === 'prepare') await prepare(Number(countArg ?? 200))
else if (command === 'cleanup') await cleanup()
else console.log('Usage: node tests/load/load-users.mjs prepare [count] | cleanup')
