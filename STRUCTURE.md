# ADRA Project Structure

Generated on: 2024

## ?? Complete Directory Structure

```
C:\GitHub\gauravpal4\ADRA\
?
??? ?? .cursorrules              # Cursor IDE coding standards
??? ?? .gitignore                # Git ignore rules
??? ?? AGENTS.md                 # Agent architecture documentation
??? ?? AI_GUIDELINES.md          # AI assistant guidelines
??? ?? LICENSE                   # MIT License
??? ?? MEMORY.md                 # Agent memory & context management
??? ?? Plan.md                   # Development roadmap
??? ?? README.md                 # Project overview
?
??? ?? .github/                  # GitHub-specific files
?   ??? workflows/               # GitHub Actions CI/CD workflows
?
??? ?? .vscode/                  # VS Code workspace settings
?
??? ?? docker/                   # Docker configuration files
?
??? ?? docs/                     # Documentation
?   ??? api_spec.md              # REST + SignalR API specification
?   ??? architecture.md          # System architecture
?   ??? data_model.md            # Database schema & ERD
?   ??? product_spec.md          # Feature requirements
?
??? ?? scripts/                  # Utility scripts
?
??? ?? src/                      # Source code
?   ?
?   ??? ?? Agent.Backend/        # .NET 8 Web API
?   ?   ??? Agents/              # Semantic Kernel agents (DBA, Safety, Orchestrator)
?   ?   ??? Configuration/       # Configuration classes
?   ?   ??? Controllers/         # REST API controllers
?   ?   ??? DTOs/                # Data Transfer Objects
?   ?   ??? Extensions/          # Service extensions
?   ?   ??? Hubs/                # SignalR hubs (ThoughtStreamHub)
?   ?   ??? Middleware/          # Custom middleware (auth, error handling)
?   ?   ??? Models/              # Domain models
?   ?   ??? Plugins/             # Kernel plugins (DatabaseMonitor, Schema, Proposal)
?   ?   ??? Repositories/        # Data access layer
?   ?   ??? Services/            # Business logic (Gatekeeper, Rollback, Monitoring)
?   ?
?   ??? ?? Agent.Database/       # SQL Server scripts
?   ?   ??? migrations/          # Database migrations (DbUp)
?   ?   ??? schema/              # Table definitions
?   ?   ??? seed-data/           # Initial data
?   ?   ??? stored-procedures/   # T-SQL procedures (sp_GetTopExpensiveQueries, etc.)
?   ?   ??? views/               # Database views
?   ?
?   ??? ?? Agent.Frontend/       # React 18 application
?       ??? public/              # Static assets
?       ??? src/
?           ??? assets/          # Images, fonts, icons
?           ??? components/      # React components (AgentThoughtStream, ProposalCard, etc.)
?           ??? hooks/           # Custom React hooks (useSignalR, usePendingProposals)
?           ??? services/        # API clients (SignalR, REST)
?           ??? stores/          # Zustand stores (thoughtStreamStore, proposalStore)
?           ??? types/           # TypeScript type definitions
?           ??? utils/           # Utility functions
?
??? ?? tests/                    # Test projects
    ??? Agent.Backend.Tests/     # xUnit backend tests
    ??? Agent.Frontend.Tests/    # Vitest frontend tests
    ??? Integration.Tests/       # End-to-end integration tests
```

---

## ?? Structure Statistics

| Category | Count | Description |
|----------|-------|-------------|
| **Root Files** | 8 | Documentation and config files |
| **Main Folders** | 7 | Core project directories |
| **Backend Folders** | 11 | .NET 8 backend organization |
| **Frontend Folders** | 8 | React app organization |
| **Database Folders** | 5 | SQL Server scripts |
| **Test Projects** | 3 | Testing infrastructure |
| **Total Folders** | 34+ | Complete project structure |

---

## ?? Purpose of Each Directory

### **Root Level**

| Directory/File | Purpose |
|----------------|---------|
| `.github/workflows/` | GitHub Actions CI/CD pipelines |
| `.vscode/` | VS Code tasks, launch configs, extensions |
| `docker/` | Dockerfiles for backend, frontend, SQL Server |
| `docs/` | Technical documentation (specs, architecture) |
| `scripts/` | Utility scripts (setup, deployment, database) |
| `src/` | All source code |
| `tests/` | All test projects |

### **Backend (src/Agent.Backend/)**

| Directory | Purpose | Example Files |
|-----------|---------|---------------|
| `Agents/` | Semantic Kernel agents | `DBAAgent.cs`, `SafetyAgent.cs`, `OrchestratorAgent.cs` |
| `Plugins/` | Kernel function plugins | `DatabaseMonitorPlugin.cs`, `SchemaPlugin.cs`, `ProposalPlugin.cs` |
| `Services/` | Business logic | `GatekeeperService.cs`, `RollbackService.cs`, `MonitoringBackgroundService.cs` |
| `Repositories/` | Data access | `PendingActionsRepository.cs`, `ExecutionLogRepository.cs` |
| `Controllers/` | REST API endpoints | `ProposalsController.cs`, `MetricsController.cs` |
| `Hubs/` | SignalR real-time | `ThoughtStreamHub.cs` |
| `Models/` | Domain entities | `PendingAction.cs`, `ExecutionLog.cs`, `PerformanceMetric.cs` |
| `DTOs/` | API contracts | `ProposalDto.cs`, `MetricsDto.cs` |
| `Extensions/` | Service registration | `ServiceCollectionExtensions.cs` |
| `Middleware/` | HTTP pipeline | `ExceptionHandlerMiddleware.cs`, `RateLimitingMiddleware.cs` |
| `Configuration/` | App settings classes | `OpenAIOptions.cs`, `DatabaseOptions.cs` |

### **Frontend (src/Agent.Frontend/src/)**

| Directory | Purpose | Example Files |
|-----------|---------|---------------|
| `components/` | React UI components | `AgentThoughtStream.tsx`, `ProposalCard.tsx`, `MetricsDashboard.tsx` |
| `hooks/` | Custom React hooks | `useSignalRConnection.ts`, `usePendingProposals.ts`, `useMetrics.ts` |
| `stores/` | Zustand state management | `thoughtStreamStore.ts`, `proposalStore.ts`, `metricsStore.ts` |
| `services/` | API clients | `signalRClient.ts`, `apiClient.ts` |
| `types/` | TypeScript definitions | `AgentThought.ts`, `Proposal.ts`, `Metrics.ts` |
| `utils/` | Helper functions | `formatters.ts`, `validators.ts`, `constants.ts` |
| `assets/` | Static files | Images, fonts, icons |

### **Database (src/Agent.Database/)**

| Directory | Purpose | Example Files |
|-----------|---------|---------------|
| `schema/` | Table definitions | `001_PendingActions.sql`, `002_ExecutionLogs.sql` |
| `stored-procedures/` | T-SQL procedures | `sp_GetTopExpensiveQueries.sql`, `sp_GetTableSchema.sql` |
| `views/` | Database views | `vw_ProposalSummary.sql`, `vw_PerformanceComparison.sql` |
| `migrations/` | DbUp migrations | `001_InitialSetup.sql`, `002_AddIndexes.sql` |
| `seed-data/` | Initial data | `SeedProposals.sql`, `SeedTestData.sql` |

### **Tests**

| Directory | Purpose | Framework |
|-----------|---------|-----------|
| `Agent.Backend.Tests/` | Backend unit tests | xUnit + Moq |
| `Agent.Frontend.Tests/` | Frontend unit tests | Vitest + React Testing Library |
| `Integration.Tests/` | End-to-end tests | xUnit + TestContainers |

---

## ?? Next Steps

### **1. Initialize .NET Backend**
```powershell
cd src\Agent.Backend
dotnet new webapi -n Agent.Backend
dotnet add package Microsoft.SemanticKernel
dotnet add package Microsoft.AspNetCore.SignalR
dotnet add package Dapper
dotnet add package Serilog.AspNetCore
```

### **2. Initialize React Frontend**
```powershell
cd src\Agent.Frontend
npm create vite@latest . -- --template react-ts
npm install @microsoft/signalr zustand tailwindcss
npm install -D @types/react @types/react-dom
```

### **3. Create Docker Compose**
Create `docker-compose.yml` in root to orchestrate:
- SQL Server container
- Backend API container
- Frontend container

### **4. Set Up CI/CD**
Create `.github/workflows/ci.yml` for:
- Automated builds
- Unit tests
- Integration tests
- Deployment to Azure

---

## ?? File Naming Conventions

### **C# Files**
- PascalCase: `DBAAgent.cs`, `GatekeeperService.cs`
- Interfaces: `IAgentOrchestrator.cs`
- Tests: `DBAAgentTests.cs`

### **React/TypeScript Files**
- PascalCase for components: `AgentThoughtStream.tsx`
- camelCase for utilities: `formatTimestamp.ts`
- PascalCase for types: `AgentThought.ts`

### **SQL Files**
- Prefix with number: `001_PendingActions.sql`
- Stored procedures: `sp_GetTopExpensiveQueries.sql`
- Views: `vw_ProposalSummary.sql`

---

## ?? Folder Status

| Folder | Status | Ready for |
|--------|--------|-----------|
| `docs/` | ? Complete | Documentation done |
| `src/Agent.Backend/` | ?? Structure ready | Code implementation |
| `src/Agent.Frontend/` | ?? Structure ready | Code implementation |
| `src/Agent.Database/` | ?? Structure ready | SQL scripts |
| `tests/` | ?? Structure ready | Test implementation |
| `.github/workflows/` | ?? Empty | CI/CD setup |
| `docker/` | ?? Empty | Docker configuration |
| `scripts/` | ?? Empty | Utility scripts |

---

**Structure Last Updated**: 2024  
**Ready for**: Code implementation (Phase 2 - Weeks 3-6)
