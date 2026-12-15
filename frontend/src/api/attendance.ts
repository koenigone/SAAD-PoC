import { apiCall } from './client'

export type AttendanceStatus = 'NotRecorded' | 'Present' | 'LateArrival' | 'LeftEarly' | 'AuthorisedAbsence' | 'Absent'
export type RegistrationOutcome = 'Recorded' | 'CodeNotAccepted' | 'AlreadyRegistered' | 'NotInSession' | 'SessionNotOpen'

export interface UserProfile {
  id: string
  universityId: string
  displayName: string
  roles: string[]
}

export interface Session {
  id: string
  moduleOccurrenceId: string
  type: string
  groupName: string | null
  teachingWeek: number
  startsAt: string
  endsAt: string
  room: string
}

export interface ModuleInfo {
  id: string
  moduleCode: string
  title: string
}

export interface SessionWithModule {
  session: Session
  moduleTitle: string
  moduleCode: string
}

export interface OpenRegistration {
  session: Session
  status: AttendanceStatus
  hasExtraTime: boolean
}

export interface RegistrationResult {
  outcome: RegistrationOutcome
  record: { status: AttendanceStatus; recordedAt: string | null } | null
}

export interface CodeDisplay {
  code: string
  secondsLeft: number
  registered: number
  expected: number
}

export interface AttendanceSummary {
  attended: number
  counted: number
  authorisedAbsences: number
  threshold: number
  percentage: number
  isCompliant: boolean
}

export interface ModuleAttendanceView {
  summary: AttendanceSummary
  sessions: { sessionId: string; title: string; teachingWeek: number; startsAt: string; status: AttendanceStatus }[]
}

export const getMe = () => apiCall<UserProfile>('/me')
export const getMyModules = () => apiCall<ModuleInfo[]>('/me/modules')
export const getNextSession = () => apiCall<SessionWithModule>('/me/sessions/next')
export const getOpenRegistration = () => apiCall<OpenRegistration>('/attendance/open')
export const register = (sessionId: string, code: string) =>
  apiCall<RegistrationResult>('/attendance', { method: 'POST', body: JSON.stringify({ sessionId, code }) })
export const getCurrentTeachingSession = () => apiCall<SessionWithModule>('/attendance/sessions/current')
export const getCodeDisplay = (sessionId: string) => apiCall<CodeDisplay>(`/attendance/sessions/${sessionId}/code`)
export const getModuleAttendance = (moduleOccurrenceId: string) =>
  apiCall<ModuleAttendanceView>(`/me/modules/${moduleOccurrenceId}/attendance`)
