arkdown
# ServiceDesk — IT Service Desk & Incident Management System

A web-based IT support platform where employees can report technical issues and track their requests, while IT agents and admins prioritize, assign, investigate, and resolve tickets.

## Tech Stack
* **Backend & Web:** ASP.NET Core MVC (.NET 11 / C# 15)
* **Database & ORM:** Microsoft SQL Server (MSSQL) + Entity Framework Core 11
* **Authentication:** ASP.NET Core Identity (Employee, IT Agent, and Admin roles)
* **UI:** Bootstrap 5 + Chart.js
* **Real-Time & Background Jobs:** SignalR + `BackgroundService` (SLA monitoring)
* **Testing:** xUnit v3 (Microsoft.Testing.Platform)
* **IDE:** Visual Studio 2026

## Solution Structure
The solution is split into 4 projects so our team can work in parallel without stepping on each other's code:

* **`ServiceDesk.Core`** — Core models (`Ticket`, `Category`, `SlaPolicy`, comments, attachments, history), enums, and interfaces. No database or web dependencies.
* **`ServiceDesk.Infrastructure`** — SQL Server `AppDbContext`, EF Core configurations, migrations, audit interceptor, Identity (`ApplicationUser`), and backend services.
* **`ServiceDesk.Web`** — ASP.NET Core MVC app (controllers, Razor views, ViewModels, SignalR hubs, and `Program.cs`).
* **`ServiceDesk.Tests`** — Automated xUnit v3 unit tests for business rules.

## Getting Started Locally

**Clone the repository:**


1. Open ServiceDesk.slnx in Visual Studio 2026 and make sure ServiceDesk.Web is set as the Startup Project.

2. Configure your local database connection (User Secrets):

  * Right-click ServiceDesk.Web → Manage User Secrets.

  * Paste your local SQL Server connection string (never put real connection strings in appsettings.json):


        ````
        {
          "ConnectionStrings": {
            "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=ServiceDeskDb;Trusted_Connection=True;MultipleActiveResultSets=true"
          }
        }
        ````
3. Apply the database migrations:

  * Open Package Manager Console (Tools → NuGet Package Manager → Package Manager Console).
 
  * Set Default project to ServiceDesk.Infrastructure and run:
      ```
        update-database
      ```
4. Build & Run: Press Ctrl+Shift+B to verify all 4 projects build cleanly, then press F5 to run the app.
  

## Team Git & Code Rules
 * Never push directly to main (it is protected by GitHub branch rules).

 * Always sync main and create a feature sub-branch before coding:

    ```
    git checkout main
    git pull origin main
    git checkout -b feat/your-feature-name
    ```

 * Comment your code simply: Add clear comments to every file, class, and method using everyday language so teammates can read it quickly.

 * Pull Requests: Push your branch, open a PR targeting main, fill out the PR checklist, and get at least 1 teammate approval before merging.