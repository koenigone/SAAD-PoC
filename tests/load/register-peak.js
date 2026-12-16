// NFR02 load test: a whole cohort registers in the same minute (the 9 AM peak), then opens My attendance.
// Target (NFR02): 95% of requests within 2 seconds, reports within 5 seconds.
//
// Each virtual user is a different load-test student (lt0001...), so the five-a-minute limit per student
// stays on and is never reached. Students sign in through the real Keycloak login page with PKCE, as the
// web app does; nothing about sign-in is changed for the test. See tests/load/README.md for how to run it.
import http from 'k6/http'
import { check, sleep } from 'k6'
import crypto from 'k6/crypto'
import encoding from 'k6/encoding'
import exec from 'k6/execution'

const KEYCLOAK = __ENV.KEYCLOAK_URL || 'http://localhost:8180/realms/attendance'
const API = __ENV.API_URL || 'http://localhost:5227'
const STUDENTS = Number(__ENV.STUDENTS || 200)
const ARRIVAL_SECONDS = Number(__ENV.ARRIVAL_SECONDS || 60) // the cohort arrives within this window
const PASSWORD = __ENV.TEST_USER_PASSWORD // from .tools/poc-secrets.json, passed in by run-register-peak.ps1
const REDIRECT = 'http://localhost:5173/'
const SESSION = '00000000-0000-0000-0000-000000000506' // the practical in progress (seed)
const MODULE = '00000000-0000-0000-0000-000000000401' // Software Architecture and Design

export const options = {
  setupTimeout: '10m',
  scenarios: {
    cohort: { executor: 'per-vu-iterations', vus: STUDENTS, iterations: 1, maxDuration: '3m' },
  },
  thresholds: {
    'http_req_duration{step:open}': ['p(95)<2000'],
    'http_req_duration{step:register}': ['p(95)<2000'],
    'http_req_duration{step:report}': ['p(95)<5000'],
    'http_req_failed{step:register}': ['rate==0'],
    checks: ['rate==1'],
  },
  summaryTrendStats: ['min', 'med', 'avg', 'p(90)', 'p(95)', 'p(99)', 'max'],
}

// Signs in through the Keycloak login form with the authorisation code flow and PKCE.
function signIn(username) {
  const jar = new http.CookieJar()
  const tags = { step: 'sign-in' }
  const verifier = encoding.b64encode(crypto.randomBytes(32), 'rawurl')
  const challenge = crypto.sha256(verifier, 'base64rawurl')
  const page = http.get(`${KEYCLOAK}/protocol/openid-connect/auth?client_id=attendance-web&response_type=code&scope=openid`
    + `&redirect_uri=${encodeURIComponent(REDIRECT)}&code_challenge=${challenge}&code_challenge_method=S256&state=k6`, { jar, tags })
  const action = page.html().find('#kc-form-login').attr('action')
  const login = http.post(action, { username, password: PASSWORD, credentialId: '' }, { jar, tags, redirects: 0 })
  const code = /[?&]code=([^&]+)/.exec(login.headers.Location || '')
  if (!code) throw new Error(`Sign-in failed for ${username} (${login.status})`)
  const token = http.post(`${KEYCLOAK}/protocol/openid-connect/token`, {
    grant_type: 'authorization_code', client_id: 'attendance-web', code: decodeURIComponent(code[1]),
    redirect_uri: REDIRECT, code_verifier: verifier,
  }, { tags })
  return token.json('access_token')
}

export function setup() {
  if (!PASSWORD) throw new Error('Set TEST_USER_PASSWORD (run-register-peak.ps1 does this).')
  const students = []
  for (let i = 1; i <= STUDENTS; i++) students.push(signIn(`lt${String(i).padStart(4, '0')}`))
  const tutor = signIn('e2000001')
  // Warm-up: at 9 AM the API has been running for hours, so its first-request start-up cost is not measured.
  http.get(`${API}/attendance/sessions/${SESSION}/code`, { headers: { Authorization: `Bearer ${tutor}` }, tags: { step: 'warm-up' } })
  http.get(`${API}/attendance/open`, { headers: { Authorization: `Bearer ${students[0]}` }, tags: { step: 'warm-up' } })
  http.get(`${API}/me/modules/${MODULE}/attendance`, { headers: { Authorization: `Bearer ${students[0]}` }, tags: { step: 'warm-up' } })
  return { tutor, students }
}

const noServerError = (r) => r.status < 500

export default function (data) {
  const auth = { Authorization: `Bearer ${data.students[exec.vu.idInTest - 1]}` }

  // The cohort arrives at random moments within one minute.
  sleep(Math.random() * ARRIVAL_SECONDS)

  const open = http.get(`${API}/attendance/open`, { headers: auth, tags: { step: 'open' } })
  check(open, {
    'open: 200 with the session in progress': (r) => r.status === 200 && r.json('session.id') === SESSION,
    'open: no server error': noServerError,
  })

  // The code the tutor's screen shows at this moment (not counted in the targets).
  const code = http.get(`${API}/attendance/sessions/${SESSION}/code`,
    { headers: { Authorization: `Bearer ${data.tutor}` }, tags: { step: 'tutor-code' } }).json('code')

  sleep(2 + Math.random() * 3) // the student types the six digits

  const register = http.post(`${API}/attendance`, JSON.stringify({ sessionId: SESSION, code }),
    { headers: { ...auth, 'Content-Type': 'application/json' }, tags: { step: 'register' } })
  check(register, {
    'register: 200 Recorded, Present': (r) => r.status === 200 && r.json('outcome') === 'Recorded' && r.json('record.status') === 'Present',
    'register: no server error': noServerError,
  })

  sleep(1)

  const report = http.get(`${API}/me/modules/${MODULE}/attendance`, { headers: auth, tags: { step: 'report' } })
  check(report, {
    'report: 200 with a percentage': (r) => r.status === 200 && typeof r.json('summary.percentage') === 'number',
    'report: no server error': noServerError,
  })
}
