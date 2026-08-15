# Technical Report  
## Project 3: University Course Registration & Scheduling Platform

**Course:** Data Structures  
**Deliverable:** Console application (C# / .NET 10)  
**Patterns:** Composite, State, Adapter, Template Method  

**Group members**

| Name | Student ID | Primary contribution |
|------|------------|----------------------|
| Kelvin Idoko | N01777723 | Sorted linked list, Dictionary catalogue, Composite hierarchy, search/register |
| Sahasri Nunemuntala | N10010782 | Queue waitlist, List collections, CSV Adapter, Template Method reports, UML |
| Hassana Abdullahi | N10000326 | HashSet prerequisites, Stack undo, State machine, console UI, technical report |

A full task-to-owner map is in `docs/TaskBoard.md`.

---

### 1. Introduction

This system lets students search a course catalogue, register or drop courses, join waitlists when sections are full, maintain a semester timetable, undo add/drop actions, and generate enrolment reports. The design deliberately maps each functional area onto a concrete data structure and applies four Gang of Four patterns required by the brief (3.3–3.4).

Separate Student and Admin portals support registration workflows and administrative oversight (waitlists, reports, department seat totals, close/reopen sections).

---

### 2. Functional requirements (3.3) — how they are met

This section mirrors the brief’s functional requirements and shows where each one lives in the codebase.

#### 2.1 Course Catalogue
**Requirement:** Store courses in a `Dictionary<string, Course>` keyed by course code. Each course has capacity, current enrolment count, schedule (day/time), and a prerequisite set.

**Implementation:**
- Catalogue: `RegistrationPlatform` holds `Dictionary<string, Course> _catalogue`.
- Each `Course` exposes `Capacity`, `EnrolmentCount`, `Schedule` (`TimeSlot`), and `Prerequisites` (`HashSet<string>`).
- Lookup for search/register/drop is by course code (O(1) average).

#### 2.2 Prerequisite Checking
**Requirement:** Each course has a `HashSet<string>` of prerequisite codes. A student’s completed courses are also a `HashSet<string>`. Use `IsSubsetOf()` to verify eligibility.

**Implementation:**
- `Course.Prerequisites` and `Student.CompletedCourses` are both `HashSet<string>`.
- Eligibility: `course.Prerequisites.IsSubsetOf(student.CompletedCourses)` via `Student.MeetsPrerequisites`.
- Registration is **blocked** if prerequisites are missing. The console catalogue shows Eligible vs Blocked tables (Requires / Still need).

#### 2.3 Waitlist Queue
**Requirement:** When a course is full, students join a `Queue<Student>` waitlist. When a seat opens, the front-of-queue student is auto-enrolled.

**Implementation:**
- `Course.Waitlist` is a `Queue<Student>`.
- `FullState.Register` enqueues the student (FIFO).
- On drop (or undo of an enrol), `Course.PromoteFromWaitlist()` dequeues the front student and enrols them automatically.

#### 2.4 Registration History Stack
**Requirement:** A `Stack<RegistrationAction>` records each student’s add/drop actions for undo during the add/drop period.

**Implementation:**
- `Student.RegistrationHistory` is a `Stack<RegistrationAction>`.
- Successful register/waitlist join pushes `Add`; drop pushes `Drop`.
- Undo pops the latest action (LIFO) and reverses it in `RegistrationPlatform.UndoLastAction`.

#### 2.5 Student Timetable
**Requirement:** Each student’s registered courses are stored in a sorted linked list ordered by day and time, enabling efficient conflict detection by comparing adjacent nodes.

**Implementation:**
- Custom `SortedLinkedList<Course>` on `Student.Timetable`, ordered by day → start time → course code.
- `FindAdjacentConflicts` walks neighbouring nodes only and uses `TimeSlot.Overlaps`.
- Conflicts produce a soft warning on register and appear under My schedule → Conflict alerts. Sample clash for demos: `CS201` and `STAT110` (Tuesday overlap).

#### 2.6 Department → Course Hierarchy (Composite)
**Requirement:** A Department is a composite node containing other Departments or Courses (leaves), enabling recursive operations such as counting all seats in the Faculty of Science.

**Implementation:**
- Component: `ICatalogueComponent`
- Leaf: `Course`
- Composite: `Department` with `List<ICatalogueComponent>` children
- Startup builds University → Faculty of Science / Business → departments → courses.
- Admin → Department seats calls recursive `CountTotalSeats` / `CountEnrolledSeats` / `Describe`.

#### 2.7 Registration State Machine (State)
**Requirement:** A section transitions Open → Full → Closed. `register()` behaviour changes per state (Open enrols, Full waitlists, Closed rejects).

**Implementation:**
- Context: `Course` holds `ISectionState`.
- States: `OpenState`, `FullState`, `ClosedState`.
- `Course.Register` refreshes state from seats / admin close, then delegates to `_state.Register(...)`.
- Admin can force Closed or reopen (returns to Open/Full based on seats).

#### 2.8 External Data Adapter
**Requirement:** An Adapter converts legacy CSV course data into application `Course` objects.

**Implementation:**
- Target: `ICourseDataSource`
- Adaptee shape: `LegacyCourseRecord` (pipe-delimited CSV columns)
- Adapter: `CsvCourseAdapter` maps legacy rows → `Course`
- Sample file: `data/courses.csv`. The platform never parses CSV directly; it only uses `ICourseDataSource`.

#### 2.9 Enrolment Report Template (Template Method)
**Requirement:** `AbstractReport` defines the skeleton (header → body → footer); `EnrolmentReport` and `WaitlistReport` override the body step.

**Implementation:**
- `AbstractReport.Generate()` locks the order: header → body → footer.
- Subclasses override `GenerateBody()` (and title).
- Admin menu exposes both reports.

---

### 3. Design patterns required (3.4)

| Pattern | Where applied | Purpose in this project |
|---------|---------------|-------------------------|
| **Composite** | `Department` / `Course` hierarchy via `ICatalogueComponent` | Treat individual courses and department groups uniformly; recursive seat counts (e.g. Faculty of Science). |
| **State** | `OpenState`, `FullState`, `ClosedState` on `Course` | Change `register()` behaviour based on section state without large if/else blocks. |
| **Adapter** | `CsvCourseAdapter` (+ `LegacyCourseRecord`, `ICourseDataSource`) | Convert legacy CSV data into modern `Course` objects. |
| **Template Method** | `AbstractReport` → `EnrolmentReport`, `WaitlistReport` | Define report skeleton; subclasses customise only the body. |

---

### 4. Data structure justification (summary)

| Structure | Location | Why chosen | Typical cost |
|-----------|----------|------------|--------------|
| **Dictionary&lt;string, Course&gt;** | `RegistrationPlatform` catalogue | Fast lookup by course code. | Average **O(1)** get/add |
| **HashSet&lt;string&gt;** | Prerequisites + completed courses | Fast membership; `IsSubsetOf` eligibility. | Average **O(1)** contains; subset check **O(p)** in prereq size |
| **Queue&lt;Student&gt;** | `Course.Waitlist` | Fair FIFO auto-enrolment. | **O(1)** enqueue/dequeue |
| **Stack&lt;RegistrationAction&gt;** | `Student.RegistrationHistory` | LIFO undo of latest add/drop. | **O(1)** push/pop |
| **Sorted linked list** | `Student.Timetable` | Day/time order; adjacent-node conflict checks. | Insert **O(n)**; adjacent conflicts **O(n)** |
| **List&lt;T&gt;** | Department children, search results, enrolled roster | Ordered collections for hierarchy and queries. | Index **O(1)**; scan **O(n)** |

---

### 5. Core registration workflow

1. Resolve student + course from dictionaries.  
2. Reject if already registered.  
3. Verify prerequisites with `HashSet.IsSubsetOf` (hard block if missing).  
4. Detect potential timetable overlaps (soft warning).  
5. Delegate to `Course.Register` (State pattern).  
6. On enrol: insert into sorted timetable + push `Add` onto history stack.  
7. On drop: remove enrolment/timetable entry, push `Drop`, then `PromoteFromWaitlist()` (Queue).  
8. Undo pops the stack and reverses the action.

State transitions are surfaced in registration/drop messages (e.g. `[CS101: Open → Full]`) so the State pattern is visible during demos.

---

### 6. Testing strategy

xUnit suite under `tests/CourseRegistration.Tests` (17 cases, minimum required is 10):

1. Sorted list insertion order  
2. Adjacent conflict detection  
3. Prerequisite `IsSubsetOf` eligibility  
4. Open → Full state transition + waitlist  
5. Closed state rejection  
6. Waitlist promotion on drop  
7. Stack-based undo  
8. Composite recursive seat counts  
9. CSV adapter conversion  
10. Template Method report structure  
11. Integration: prereq failure, conflict warning, search, drop  
12. Catalogue dictionary keyed by code  
13. Empty-stack undo failure  
14. Already enrolled + duplicate waitlist rejection  
15. Open → Full message on last seat  
16. Search returns ordered `List<Course>`  
17. Adapter rejects invalid capacity  

Run with `dotnet test`.

---

### 7. SOLID and code quality

- **S:** `RegistrationPlatform` orchestrates; patterns/models stay focused; console UI is separate.  
- **O:** New reports subclass `AbstractReport`; new states implement `ISectionState`.  
- **L:** Any `ICatalogueComponent` is usable where a component is expected.  
- **I:** Narrow ports (`ICourseDataSource`, `ISectionState`, `ICatalogueComponent`).  
- **D:** Platform depends on `ICourseDataSource`, not on file I/O details.

Clear domain naming (`Course`, `Student`, `TimeSlot`, `RegistrationAction`) and folder modularity (`Models`, `DataStructures`, `Patterns/*`, `Services`) keep the codebase examinable.

---

### 8. How to run

```bash
dotnet run --project src/CourseRegistration/CourseRegistration.csproj
dotnet test
```

Sample data: `data/courses.csv`. Seeded student/admin logins are documented in `README.md`. Optional screenshot evidence may be kept in `ScreenshotsAndOutputs.docx`.

---

### 8.1 Live demo script (~3 minutes)

| Step | Who | Action | What to point out |
|------|-----|--------|-------------------|
| 1 | Kelvin | Run app → Student login `S1001` / `kelvin123` | Catalogue is a Dictionary; search returns a List |
| 2 | Kelvin | Register `CS201`, then `STAT110` | Soft conflict warning; sorted timetable + adjacent check |
| 3 | Sahasri | Use `S1003` (no prereqs) on `CS201` | HashSet `IsSubsetOf` hard block |
| 4 | Sahasri | Fill a capacity-3 course with 3 students, 4th waitlists | Queue + State Open → Full message |
| 5 | Sahasri | Drop one enrolled student | FIFO auto-enrol from waitlist |
| 6 | Hassana | Undo last action | Stack LIFO |
| 7 | Hassana | Admin `ADMIN` / `admin123` → close a section, reopen | State Closed / reopen |
| 8 | Hassana | Department seats + enrolment/waitlist reports | Composite + Template Method |

---

### 9. Limitations & future work

- Soft conflict warnings (registration still allowed) — hard blocks could be added.  
- Persistence is in-memory for the console session.  
- Undo does not re-check prerequisites when reversing a drop (acceptable for add/drop period demo).

---

### 10. Conclusion

The platform satisfies the 3.3 functional requirements and the 3.4 design-pattern table: mandated data structures are used in the specified places, Composite / State / Adapter / Template Method are implemented as required, and behaviour is covered by automated unit and integration tests plus UML documentation under `docs/`.
