# Task Board Evidence

Project Kanban used while building the Course Registration & Scheduling Platform.

## Team

| Name | Student ID | Focus |
|------|------------|--------|
| Kelvin Idoko | N01777723 | Sorted list, Dictionary, Composite, search/register |
| Sahasri Nunemuntala | N10010782 | Queue, Lists, Adapter, Template Method, UML |
| Hassana Abdullahi | N10000326 | HashSet, Stack, State, console UI, technical report |

## Backlog → Done

| ID | Task | Data structure / Pattern | Owner | Status |
|----|------|--------------------------|--------|--------|
| T01 | Scaffold .NET solution (app + xUnit) | — | Kelvin Idoko | Done |
| T02 | Implement `TimeSlot`, `Course`, `Student`, `RegistrationAction` | HashSet, List | Hassana Abdullahi | Done |
| T03 | Implement custom `SortedLinkedList<T>` | Sorted linked list | Kelvin Idoko | Done |
| T04 | Build catalogue + search service | Dictionary | Kelvin Idoko | Done |
| T05 | Prerequisite eligibility with `IsSubsetOf` | Set / HashSet | Hassana Abdullahi | Done |
| T06 | Waitlist enqueue + auto-promote on drop | Queue | Sahasri Nunemuntala | Done |
| T07 | Registration history undo | Stack | Hassana Abdullahi | Done |
| T08 | Composite department hierarchy | Composite | Kelvin Idoko | Done |
| T09 | Section states Open/Full/Closed | State | Hassana Abdullahi | Done |
| T10 | Legacy CSV adapter | Adapter | Sahasri Nunemuntala | Done |
| T11 | Enrolment & waitlist reports | Template Method | Sahasri Nunemuntala | Done |
| T12 | Console menu + demo seed data | — | Hassana Abdullahi | Done |
| T13 | Unit & integration tests (≥10) | — | All (each owns tests for their area) | Done |
| T14 | Technical report + UML diagrams | — | Hassana (report), Sahasri (UML) | Done |
| T15 | README + task board + git history | — | Kelvin Idoko | Done |

`List<T>` (hierarchy children, search results, enrolled roster) is owned by **Sahasri Nunemuntala** alongside the waitlist Queue.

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
