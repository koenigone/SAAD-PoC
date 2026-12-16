import type { AttendanceSummary, Session } from '../types';

// show all session times in UK time
const tz = 'Europe/London';
const time = new Intl.DateTimeFormat('en-GB', { hour: '2-digit', minute: '2-digit', timeZone: tz });
const dayDate = new Intl.DateTimeFormat('en-GB', {
  weekday: 'short',
  day: 'numeric',
  month: 'short',
  timeZone: tz,
});
const date = new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'short', timeZone: tz });

export const formatTime = (utc: string) => time.format(new Date(utc));

export const formatDayDate = (utc: string) => dayDate.format(new Date(utc)).replace(',', '');

export const formatDate = (utc: string) => date.format(new Date(utc));

export const sessionName = (s: Pick<Session, 'type' | 'groupName'>) =>
  s.groupName ? `${s.type} - Group ${s.groupName}` : s.type;

// split the code into two groups of three for display
export const formatCode = (value: string): string => {
  const digits = value.replace(/\D/g, '').slice(0, 6);
  return digits.length > 3 ? `${digits.slice(0, 3)} ${digits.slice(3)}` : digits;
};

// leave titles out of the avatar initials
export const initials = (displayName: string): string => {
  const words = displayName.split(/\s+/).filter(w => w && !/^(dr|prof|mr|mrs|ms|mx)\.?$/i.test(w));
  const letters = words.length > 1 ? [words[0], words[words.length - 1]] : words;
  return letters.map(w => w[0]!.toUpperCase()).join('');
};

export const plural = (n: number, one: string, many: string) => `${n} ${n === 1 ? one : many}`;

export const attendedText = (s: AttendanceSummary) =>
  `${s.attended} of ${plural(s.counted, 'counted session', 'counted sessions')} attended`;
