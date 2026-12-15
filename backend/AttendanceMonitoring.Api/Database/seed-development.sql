-- Development seed data for the PoC (Development environment only).
-- Stands in for the university imports (Student Record, Timetabling and Staff Allocation
-- systems) and for SessionLifecycleJob, which are not built yet.
-- Safe to run again: fixed IDs and ON CONFLICT.
-- Times are relative to now: weeks 1-5 are past weekly practicals, week 6 is ALWAYS in progress
-- (started 10 minutes ago, 60 minutes long) and week 7 starts in about 20 hours.
-- When week 6 has ended, the next run moves it to now again and clears its entries and code,
-- so the Background Worker prepares it afresh (restart the Worker after the API).

-- identity: 3 students and 1 tutor (fictional people)
INSERT INTO identity.users (id, university_id, display_name, email) VALUES
  ('00000000-0000-0000-0000-000000000101', 'S1000001', 'Amira Khan',  'amira.khan@student.example.ac.uk'),
  ('00000000-0000-0000-0000-000000000102', 'S1000002', 'Ben Taylor',  'ben.taylor@student.example.ac.uk'),
  ('00000000-0000-0000-0000-000000000103', 'S1000003', 'Chloe Evans', 'chloe.evans@student.example.ac.uk'),
  ('00000000-0000-0000-0000-000000000201', 'E2000001', 'Dr Sam Patel', 'sam.patel@example.ac.uk'),
  ('00000000-0000-0000-0000-000000000202', 'E2000002', 'Dr Lee Morgan', 'lee.morgan@example.ac.uk')
ON CONFLICT (id) DO NOTHING;

INSERT INTO identity.role_assignments (id, user_id, role, scope_type, scope_id) VALUES
  ('00000000-0000-0000-0000-000000000301', '00000000-0000-0000-0000-000000000101', 'Student', NULL, NULL),
  ('00000000-0000-0000-0000-000000000302', '00000000-0000-0000-0000-000000000102', 'Student', NULL, NULL),
  ('00000000-0000-0000-0000-000000000303', '00000000-0000-0000-0000-000000000103', 'Student', NULL, NULL),
  ('00000000-0000-0000-0000-000000000304', '00000000-0000-0000-0000-000000000201', 'Tutor', 'ModuleOccurrence', '00000000-0000-0000-0000-000000000401'),
  -- A second tutor who teaches none of these sessions, to test 403 outside scope.
  ('00000000-0000-0000-0000-000000000305', '00000000-0000-0000-0000-000000000202', 'Tutor', NULL, NULL)
ON CONFLICT (id) DO NOTHING;

-- academic: 1 module occurrence, 3 enrolments, 7 sessions
INSERT INTO academic.module_occurrences (id, module_code, title, academic_year, semester) VALUES
  ('00000000-0000-0000-0000-000000000401', 'SAAD5001', 'Software Architecture and Design', '2026/27', 1)
ON CONFLICT (id) DO NOTHING;

INSERT INTO academic.enrolments (module_occurrence_id, student_id, teaching_group) VALUES
  ('00000000-0000-0000-0000-000000000401', '00000000-0000-0000-0000-000000000101', 'A'),
  ('00000000-0000-0000-0000-000000000401', '00000000-0000-0000-0000-000000000102', 'A'),
  ('00000000-0000-0000-0000-000000000401', '00000000-0000-0000-0000-000000000103', 'A')
ON CONFLICT DO NOTHING;

-- If the always-open session (week 6) has ended, clear what the Worker made for it before moving it.
DELETE FROM attendance.attendance_records
WHERE session_id = '00000000-0000-0000-0000-000000000506'
  AND EXISTS (SELECT 1 FROM academic.sessions WHERE id = '00000000-0000-0000-0000-000000000506' AND ends_at <= now());
DELETE FROM attendance.session_codes
WHERE session_id = '00000000-0000-0000-0000-000000000506'
  AND EXISTS (SELECT 1 FROM academic.sessions WHERE id = '00000000-0000-0000-0000-000000000506' AND ends_at <= now());

-- Weeks 1-5: weekly practical 09:00-11:00 UK time in the past five weeks.
INSERT INTO academic.sessions (id, module_occurrence_id, type, group_name, teaching_week, starts_at, ends_at, room)
SELECT ('00000000-0000-0000-0000-00000000050' || week)::uuid,
       '00000000-0000-0000-0000-000000000401', 'Practical', 'A', week,
       ((current_date - (6 - week) * 7) + time '09:00') AT TIME ZONE 'Europe/London',
       ((current_date - (6 - week) * 7) + time '11:00') AT TIME ZONE 'Europe/London',
       'Cantor 9130'
FROM generate_series(1, 5) AS week
ON CONFLICT (id) DO UPDATE SET starts_at = EXCLUDED.starts_at, ends_at = EXCLUDED.ends_at;

-- Week 6: in progress now. Week 7: starts in about 20 hours (prepared by the Worker's 24-hour pass).
INSERT INTO academic.sessions (id, module_occurrence_id, type, group_name, teaching_week, starts_at, ends_at, room) VALUES
  ('00000000-0000-0000-0000-000000000506', '00000000-0000-0000-0000-000000000401', 'Practical', 'A', 6,
   date_trunc('minute', now()) - interval '10 minutes', date_trunc('minute', now()) + interval '50 minutes', 'Cantor 9130'),
  ('00000000-0000-0000-0000-000000000507', '00000000-0000-0000-0000-000000000401', 'Practical', 'A', 7,
   date_trunc('minute', now()) + interval '20 hours', date_trunc('minute', now()) + interval '22 hours', 'Cantor 9130')
ON CONFLICT (id) DO UPDATE SET starts_at = EXCLUDED.starts_at, ends_at = EXCLUDED.ends_at
WHERE academic.sessions.ends_at <= now();

INSERT INTO academic.teaching_allocations (session_id, staff_id)
SELECT ('00000000-0000-0000-0000-00000000050' || week)::uuid, '00000000-0000-0000-0000-000000000201'
FROM generate_series(1, 7) AS week
ON CONFLICT DO NOTHING;

-- attendance: Chloe has a Learning Contract (2 extra 30-second steps; no reason stored)
INSERT INTO attendance.learning_contract_extensions (student_id, extra_steps) VALUES
  ('00000000-0000-0000-0000-000000000103', 2)
ON CONFLICT (student_id) DO NOTHING;

-- Past entries (weeks 1-5) with mixed statuses. Entries for weeks 6 and 7 are made by SessionLifecycleJob.
INSERT INTO attendance.attendance_records (id, student_id, session_id, status, recorded_at)
SELECT gen_random_uuid(), s.student_id, ('00000000-0000-0000-0000-00000000050' || w.week)::uuid,
       s.statuses[w.week],
       CASE WHEN s.statuses[w.week] IN ('Absent', 'AuthorisedAbsence') THEN NULL
            ELSE ((current_date - (6 - w.week) * 7) + time '09:05') AT TIME ZONE 'Europe/London' END
FROM (VALUES
        ('00000000-0000-0000-0000-000000000101'::uuid, ARRAY['Present', 'Present', 'LateArrival', 'Present', 'Present']),
        ('00000000-0000-0000-0000-000000000102'::uuid, ARRAY['Present', 'Absent', 'Absent', 'LeftEarly', 'Absent']),
        ('00000000-0000-0000-0000-000000000103'::uuid, ARRAY['Present', 'AuthorisedAbsence', 'Present', 'Present', 'LateArrival'])
     ) AS s(student_id, statuses)
CROSS JOIN generate_series(1, 5) AS w(week)
ON CONFLICT (student_id, session_id) DO NOTHING;
