# TaskFlow — Fullstack Task Management Tool (.NET 8 + React.js)

A production-ready fullstack **Task Management System** built with **ASP.NET Core 8 Web API**, **Entity Framework Core**, **SQL Server**, **Serilog**, **xUnit**, **SignalR**, **SonarQube**, and **React.js (Vite)**.

---

## Key Features Implemented

### Core Requirements
- **User Authentication & Role-Based Authorization (RBAC)**
  - Secure registration & login using **BCrypt** password hashing and **JWT Bearer** authentication.
  - Supports **Admin** and **User** roles:
    - **Admin** views dashboard metrics and manages tasks across all users.
    - **Regular User** views and manages their own created/assigned tasks.
- **Full Task Management (CRUD)**
  - Create, read, update, and delete tasks.
  - Assign tasks to users, set priorities (`Low`, `Medium`, `High`, `Critical`), statuses (`Pending`, `InProgress`, `Completed`), categories, and due dates.
- **Entity Framework Core & SQL Server**
  - Clean Repository + Service architecture with `AppDbContext`, Fluent API configuration, relational indexes, and automatic database seeding (`DbInitializer`).
- **Application Logging with Serilog**
  - Structured console + daily rolling file logging (`logs/taskmanagement-.log`) for HTTP requests, authentication events, task lifecycle actions, and exceptions.
- **Global Exception Handling**
  - Centralized `GlobalExceptionMiddleware` returning consistent JSON error responses with HTTP status codes, trace IDs, and automatic Serilog error logging.
- **Unit Testing with xUnit**
  - Comprehensive unit tests covering **Controllers**, **Services**, and **Repositories (Data Access Layer)** using **xUnit**, **Moq**, and **EF Core InMemory**.
- **SonarQube Code Quality Integration**
  - Pre-configured `sonar-project.properties` for both C# (`.NET`) and JavaScript/JSX (`React`), local SonarQube container in `docker-compose.yml`, and CI pipeline in `.github/workflows/ci-sonarqube.yml`.
- **Git Branching & Merging Strategy**
  - Structured feature-branch workflow (`feature/backend-api`, `feature/unit-tests`, `feature/react-frontend`, `feature/devops-sonarqube`) merged cleanly into `main`.

### Bonus / Optional Features Included
- **Real-Time Updates via SignalR**: Live task creation, update, deletion, and import notifications pushed to connected clients via `/hubs/tasks`.
- **Search & Multi-Criteria Filtering**: Filter tasks by keyword search, status, priority, and category.
- **Export & Import**: Export tasks to **CSV** or **JSON**, and bulk-import tasks from a **JSON** file.

---

## Application Screens

| Screen | Route | Capabilities |
| :--- | :--- | :--- |
| **Sign Up / Log In** | `/auth` | Tabbed registration & login forms, role selection, JWT session persistence, redirect to Dashboard |
| **Dashboard** | `/dashboard` | Live **Completed**, **In Progress**, **Pending**, and **Overdue** counts (role-scoped for Admin vs User) + Recent Tasks table |
| **Task List** | `/tasks` | Search, Status/Priority/Category filters, Export CSV/JSON, Import JSON, Create New Task button, Task Detail links |
| **Task Detail** | `/tasks/:id` | Full task overview, metadata, creator/assignee info, Edit & Delete actions |
| **New / Edit Task** | `/tasks/new`, `/tasks/:id/edit` | Validated form with title, description, status, priority, category, due date, and user assignment |
| **User Profile** | `/profile` | Live user profile fetched from backend (`/api/auth/profile`), role badge, and Logout button |

---

## Project Architecture

```text
├── backend/
│   ├── TaskManagement.sln
│   ├── TaskManagement.API/
│   │   ├── Controllers/        # AuthController, TasksController
│   │   ├── Data/               # AppDbContext, DbInitializer, Migrations
│   │   ├── DTOs/               # AuthDtos, TaskDtos
│   │   ├── Hubs/               # SignalR TaskHub
│   │   ├── Middleware/         # GlobalExceptionMiddleware
│   │   ├── Models/             # User, TaskItem, Enums
│   │   ├── Repositories/       # IUserRepository, UserRepository, ITaskRepository, TaskRepository
│   │   ├── Services/           # IAuthService, AuthService, ITaskService, TaskService
│   │   ├── Program.cs
│   │   └── appsettings.json
│   └── TaskManagement.Tests/
│       ├── Controllers/        # AuthControllerTests, TasksControllerTests
│       ├── Services/           # AuthServiceTests, TaskServiceTests
│       └── Repositories/       # TaskRepositoryTests (EF Core InMemory)
├── frontend/
│   └── src/
│       ├── api/                # Axios client with JWT interceptor
│       ├── components/         # Layout (with SignalR), ProtectedRoute, Badges
│       ├── context/            # AuthContext
│       ├── pages/              # AuthPage, DashboardPage, TaskListPage, TaskDetailPage, TaskFormPage, ProfilePage
│       └── services/           # authService, taskService, signalRService
├── .github/workflows/          # CI build, xUnit tests & SonarQube scan
├── docker-compose.yml          # SQL Server 2022 + SonarQube LTS
└── sonar-project.properties    # SonarQube configuration for C# & JS
```

---

## Database Schema (SQL Server)

- **Users**: `Id (PK)`, `FullName`, `Email (Unique Index)`, `PasswordHash`, `Role`, `CreatedAt`
- **Tasks**: `Id (PK)`, `Title`, `Description`, `Status (Indexed)`, `Priority (Indexed)`, `Category`, `DueDate (Indexed)`, `CreatedAt`, `UpdatedAt`, `CreatedById (FK -> Users)`, `AssignedToId (FK -> Users, Nullable)`

---

## Getting Started

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 20+](https://nodejs.org/)
- SQL Server / SQL Server LocalDB (or Docker for `docker-compose up -d`)

### 1. Start SQL Server & SonarQube (Optional via Docker)
```bash
docker compose up -d
```
> By default, `backend/TaskManagement.API/appsettings.json` is configured for Windows **SQL Server LocalDB** (`(localdb)\mssqllocaldb`). If using Docker SQL Server, update `DefaultConnection` to point to `localhost,1433`.

### 2. Run the ASP.NET Core Backend
```bash
cd backend/TaskManagement.API
dotnet restore
dotnet run
```
- API runs at: `http://localhost:5000`
- Swagger UI: `http://localhost:5000/swagger`
- Health Check: `http://localhost:5000/api/health`

#### Seeded Demo Accounts
| Role | Email | Password |
| :--- | :--- | :--- |
| **Admin** | `admin@taskflow.io` | `Admin@123` |
| **User** | `user@taskflow.io` | `User@123` |

### 3. Run the React.js Frontend
```bash
cd frontend
npm install
npm run dev
```
- Frontend runs at: `http://localhost:5173`

### 4. Run xUnit Unit Tests
```bash
dotnet test backend/TaskManagement.sln --verbosity normal
```

### 5. Run SonarQube Analysis (Local)
```bash
dotnet tool install --global dotnet-sonarscanner
dotnet sonarscanner begin /k:"taskflow-task-management" /d:sonar.host.url="http://localhost:9000" /d:sonar.token="<YOUR_TOKEN>"
dotnet build backend/TaskManagement.sln
dotnet test backend/TaskManagement.sln --collect:"XPlat Code Coverage;Format=opencover"
dotnet sonarscanner end /d:sonar.token="<YOUR_TOKEN>"
```

---

## REST API Endpoints

### Auth (`/api/auth`)
- `POST /api/auth/register` — Register a new user
- `POST /api/auth/login` — Authenticate and receive JWT token
- `GET /api/auth/profile` — Get current authenticated user profile
- `GET /api/auth/users` — List users for task assignment

### Tasks (`/api/tasks`)
- `GET /api/tasks` — List tasks (supports `search`, `status`, `priority`, `category`, `sortBy`, `sortDescending`)
- `GET /api/tasks/dashboard` — Get role-aware task status counts & recent tasks
- `GET /api/tasks/{id}` — Get task details by ID
- `POST /api/tasks` — Create a new task
- `PUT /api/tasks/{id}` — Update an existing task
- `DELETE /api/tasks/{id}` — Delete a task
- `GET /api/tasks/export/csv` — Export tasks as CSV
- `GET /api/tasks/export/json` — Export tasks as JSON
- `POST /api/tasks/import` — Bulk import tasks from JSON array

### SignalR Hub
- `/hubs/tasks` — Broadcasts `TaskCreated`, `TaskUpdated`, `TaskDeleted`, and `TasksImported` events.

---

## Author
**Muhammad Hashir** — 10Pearls Shine Program (.NET Fullstack Track)
