# University Course Registration & Scheduling Platform

Console-based course registration and scheduling system for **Project 3**.

## Features

- Course catalogue (`Dictionary<string, Course>`)
- Prerequisite checking (`HashSet` + `IsSubsetOf`) — blocks registration if unmet; catalogue shows Requires / You still need
- Waitlist management (`Queue<Student>`) with auto-enrolment
- Registration undo history (`Stack<RegistrationAction>`)
- Student timetable (`SortedLinkedList<Course>`) with adjacent conflict detection
- Department hierarchy (**Composite** pattern)
- Section lifecycle Open → Full → Closed (**State** pattern)
- Legacy CSV import (**Adapter** pattern)
- Enrolment / waitlist reports (**Template Method** pattern)

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)

## Run

```bash
dotnet run --project src/CourseRegistration/CourseRegistration.csproj
```

Optional CSV path:

```bash
dotnet run --project src/CourseRegistration/CourseRegistration.csproj -- data/courses.csv
```

## Test

```bash
dotnet test
```

## Solution layout

```
data/courses.csv                 Legacy catalogue (pipe-delimited)
docs/                            Technical report, UML, task board
src/CourseRegistration/          Application
tests/CourseRegistration.Tests/  Unit + integration tests (12 cases)
```

## Demo logins

**Student portal** — option 1 on the start screen  

| Id    | Name                 | Password     | Completed             |
|-------|----------------------|--------------|-----------------------|
| S1001 | Kelvin Idoko         | kelvin123    | CS101, MATH101        |
| S1002 | Hassana Abdullahi    | hassana123   | CS101                 |
| S1003 | Sahasri Nunemuntala  | sahasri123   | (none)                |
| S1004 | Parth Patel          | parth123     | CS101, CS201, MATH101 |
| S1005 | Brian Ano-os         | brian123     | BUS101                |

**Admin portal** — option 2 on the start screen  

| Id    | Password  |
|-------|-----------|
| ADMIN | admin123  |

Admin can view all students, waitlists, reports, department seats, and close/reopen sections. Students only see Courses and My schedule.


## Quick demo path

1. Log in as `S1001` / `kelvin123`  
2. Courses → register `CS201` (prereqs OK for S1001)  
3. Register `STAT110` (conflict warning with CS201)  
4. My schedule → registrations + conflict alerts  
5. Log out (data kept) → log in as other students to fill `PHYS101` (capacity 3 — 4th goes waitlist)  
6. Drop and observe waitlist promotion  
7. Undo  
8. Admin → hierarchy + reports  
