# Fitness Center Management System (CSE 422 – Lab 8)

**Student:** Koang Anh Kiet  
**Student ID:** 2231200101  
**Course:** Coding Practice (CSE 422) – Eastern International University

## Solution Structure

- `FitnessCenter.Domain` — Core domain entities, value objects (`record`), interfaces, domain events, and Part 1 refactored fee calculator.
- `FitnessCenter.Application` — Application services, business rules, Strategy, Factory Method, Observer, Singleton (DI), Generic Repository (`IRepository<T>`), and Caching Decorator (`CachedFitnessClassService`).
- `FitnessCenter.Web` — ASP.NET Core MVC web application for managing Members, Fitness Classes, and Bookings.
- `FitnessCenter.Tests` — xUnit test suite covering Parts 1–5.
- `docs/` — Lab 8 report (`.docx` & `.md`) with UML and Microservices diagrams.

## Running the Project

```powershell
dotnet build
dotnet test
dotnet run --project FitnessCenter.Web
```
