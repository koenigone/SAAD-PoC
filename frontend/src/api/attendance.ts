import { apiCall } from './client';
import type {
  UserProfile,
  ModuleInfo,
  SessionWithModule,
  OpenRegistration,
  RegistrationResult,
  CodeDisplay,
  ModuleAttendanceView,
} from '../types';

export const getMe = () => apiCall<UserProfile>('/me');

// student
export const getMyModules = () => apiCall<ModuleInfo[]>('/me/modules');
export const getNextSession = () => apiCall<SessionWithModule>('/me/sessions/next');
export const getOpenRegistration = () => apiCall<OpenRegistration>('/attendance/open');
export const register = (sessionId: string, code: string) =>
  apiCall<RegistrationResult>('/attendance', {
    method: 'POST',
    body: JSON.stringify({ sessionId, code }),
  });

export const getModuleAttendance = (moduleOccurrenceId: string) =>
  apiCall<ModuleAttendanceView>(`/me/modules/${moduleOccurrenceId}/attendance`);

// tutor
export const getCurrentTeachingSession = () =>
  apiCall<SessionWithModule>('/attendance/sessions/current');
export const getCodeDisplay = (sessionId: string) =>
  apiCall<CodeDisplay>(`/attendance/sessions/${sessionId}/code`);
