# ??? ADRA System Architecture

**Version**: 1.0  
**Last Updated**: 2024  
**Status**: Design Approved

---

## ?? Table of Contents

1. [System Overview](#system-overview)
2. [Architecture Patterns](#architecture-patterns)
3. [Component Design](#component-design)
4. [Data Flow](#data-flow)
5. [Technology Stack](#technology-stack)
6. [Deployment Architecture](#deployment-architecture)
7. [Scalability & Performance](#scalability--performance)
8. [Security Architecture](#security-architecture)

---

## ?? System Overview

ADRA is a **multi-agent autonomous system** built on three core layers:

```
???????????????????????????????????????????????????????????????
?                   PRESENTATION LAYER                        ?
?              React + SignalR (Real-Time UI)                 ?
???????????????????????????????????????????????????????????????
                      ? WebSocket + REST
???????????????????????????????????????????????????????????????
?                   APPLICATION LAYER                         ?
?   .NET 8 + Semantic Kernel (Multi-Agent Orchestration)      ?
?  ????????????  ????????????  ????????????  ?????????????   ?
?  ?DBA Agent ?  ?Safety    ?  ?Orchestr. ?  ?Gatekeeper ?   ?
?  ?          ?  ?Agent     ?  ?          ?  ?API        ?   ?
?  ????????????  ????????????  ????????????  ?????????????   ?
???????????????????????????????????????????????????????????????
                      ? ADO.NET / Dapper
???????????????????????????????????????????????????????????????
?                    DATA LAYER                               ?
?  ????????????????  ????????????????  ???????????????????   ?
?  ? Production DB?  ? Metadata DB  ?  ? DMVs & Plans    ?   ?
?  ? (SQL Server) ?  ? (SQL Server) ?  ? (Read-Only)     ?   ?
?  ????????????????  ????????????????  ???????????????????   ?
???????????????????????????????????????????????????????????????
```

### **Design Philosophy**

1. **Autonomous but Supervised**: AI makes decisions, humans approve
2. **Fail-Safe by Default**: All changes are reversible via rollback
3. **Observable Everywhere**: Every action is logged and streamed
4. **Extensible Core**: Plugin architecture for new agents/tools

---

## ?? Architecture Patterns

### **1. Multi-Agent System (Semantic Kernel)**

**Pattern**: Agent Group Chat with specialized roles

```
????????????????
? Orchestrator ?  ? Coordinates workflow
????????????????
       ?
   ??????????
   ? Kernel ?  ? Semantic Kernel runtime
   ??????????
       ?
  ????????????????????????
  ?         ?            ?
???????  ????????  ???????????
? DBA ?  ?Safety?  ?Plugins  ?
?Agent?  ?Agent ?  ?(Tools)  ?
???????  ????????  ???????????
```

**Agent Collaboration:**
```csharp
// Simplified agent chat flow
var kernel = Kernel.CreateBuilder()
    .AddAzureOpenAIChatCompletion(deploymentName, endpoint, apiKey)
    .Build();

kernel.Plugins.Add(KernelPluginFactory.CreateFromType<DatabaseMonitorPlugin>());
kernel.Plugins.Add(KernelPluginFactory.CreateFromType<SchemaPlugin>());
kernel.Plugins.Add(KernelPluginFactory.CreateFromType<ProposalPlugin>());

var dbaAgent = new ChatCompletionAgent
{
    Name = "DBAAgent",
    Instructions = "You are an expert SQL Server DBA...",
    Kernel = kernel
};

var safetyAgent = new ChatCompletionAgent
{
    Name = "SafetyAgent",
    Instructions = "You validate proposals for safety...",
    Kernel = kernel
};

var chat = new AgentGroupChat(dbaAgent, safetyAgent)
{
    ExecutionSettings = new()
    {
        TerminationStrategy = new ApprovalRequiredTerminationStrategy()
    }
};

await chat.InvokeAsync();
```

---

### **2. Event-Driven Architecture (SignalR)**

**Pattern**: Push-based real-time updates

```
???????????????
? Background  ?
? Worker      ?
? (Monitoring)?
???????????????
       ? Publishes events
       ?
????????????????      WebSocket      ????????????????
? SignalR Hub  ??????????????????????? React Client ?
? (Thought     ?                     ? (Dashboard)  ?
?  Stream)     ????????????????????????              ?
????????????????      Real-time       ????????????????
```

**Event Types:**
```typescript
// SignalR event contracts
interface AgentThought {
  id: string;
  timestamp: Date;
  agentName: "DBA" | "Safety" | "Orchestrator";
  type: "observation" | "thought" | "action" | "validation";
  content: string;
}

interface ProposalCreated {
  proposalId: number;
  tsqlCode: string;
  reasoning: string;
  riskLevel: "LOW" | "MEDIUM" | "HIGH";
  estimatedImpact: string;
}

interface MetricsUpdated {
  queryId: string;
  cpuTime: number;
  logicalReads: number;
  duration: number;
  timestamp: Date;
}
```

---

### **3. Repository Pattern (Data Access)**

**Pattern**: Abstraction over database operations

```
???????????????????
?   Controllers   ?
???????????????????
         ?
    ???????????
    ?Services ?  ? Business logic
    ???????????
         ?
  ???????????????
  ?Repositories ?  ? Data access abstraction
  ???????????????
         ?
    ???????????
    ? Dapper  ?  ? Lightweight ORM
    ???????????
         ?
  ???????????????
  ? SQL Server  ?
  ???????????????
```

**Example:**
```csharp
public interface IPendingActionsRepository
{
    Task<int> CreateAsync(PendingAction action);
    Task<PendingAction?> GetByIdAsync(int id);
    Task<IEnumerable<PendingAction>> GetPendingAsync();
    Task MarkApprovedAsync(int id, string approverName);
    Task MarkExecutedAsync(int id, DateTime executedAt);
}

public class PendingActionsRepository : IPendingActionsRepository
{
    private readonly IDbConnection _db;

    public async Task<int> CreateAsync(PendingAction action)
    {
        const string sql = @"
            INSERT INTO PendingActions (TsqlCode, Reasoning, RollbackSql, RiskLevel, CreatedAt)
            OUTPUT INSERTED.Id
            VALUES (@TsqlCode, @Reasoning, @RollbackSql, @RiskLevel, @CreatedAt)";

        return await _db.ExecuteScalarAsync<int>(sql, action);
    }
}
```

---

### **4. Background Service (Monitoring Loop)**

**Pattern**: Hosted Service for continuous monitoring

```csharp
public class MonitoringBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHubContext<ThoughtStreamHub> _hubContext;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope = _scopeFactory.CreateScope();
            var orchestrator = scope.ServiceProvider.GetRequiredService<IOrchestrator>();

            // 1. Query DMVs for slow queries
            var slowQueries = await orchestrator.DetectSlowQueriesAsync();

            if (slowQueries.Any())
            {
                // 2. Stream observation to UI
                await _hubContext.Clients.All.SendAsync("ThoughtReceived", new {
                    Type = "observation",
                    Content = $"Found {slowQueries.Count} slow queries"
                });

                // 3. Invoke DBA Agent
                await orchestrator.AnalyzeAndProposeAsync(slowQueries);
            }

            // Wait 60 seconds before next check
            await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);
        }
    }
}
```

---

## ?? Component Design

### **Frontend Components (React + TypeScript)**

```
/src/Agent.Frontend
??? components/
?   ??? AgentThoughtStream.tsx      # Real-time thought feed
?   ??? ProposalApprovalCard.tsx    # Approval UI
?   ??? MetricsDashboard.tsx        # Performance charts
?   ??? QueryPlanViewer.tsx         # Execution plan visualization
?   ??? RiskBadge.tsx               # LOW/MEDIUM/HIGH indicator
??? hooks/
?   ??? useSignalRConnection.ts     # SignalR WebSocket hook
?   ??? usePendingProposals.ts      # Fetch pending actions
?   ??? useMetrics.ts               # Real-time metrics
??? stores/
?   ??? thoughtStreamStore.ts       # Zustand store for thoughts
?   ??? proposalStore.ts            # Zustand store for proposals
??? services/
    ??? apiClient.ts                # REST API wrapper
    ??? signalRClient.ts            # SignalR connection manager
```

**Key Component:**
```typescript
// AgentThoughtStream.tsx
export const AgentThoughtStream: React.FC = () => {
  const { thoughts } = useThoughtStreamStore();
  const connection = useSignalRConnection();

  useEffect(() => {
    connection?.on('ThoughtReceived', (thought: AgentThought) => {
      addThought(thought);
    });

    return () => connection?.off('ThoughtReceived');
  }, [connection]);

  return (
    <div className="bg-gray-900 p-4 font-mono text-sm h-screen overflow-y-auto">
      {thoughts.map(thought => (
        <div key={thought.id} className="mb-2">
          <span className="text-gray-500">[{thought.timestamp}]</span>
          <span className={getIconForType(thought.type)}> {thought.content}</span>
        </div>
      ))}
    </div>
  );
};
```

---

### **Backend Services (.NET 8)**

```
/src/Agent.Backend
??? Agents/
?   ??? DBAAgent.cs                 # Index optimization agent
?   ??? SafetyAgent.cs              # Validation agent
?   ??? OrchestratorAgent.cs        # Workflow coordinator
??? Plugins/
?   ??? DatabaseMonitorPlugin.cs    # DMV query plugin
?   ??? SchemaPlugin.cs             # Table schema plugin
?   ??? ProposalPlugin.cs           # Save proposal plugin
??? Services/
?   ??? MonitoringBackgroundService.cs
?   ??? GatekeeperService.cs        # Executes approved TSQL
?   ??? RollbackService.cs          # Performance verification
?   ??? MetricsCollector.cs         # Before/after metrics
??? Hubs/
?   ??? ThoughtStreamHub.cs         # SignalR hub
??? Repositories/
?   ??? PendingActionsRepository.cs
?   ??? ExecutionLogRepository.cs
?   ??? MetricsRepository.cs
??? Controllers/
    ??? ProposalsController.cs      # REST API for proposals
    ??? MetricsController.cs        # REST API for metrics
```

**Key Service:**
```csharp
public class GatekeeperService : IGatekeeperService
{
    private readonly IPendingActionsRepository _repo;
    private readonly IDbConnection _productionDb;
    private readonly IMetricsCollector _metrics;
    private readonly IRollbackService _rollback;

    public async Task<ExecutionResult> ExecuteProposalAsync(int proposalId)
    {
        var proposal = await _repo.GetByIdAsync(proposalId);
        if (proposal?.Status != "Approved")
            throw new InvalidOperationException("Proposal not approved");

        // 1. Capture baseline metrics
        var baseline = await _metrics.CaptureAsync(proposal.TargetQuery);

        // 2. Execute TSQL
        try
        {
            await _productionDb.ExecuteAsync(proposal.TsqlCode);
            await _repo.MarkExecutedAsync(proposalId, DateTime.UtcNow);
        }
        catch (Exception ex)
        {
            await _repo.MarkFailedAsync(proposalId, ex.Message);
            throw;
        }

        // 3. Wait for query traffic (5 minutes)
        await Task.Delay(TimeSpan.FromMinutes(5));

        // 4. Capture post-execution metrics
        var current = await _metrics.CaptureAsync(proposal.TargetQuery);

        // 5. Verify improvement
        var improved = await _rollback.VerifyImprovementAsync(baseline, current);

        if (!improved)
        {
            // Auto-rollback
            await _productionDb.ExecuteAsync(proposal.RollbackSql);
            await _repo.MarkRolledBackAsync(proposalId);
            return ExecutionResult.RolledBack;
        }

        return ExecutionResult.Success;
    }
}
```

---

### **Database Schema**

```
/src/Agent.Database
??? schema/
?   ??? 001_PendingActions.sql
?   ??? 002_ExecutionLogs.sql
?   ??? 003_Metrics.sql
?   ??? 004_Indexes.sql
??? stored-procedures/
?   ??? sp_GetTopExpensiveQueries.sql
?   ??? sp_GetTableSchema.sql
?   ??? sp_CaptureMetrics.sql
??? migrations/
    ??? 001_InitialSetup.sql
```

---

## ?? Data Flow

### **End-to-End Flow: Slow Query Detection ? Approval ? Execution**

```mermaid
sequenceDiagram
    participant BG as Background Worker
    participant DB as SQL Server (DMVs)
    participant DBA as DBA Agent
    participant Safety as Safety Agent
    participant Hub as SignalR Hub
    participant UI as React Dashboard
    participant User as Human DBA
    participant GK as Gatekeeper Service
    participant Prod as Production DB

    BG->>DB: Query DMVs (every 60s)
    DB-->>BG: Top 10 slow queries
    BG->>Hub: Stream: "Found 3 slow queries"
    Hub-->>UI: WebSocket update

    BG->>DBA: Analyze query #1
    DBA->>DB: GetTableSchema("Orders")
    DB-->>DBA: Columns + indexes
    DBA->>DBA: Generate optimized index
    DBA->>Hub: Stream: "Proposing index IX_Orders_CustomerId"
    Hub-->>UI: WebSocket update

    DBA->>Safety: Validate proposal
    Safety->>Safety: Check for DROP/TRUNCATE
    Safety-->>DBA: APPROVED (LOW risk)
    Safety->>Hub: Stream: "Validation passed"
    Hub-->>UI: WebSocket update

    DBA->>DB: Insert into PendingActions
    DB-->>DBA: ProposalId = 42
    DBA->>Hub: Stream: "Proposal #42 ready for approval"
    Hub-->>UI: WebSocket update
    UI-->>User: Display approval card

    User->>UI: Click "Approve"
    UI->>GK: POST /api/proposals/42/approve
    GK->>DB: UPDATE PendingActions SET Status='Approved'

    GK->>Prod: Capture baseline metrics
    Prod-->>GK: CPU=320ms, Reads=45k, Duration=850ms

    GK->>Prod: EXECUTE proposal TSQL
    Prod-->>GK: Success

    GK->>GK: Wait 5 minutes

    GK->>Prod: Capture current metrics
    Prod-->>GK: CPU=5ms, Reads=50, Duration=10ms

    GK->>GK: Verify improvement (98.8% faster)
    GK->>Hub: Stream: "Proposal #42 succeeded!"
    Hub-->>UI: WebSocket update
```

---

## ??? Technology Stack

### **Frontend**

| Category | Technology | Version | Purpose |
|----------|-----------|---------|---------|
| **Framework** | React | 18.x | UI library |
| **Language** | TypeScript | 5.x | Type safety |
| **Build Tool** | Vite | 5.x | Fast bundling |
| **State Management** | Zustand | 4.x | Lightweight state |
| **Real-Time** | SignalR Client | 8.x | WebSocket connection |
| **Styling** | Tailwind CSS | 3.x | Utility-first CSS |
| **UI Components** | shadcn/ui | Latest | Accessible components |
| **Charts** | Recharts | 2.x | Performance graphs |
| **Code Highlighting** | Prism.js | 1.x | TSQL syntax highlighting |

### **Backend**

| Category | Technology | Version | Purpose |
|----------|-----------|---------|---------|
| **Framework** | .NET | 8.0 | Web API |
| **Language** | C# | 12.0 | Primary language |
| **AI Orchestration** | Semantic Kernel | 1.x | Multi-agent framework |
| **LLM** | Azure OpenAI | GPT-4 Turbo | Agent reasoning |
| **Real-Time** | SignalR | 8.x | WebSocket server |
| **ORM** | Dapper | 2.x | Lightweight data access |
| **Validation** | FluentValidation | 11.x | Input validation |
| **Logging** | Serilog | 3.x | Structured logging |
| **Testing** | xUnit | 2.x | Unit tests |
| **Mocking** | Moq | 4.x | Test mocks |

### **Database**

| Category | Technology | Version | Purpose |
|----------|-----------|---------|---------|
| **Database** | SQL Server | 2019+ | Production DB |
| **Monitoring** | DMVs | Built-in | Performance views |
| **Migration** | DbUp | 5.x | Schema versioning |

### **DevOps**

| Category | Technology | Purpose |
|----------|-----------|---------|
| **Containerization** | Docker | Multi-container deployment |
| **Orchestration** | Docker Compose | Local development |
| **CI/CD** | GitHub Actions | Automated builds |
| **Hosting** | Azure App Service | Production hosting |

---

## ?? Deployment Architecture

### **Local Development**

```yaml
# docker-compose.yml
version: '3.8'

services:
  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    environment:
      ACCEPT_EULA: Y
      SA_PASSWORD: YourStrong@Passw0rd
    ports:
      - "1433:1433"
    volumes:
      - sqldata:/var/opt/mssql

  backend:
    build: ./src/Agent.Backend
    environment:
      ConnectionStrings__Production: "Server=sqlserver;Database=ProductionDB;..."
      ConnectionStrings__Metadata: "Server=sqlserver;Database=ADRAMetadata;..."
      OpenAI__ApiKey: ${OPENAI_API_KEY}
    ports:
      - "5000:8080"
    depends_on:
      - sqlserver

  frontend:
    build: ./src/Agent.Frontend
    environment:
      VITE_API_URL: http://backend:8080
    ports:
      - "5173:80"
    depends_on:
      - backend

volumes:
  sqldata:
```

### **Production (Azure)**

```
??????????????????????????????????????????????????????????
?                    Azure Front Door                    ?
?              (CDN + WAF + Load Balancer)               ?
??????????????????????????????????????????????????????????
                 ?
        ???????????????????
        ?                 ?
????????????????  ????????????????
? App Service  ?  ? Static Web   ?
? (.NET API)   ?  ? App (React)  ?
? Premium P1v3 ?  ?              ?
????????????????  ????????????????
        ?
        ????????????????????????????????????
        ?                ?                 ?
????????????????  ????????????????  ????????????????
? Azure SQL DB ?  ? Key Vault    ?  ? App Insights ?
? (DTU/vCore)  ?  ? (API Keys)   ?  ? (Monitoring) ?
????????????????  ????????????????  ????????????????
```

**Resource Sizing:**
- **App Service**: P1v3 (2 vCPU, 8 GB RAM)
- **Azure SQL**: S3 (100 DTUs) or GP_Gen5_4 (4 vCores)
- **Static Web App**: Free tier (sufficient for React SPA)

---

## ? Scalability & Performance

### **Performance Targets**

| Component | Metric | Target | Current |
|-----------|--------|--------|---------|
| **Monitoring Loop** | CPU Overhead | < 1% | TBD |
| **DMV Queries** | Response Time | < 500ms | TBD |
| **Agent Reasoning** | P95 Latency | < 5 seconds | GPT-4 dependent |
| **SignalR** | Message Latency | < 100ms | TBD |
| **REST API** | P95 Latency | < 200ms | TBD |
| **Frontend** | First Paint | < 1 second | TBD |

### **Scalability Strategies**

1. **Horizontal Scaling**:
   - Multiple backend instances behind Azure Load Balancer
   - SignalR backplane (Azure SignalR Service)
   - Read replicas for metadata DB

2. **Caching**:
   - Redis cache for table schemas (1 hour TTL)
   - In-memory cache for DMV results (5 minutes TTL)

3. **Queue-Based Processing**:
   - Azure Service Bus for proposal processing
   - Decouples monitoring from execution

---

## ?? Security Architecture

### **Authentication & Authorization**

```
??????????????
?   User     ?
??????????????
      ? Login
??????????????????????
? Azure AD B2C       ?
? (OAuth 2.0)        ?
??????????????????????
      ? JWT Token
??????????????????????
? .NET Web API       ?
? [Authorize] attr   ?
??????????????????????
      ? Claims-based
??????????????????????
? Role Check:        ?
? - DBA (approve)    ?
? - Viewer (read)    ?
??????????????????????
```

### **Data Protection**

| Data Type | Protection Method |
|-----------|-------------------|
| **API Keys** | Azure Key Vault + Managed Identity |
| **Connection Strings** | User Secrets (dev), Key Vault (prod) |
| **TSQL in Transit** | TLS 1.2+ (encrypted) |
| **TSQL at Rest** | Transparent Data Encryption (TDE) |
| **Audit Logs** | Immutable append-only table |

### **SQL Injection Prevention**

```csharp
// ? GOOD: Parameterized
const string sql = "SELECT * FROM Orders WHERE CustomerId = @id";
await db.QueryAsync(sql, new { id = customerId });

// ? BAD: String concatenation (blocked by Safety Agent)
var sql = $"SELECT * FROM Orders WHERE CustomerId = {customerId}";
```

---

## ?? Monitoring & Observability

### **Application Insights Integration**

```csharp
services.AddApplicationInsightsTelemetry();

// Custom metrics
_telemetryClient.TrackMetric("ProposalsCreated", 1);
_telemetryClient.TrackMetric("RollbacksExecuted", 1);

// Custom events
_telemetryClient.TrackEvent("ProposalApproved", new Dictionary<string, string>
{
    ["ProposalId"] = proposalId.ToString(),
    ["ApprovedBy"] = userName,
    ["RiskLevel"] = riskLevel
});
```

### **Health Checks**

```csharp
builder.Services.AddHealthChecks()
    .AddSqlServer(productionConnString, name: "production-db")
    .AddSqlServer(metadataConnString, name: "metadata-db")
    .AddCheck<OpenAIHealthCheck>("openai-api")
    .AddCheck<SignalRHealthCheck>("signalr-hub");

app.MapHealthChecks("/health");
```

---

## ?? Future Architecture Enhancements

1. **Event Sourcing**: Store all state changes as immutable events
2. **CQRS**: Separate read/write models for better scalability
3. **Multi-Tenancy**: Support multiple SQL Server instances per deployment
4. **Plugin Marketplace**: Allow custom agents/plugins from community

---

**Document Owner**: Gaurav Pal  
**Last Reviewed**: 2024  
**Next Review**: Q2 2024
