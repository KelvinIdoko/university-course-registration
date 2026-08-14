# Task Board Evidence

Project Kanban used while building the Course Registration & Scheduling Platform.

## Backlog → Done

| ID | Task | Data structure / Pattern | Status |
|----|------|--------------------------|--------|
| T01 | Scaffold .NET solution (app + xUnit) | — | Done |
| T02 | Implement `TimeSlot`, `Course`, `Student`, `RegistrationAction` | HashSet, List | Done |
| T03 | Implement custom `SortedLinkedList<T>` | Sorted linked list | Done |
| T04 | Build catalogue + search service | Dictionary, List | Done |
| T05 | Prerequisite eligibility with `IsSubsetOf` | Set / HashSet | Done |
| T06 | Waitlist enqueue + auto-promote on drop | Queue | Done |
| T07 | Registration history undo | Stack | Done |
| T08 | Composite department hierarchy | Composite, List | Done |
| T09 | Section states Open/Full/Closed | State | Done |
| T10 | Legacy CSV adapter | Adapter | Done |
| T11 | Enrolment & waitlist reports | Template Method | Done |
| T12 | Console menu + demo seed data | — | Done |
| T13 | Unit & integration tests (≥10) | — | Done |
| T14 | Technical report + UML diagrams | — | Done |
| T15 | README + task board + git history | — | Done |

## Suggested sprint notes (presentation talking points)

1. **Sprint A — Domain & structures:** models, dictionary catalogue, sets, sorted timetable list.  
2. **Sprint B — Patterns:** State registration, Composite hierarchy, CSV Adapter, Template Method reports.  
3. **Sprint C — Workflows & quality:** waitlist promotion, undo stack, conflict alerts, tests, docs.

## Definition of Done (project)

- [x] Six mandated structures used in the specified places  
- [x] Four GoF patterns implemented as required  
- [x] ≥10 automated tests passing  
- [x] UML + technical report present under `docs/`  
- [x] Meaningful git commits  
- [x] Runnable console demo with sample CSV  
