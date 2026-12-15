-- Development seed data for the PoC (Development environment only).
-- Stands in for the university imports (Student Record, Timetabling and Staff Allocation
-- systems) and for SessionLifecycleJob, which are not built yet.
-- Safe to run again: fixed IDs and ON CONFLICT. Session times move to the current week on each run.

-- identity: 3 students and 1 tutor (fictional people)
INSERT INTO identity.users (id, university_id, display_name, email) VALUES
  ('00000000-0000-0000-0000-000000000101', 'S1000001', 'Amira Khan',  'amira.khan@student.example.ac.uk'),
  ('00000000-0000-0000-0000-000000000102', 'S1000002', 'Ben Taylor',  'ben.taylor@student.example.ac.uk'),
  ('00000000-0000-0000-0000-000000000103', 'S1000003', 'Chloe Evans', 'chloe.evans@student.example.ac.uk'),
  ('00000000-0000-0000-0000-000000000201', 'E2000001', 'Dr Sam Patel', 'sam.patel@example.ac.uk')
ON CONFLICT (id) DO NOTHING;

INSERT INTO identity.role_assignments (id, user_id, role, scope_type, scope_id) VALUES
  ('00000000-0000-0000-0000-000000000301', '00000000-0000-0000-0000-000000000101', 'Student', NULL, NULL),
  ('00000000-0000-0000-0000-000000000302', '00000000-0000-0000-0000-000000000102', 'Student', NULL, NULL),
  ('00000000-0000-0000-0000-000000000303', '00000000-0000-0000-0000-000000000103', 'Student', NULL, NULL),
  ('00000000-0000-0000-0000-000000000304', '00000000-0000-0000-0000-000000000201', 'Tutor', 'ModuleOccurrence', '00000000-0000-0000-0000-000000000401')
ON CONFLICT (id) DO NOTHING;

-- academic: 1 module occurrence, 3 enrolments, 6 sessions (weeks 1-5 in the past, week 6 today)
INSERT INTO academic.module_occurrences (id, module_code, title, academic_year, semester) VALUES
  ('00000000-0000-0000-0000-000000000401', 'SAAD5001', 'Software Architecture and Design', '2026/27', 1)
ON CONFLICT (id) DO NOTHING;

INSERT INTO academic.enrolments (module_occurrence_id, student_id, teaching_group) VALUES
  ('00000000-0000-0000-0000-000000000401', '00000000-0000-0000-0000-000000000101', 'A'),
  ('00000000-0000-0000-0000-000000000401', '00000000-0000-0000-0000-000000000102', 'A'),
  ('00000000-0000-0000-0000-000000000401', '00000000-0000-0000-0000-000000000103', 'A')
ON CONFLICT DO NOTHING;

-- Weekly practical at 09:00-11:00 UK time: week 6 is today, weeks 1-5 are the previous weeks.
INSERT INTO academic.sessions (id, module_occurrence_id, type, group_name, teaching_week, starts_at, ends_at, room)
SELECT ('00000000-0000-0000-0000-00000000050' || week)::uuid,
       '00000000-0000-0000-0000-000000000401', 'Practical', 'A', week,
       ((current_date - (6 - week) * 7) + time '09:00') AT TIME ZONE 'Europe/London',
       ((current_date - (6 - week) * 7) + time '11:00') AT TIME ZONE 'Europe/London',
       'Cantor 9130'
FROM generate_series(1, 6) AS week
ON CONFLICT (id) DO UPDATE SET starts_at = EXCLUDED.starts_at, ends_at = EXCLUDED.ends_at;

INSERT INTO academic.teaching_allocations (session_id, staff_id)
SELECT ('00000000-0000-0000-0000-00000000050' || week)::uuid, '00000000-0000-0000-0000-000000000201'
FROM generate_series(1, 6) AS week
ON CONFLICT DO NOTHING;

-- attendance: Chloe has a Learning Contract (2 extra 30-second steps; no reason stored)
INSERT INTO attendance.learning_contract_extensions (student_id, extra_steps) VALUES
  ('00000000-0000-0000-0000-000000000103', 2)
ON CONFLICT (student_id) DO NOTHING;

-- One entry per student per session, as SessionLifecycleJob would create.
-- Weeks 1-5 have mixed statuses; today's session (week 6) is still NotRecorded.
INSERT INTO attendance.attendance_records (id, student_id, session_id, status, recorded_at)
SELECT gen_random_uuid(), s.student_id, ('00000000-0000-0000-0000-00000000050' || w.week)::uuid,
       CASE WHEN w.week = 6 THEN 'NotRecorded' ELSE s.statuses[w.week] END,
       CASE WHEN w.week = 6 OR s.statuses[w.week] IN ('Absent', 'AuthorisedAbsence') THEN NULL
            ELSE ((current_date - (6 - w.week) * 7) + time '09:05') AT TIME ZONE 'Europe/London' END
FROM (VALUES
        ('00000000-0000-0000-0000-000000000101'::uuid, ARRAY['Present', 'Present', 'LateArrival', 'Present', 'Present']),
        ('00000000-0000-0000-0000-000000000102'::uuid, ARRAY['Present', 'Absent', 'Absent', 'LeftEarly', 'Absent']),
        ('00000000-0000-0000-0000-000000000103'::uuid, ARRAY['Present', 'AuthorisedAbsence', 'Present', 'Present', 'LateArrival'])
     ) AS s(student_id, statuses)
CROSS JOIN generate_series(1, 6) AS w(week)
ON CONFLICT (student_id, session_id) DO NOTHING;
