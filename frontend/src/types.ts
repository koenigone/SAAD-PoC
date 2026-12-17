export type UserRole = 'Student' | 'Tutor';
export type Route = '/register' | '/attendance' | '/tutor' | '/';

export type AttendanceStatus =
  | 'NotRecorded'
  | 'Present'
  | 'LateArrival'
  | 'LeftEarly'
  | 'AuthorisedAbsence'
  | 'Absent';
export type RegistrationOutcome =
  | 'Recorded'
  | 'CodeNotAccepted'
  | 'AlreadyRegistered'
  | 'NotInSession'
  | 'SessionNotOpen';

// signed in user
export interface UserProfile {
  id: string;
  universityId: string;
  displayName: string;
  roles: string[];
}

// classes and modules
export interface Session {
  id: string;
  moduleOccurrenceId: string;
  type: string;
  groupName: string | null;
  teachingWeek: number;
  startsAt: string;
  endsAt: string;
  room: string;
}

export interface ModuleInfo {
  id: string;
  moduleCode: string;
  title: string;
}

export interface SessionWithModule {
  session: Session;
  moduleTitle: string;
  moduleCode: string;
}

// registration
export interface OpenRegistration {
  session: Session;
  status: AttendanceStatus;
  hasExtraTime: boolean;
}

export interface RegistrationResult {
  outcome: RegistrationOutcome;
  record: { status: AttendanceStatus; recordedAt: string | null } | null;
}

export interface CodeDisplay {
  code: string;
  secondsLeft: number;
  registered: number;
  expected: number;
}

// module attendance
export interface AttendanceSummary {
  attended: number;
  counted: number;
  authorisedAbsences: number;
  threshold: number;
  percentage: number | null;
  isCompliant: boolean | null;
}

export interface ModuleAttendanceView {
  summary: AttendanceSummary;
  sessions: {
    sessionId: string;
    title: string;
    teachingWeek: number;
    startsAt: string;
    status: AttendanceStatus;
  }[];
}
