# University Course Registration & Scheduling Platform

Console application for **Project 3: University Course Registration & Scheduling Platform**.

Students search the catalogue, register or drop courses, join waitlists when a section is full, keep a semester timetable, undo add/drop actions, and get schedule-conflict alerts. Admins oversee students, waitlists, department seat totals, reports, and section close/reopen.

Built with **C# / .NET 10**. Each functional area is mapped to a required data structure and one of four Gang of Four patterns.

## Group members

| Name | Student ID |
|------|------------|
| Kelvin Idoko | N01777723 |
| Sahasri Nunemuntala | N10010782 |
| Hassana Abdullahi | N10000326 |

### Who did what

Work was split so each member owns **two data structures**, **at least one pattern**, and a demo-facing piece. Everyone reviewed the full system.

| Member | Data structures | Patterns | Also |
|--------|-----------------|----------|------|
| **Kelvin Idoko** (N01777723) | Custom `SortedLinkedList` timetable (adjacent conflict checks); `Dictionary` catalogue | **Composite** (`Department` / `Course`, recursive seat counts) | Platform search and register flow; git / README |
| **Sahasri Nunemuntala** (N10010782) | `Queue` waitlist and auto-enrol; `List` collections (hierarchy children, search results, enrolled roster) | **Adapter** (`CsvCourseAdapter`) and **Template Method** (enrolment / waitlist reports) | Sample CSV; UML class diagram |
| **Hassana Abdullahi** (N10000326) | `HashSet` prerequisites (`IsSubsetOf`); `Stack` undo history | **State** (`Open` / `Full` / `Closed`) | Student and Admin console UI; technical report |

<<<<<<< HEAD
=======
**Presentation order:** Kelvin → Sahasri → Hassana (foundation, then remaining patterns, then live demo).

Each person also owns the **tests** for their area. Task IDs are in `docs/TaskBoard.md`.

>>>>>>> f81265d (Improve demo polish: state transition messages, edge-case tests, and docs.)
---

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)

Confirm:

```bash
dotnet --version
```

---

## Run

From the project root:

```bash
dotnet run --project src/CourseRegistration/CourseRegistration.csproj
```

Optional path to a different catalogue CSV:

```bash
dotnet run --project src/CourseRegistration/CourseRegistration.csproj -- data/courses.csv
```

If the build fails because `CourseRegistration.exe` is locked, close a running copy of the app first.

---

## Test

```bash
dotnet test
```

<<<<<<< HEAD
There are **12** xUnit cases in `tests/CourseRegistration.Tests/PlatformTests.cs` (minimum required: 10). Expect all to pass.
=======
There are **17** xUnit cases in `tests/CourseRegistration.Tests/PlatformTests.cs` (minimum required: 10). Expect all to pass.
>>>>>>> f81265d (Improve demo polish: state transition messages, edge-case tests, and docs.)

| # | Test | What it checks |
|---|------|----------------|
| 1 | `Insert_KeepsItemsSortedByComparison` | Sorted linked list order |
| 2 | `FindAdjacentConflicts_DetectsOnlyOverlappingNeighbours` | Adjacent-node conflict detection |
| 3 | `MeetsPrerequisites_UsesIsSubsetOf` | HashSet prerequisite check |
| 4 | `OpenState_EnrollsUntilCapacityReached_ThenBecomesFull` | State Open → Full + waitlist |
| 5 | `ClosedState_RejectsRegistration` | Closed state rejects |
| 6 | `Drop_PromotesFrontOfWaitlistQueue` | Queue auto-enrol on drop |
| 7 | `Undo_ReversesLastAddUsingStack` | Stack undo |
| 8 | `Department_CountsSeatsRecursively` | Composite seat roll-up |
| 9 | `CsvCourseAdapter_ConvertsLegacyRowsIntoCourses` | Adapter CSV → Course |
| 10 | `TemplateMethod_ReportsContainHeaderBodyFooterStructure` | Report skeleton |
| 11 | `Integration_RegisterDropConflictAndSearchFlow` | Combined registration flow |
| 12 | `Catalogue_IsDictionaryKeyedByCourseCode` | Dictionary catalogue |
<<<<<<< HEAD
=======
| 13 | `Undo_WithEmptyStack_FailsClearly` | Empty Stack undo |
| 14 | `Register_RejectsAlreadyEnrolledAndDuplicateWaitlist` | Duplicate enrol / waitlist |
| 15 | `FillingLastSeat_ReportsOpenToFullStateChange` | Visible Open → Full transition |
| 16 | `SearchCourses_ReturnsListOrderedByCode` | Search returns `List<Course>` |
| 17 | `CsvCourseAdapter_RejectsInvalidCapacity` | Adapter validation |

---

## Live demo script (~3 minutes)

| Step | Login | Action | Talk track |
|------|-------|--------|------------|
| 1 | Student `S1001` / `kelvin123` | Search courses; register `CS201` then `STAT110` | Dictionary catalogue; sorted timetable; soft conflict |
| 2 | Student `S1003` / `sahasri123` | Try `CS201` | HashSet prerequisites hard block |
| 3 | Students fill one course to capacity, 4th joins waitlist | Register until Full | Queue + `[Code: Open → Full]` |
| 4 | Drop an enrolled student | Drop | FIFO auto-enrol from waitlist |
| 5 | Same student | Undo last action | Stack LIFO |
| 6 | Admin `ADMIN` / `admin123` | Close/reopen section; department seats; reports | State, Composite, Template Method |
>>>>>>> f81265d (Improve demo polish: state transition messages, edge-case tests, and docs.)

---

## Demo logins

Start screen:

1. Student login  
2. Admin login  
0. Exit  

### Students

| Id | Name | Password | Completed courses |
|----|------|----------|-------------------|
| S1001 | Kelvin Idoko | kelvin123 | CS101, MATH101 |
| S1002 | Hassana Abdullahi | hassana123 | CS101 |
| S1003 | Sahasri Nunemuntala | sahasri123 | (none) |
| S1004 | Parth Patel | parth123 | CS101, CS201, MATH101 |
| S1005 | Brian Ano-os | brian123 | BUS101 |

`CompletedCourses` are **past completions only**. Enrolling this term does not unlock later prerequisites.

### Admin

| Id | Password |
|----|----------|
| ADMIN | admin123 |

Admin is a separate account, not a student menu item.

---

## Menus

### Student portal

1. **Courses**
   - Search courses (blank = all)
   - View my courses (enrolled + waitlisted)
   - Register
   - Drop
2. **My schedule**
   - View my courses
   - Undo last action
   - Conflict alerts
3. Log out  
0. Exit  

Catalogue tables split courses into **You can register** vs **Blocked — missing prerequisites**.

### Admin portal

1. View all students  
2. View waitlists  
3. Department seats (Composite tree)  
4. Enrolment report  
5. Waitlist report  
6. Close/reopen section  
7. Log out  
0. Exit  

---

## Sample catalogue

Loaded from `data/courses.csv` (pipe-delimited **legacy** format, not comma CSV). Capacity is **3** for every section.

| Code | Title | Day / time | Prerequisites |
|------|-------|------------|---------------|
| CS101 | Introduction to Programming | Monday 09:00–10:30 | — |
| CS201 | Data Structures | Tuesday 11:00–12:30 | CS101 |
| CS301 | Algorithms | Wednesday 13:00–14:30 | CS201 |
| MATH101 | Calculus I | Monday 11:00–12:30 | — |
| MATH201 | Linear Algebra | Thursday 09:00–10:30 | MATH101 |
| PHYS101 | Physics I | Friday 10:00–11:30 | — |
| BUS101 | Business Foundations | Tuesday 09:00–10:30 | — |
| BUS210 | Marketing Principles | Wednesday 09:00–10:30 | BUS101 |
| STAT110 | Intro Statistics | Tuesday 11:30–13:00 | — |

**Intentional clash for demos:** CS201 (Tue 11:00–12:30) overlaps STAT110 (Tue 11:30–13:00). Registration is still allowed; a warning is shown.

VS Code may warn that the CSV has no commas. That is expected — the Adapter splits on `|`.

---

## Suggested demo path

### Prerequisites (block)

1. Log in as **S1003** / `sahasri123`  
2. Courses → Register → try **CS201**  
3. Expect: missing prerequisite **CS101**

### Successful register + conflict

1. Log in as **S1001** / `kelvin123`  
2. Register **CS201** (prereqs OK)  
3. Register **STAT110** → enrolled with **schedule conflict** warning  
4. My schedule → View my courses / Conflict alerts  

### Waitlist + auto-enrol (capacity 3)

1. Register **PHYS101** as S1001, S1002, S1005 (section becomes Full)  
2. Log in as **S1004** and register PHYS101 → **waitlisted**  
3. Admin → View waitlists / Waitlist report  
4. A student drops PHYS101 → front of queue is **auto-enrolled**

### Undo (stack)

My schedule → Undo last action reverses the most recent add or drop.

### Admin / patterns

1. Log in as **ADMIN** / `admin123`  
2. Department seats — Faculty of Science recursive totals  
3. Enrolment report / Waitlist report — header → body → footer  
4. Close a section, then try student register → rejected; reopen it  

Session data stays in memory until the process exits. Log out and log in as another student without restarting to keep enrolments.

---

## Data structures

| Structure | Where | Purpose |
|-----------|--------|---------|
| `Dictionary<string, Course>` | Catalogue | Fast lookup by course code |
| `HashSet<string>` | Prerequisites + completed courses | `IsSubsetOf` eligibility |
| `Queue<Student>` | Course waitlist | FIFO; front student auto-enrols when a seat opens |
| `Stack<RegistrationAction>` | Student history | LIFO undo during add/drop |
| Custom `SortedLinkedList<Course>` | Student timetable | Ordered by day/time; conflicts check **adjacent** nodes |
| `List<T>` | Department children, search results, enrolled roster | Ordered collections |

---

## Design patterns

| Pattern | Where | Purpose |
|---------|--------|---------|
| **Composite** | `Department` / `Course` via `ICatalogueComponent` | Treat courses and department groups the same; recursive seat counts (e.g. Faculty of Science) |
| **State** | `OpenState`, `FullState`, `ClosedState` | `Register()` enrols, waitlists, or rejects |
| **Adapter** | `CsvCourseAdapter` | Legacy pipe CSV → `Course` objects |
| **Template Method** | `AbstractReport` → `EnrolmentReport`, `WaitlistReport` | Fixed header → body → footer; subclasses override the body |

---

## Project layout

```
data/courses.csv                 Legacy pipe-delimited catalogue
docs/
  TechnicalReport.md             Written report
  UMLClassDiagram.png            Class diagram image
  TaskBoard.md                   Sprint / task evidence
src/CourseRegistration/
  Models/                        Course, Student, TimeSlot, …
  DataStructures/                SortedLinkedList
  Patterns/                      Composite, State, Adapter, TemplateMethod
  Services/                      RegistrationPlatform
  ConsoleApplication.cs          Menus and I/O
<<<<<<< HEAD
tests/CourseRegistration.Tests/  12 automated tests
=======
tests/CourseRegistration.Tests/  17 automated tests
>>>>>>> f81265d (Improve demo polish: state transition messages, edge-case tests, and docs.)
ScreenshotsAndOutputs.docx       Optional screenshot pack
```

---

## Documentation

| File | Contents |
|------|----------|
| `docs/TechnicalReport.md` | Functional requirements, patterns, workflow, tests, SOLID |
| `docs/UMLClassDiagram.png` | Class diagram image for Word / print |
| `docs/TaskBoard.md` | Task board evidence |
| `ScreenshotsAndOutputs.docx` | Console screenshots (optional) |

---

## Notes

- Conflicts are **warnings**, not hard blocks.  
- Data is **in-memory** for the console session (not saved to disk).  
- Undo does not re-check prerequisites when reversing a drop.  
- There is no per-student max course count; **3** is seats per section, not courses per student.
