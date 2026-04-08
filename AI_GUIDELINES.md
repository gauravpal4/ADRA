# 🤖 Guidelines for AI Assistants (Claude/Copilot/Cursor)
# 🤖 AI Assistant Guidelines

This document provides context for AI coding assistants working on the ADRA project.

> **Primary AI Tool**: GitHub Copilot  
> **Note**: These guidelines apply to any AI assistant (Claude, Cursor, ChatGPT, etc.)

---

## 🎯 Project Context

You are working on **ADRA (Autonomous Database Reliability Agent)**, an enterprise-grade AI system that monitors SQL Server performance and autonomously proposes optimizations.

**Key Technologies:**
- **Backend**: C# / .NET 8 / Semantic Kernel / SignalR
- **Frontend**: React 18 / TypeScript / Vite / Tailwind CSS
- **Database**: SQL Server 2019+ / T-SQL
- **AI**: OpenAI GPT-4 Turbo / Azure OpenAI

---

## 📐 Coding Standards

### **C# (.NET 8)**

```csharp
// ✅ Use file-scoped namespaces
namespace Agent.Backend.Services;

// ✅ Use primary constructors (C# 12)
public class MonitorService(ILogger<MonitorService> logger, ISqlClient sqlClient)
{
    // ✅ Use expression-bodied members
    public bool IsHealthy => _lastCheck > DateTime.UtcNow.AddMinutes(-5);

    // ✅ Async methods return Task, not void
    public async Task<QueryStats> GetStatsAsync(CancellationToken ct)
    {
        // ✅ Use guard clauses
        ArgumentNullException.ThrowIfNull(ct);

        // ✅ Use nullable reference types
        var result = await sqlClient.QueryAsync<QueryStats?>(sql, ct);
        return result ?? throw new InvalidOperationException("No data returned");
    }
}
```


### **React (TypeScript)**

```typescript
// ✅ Use arrow functions for components
export const AgentThoughtStream: React.FC = () => {
  // ✅ Use hooks at the top
  const [thoughts, setThoughts] = useState<Thought[]>([]);
  const connection = useSignalRConnection();

  // ✅ Use useEffect for side effects
  useEffect(() => {
    connection?.on('ThoughtReceived', (thought: Thought) => {
      setThoughts(prev => [...prev, thought]);
    });
    return () => connection?.off('ThoughtReceived');
  }, [connection]);

  // ✅ Early return for loading states
  if (!connection) return <Spinner />;

  // ✅ Use semantic HTML
  return (
    <section className="flex flex-col gap-4">
      {thoughts.map(t => <ThoughtCard key={t.id} thought={t} />)}
    </section>
  );
};
```



### **T-SQL**

```sql
-- ✅ Use explicit column lists (never SELECT *)
SELECT 
    qs.query_id,
    qs.total_cpu_time,
    qs.total_logical_reads
FROM sys.dm_exec_query_stats qs;

-- ✅ Use parameterized queries (prevent SQL injection)
EXEC sp_executesql 
    N'SELECT * FROM Orders WHERE CustomerId = @id',
    N'@id INT',
    @id = @CustomerId;

-- ✅ Include execution plan hints only when necessary
CREATE NONCLUSTERED INDEX IX_Orders_CustomerId
ON dbo.Orders(CustomerId)
WITH (ONLINE = ON, MAXDOP = 4);
```




---

## 🚫 What NOT to Do

### **Anti-Patterns to Avoid**

❌ **No God Objects**

```csharp
// BAD: One class doing everything
public class DatabaseManager
{
    public void Monitor() { }
    public void Optimize() { }
    public void Backup() { }
    public void SendEmail() { }  // Too many responsibilities!
}
```

✅ **Use Dependency Injection**

```csharp
// GOOD: Single responsibility
public class MonitorService(IDatabaseClient db, ILogger logger)
{
    public async Task<HealthStatus> CheckHealthAsync() { ... }
}
```

❌ **No Magic Strings**

```csharp
// BAD
if (role == "admin") { }
```

✅ **Use Constants**

```csharp
// GOOD
public static class Roles
{
    public const string Admin = "admin";
    public const string DBA = "dba";
}
if (role == Roles.Admin) { }
```

❌ **No Inline SQL in C#**

```csharp
// BAD
var sql = "SELECT * FROM Users WHERE Id = " + userId;  // SQL Injection!
```

✅ **Use Parameterized Queries**

```csharp
// GOOD
var sql = "SELECT * FROM Users WHERE Id = @userId";
var result = await db.QueryAsync(sql, new { userId });
```


---

## 🔧 Development Workflow

### **1. Before Writing Code**
- Check `architecture.md` for design patterns
- Check `api_spec.md` for API contracts
- Check `data_model.md` for database schema

### **2. When Adding Features**

```bash
# Create feature branch
git checkout -b feature/agent-rollback-logic

# Make changes
# Run tests
dotnet test

# Commit with conventional commits
git commit -m "feat(agents): add auto-rollback on performance regression"
```



### **3. When Debugging**
- Check SignalR logs in browser DevTools (Network → WS)
- Check .NET logs: `dotnet run --verbosity detailed`
- Check SQL Server Profiler for actual TSQL executed

---

## 🧪 Testing Expectations

### **Unit Tests (Required)**

```csharp
// Test agent behavior
[Fact]
public async Task DBAAgent_ShouldGenerateIndex_WhenTableScanDetected()
{
    // Arrange
    var mockPlugin = new Mock<IDatabaseMonitorPlugin>();
    mockPlugin.Setup(p => p.GetTopExpensiveQueriesAsync())
        .ReturnsAsync("[Table Scan on Orders]");

    // Act
    var kernel = BuildKernel(mockPlugin.Object);
    var result = await kernel.InvokeAsync("DBA", "Analyze slow queries");

    // Assert
    Assert.Contains("CREATE INDEX", result);
}
```




### **Integration Tests**

```csharp
// Test end-to-end flow
[Fact]
public async Task System_ShouldRollback_WhenPerformanceRegresses()
{
    // Arrange
    var testDb = await CreateTestDatabaseAsync();
    await SeedSlowQueryAsync(testDb);

    // Act
    await orchestrator.RunCycleAsync();
    var proposal = await GetLatestProposalAsync();
    await gatekeeperService.ExecuteAsync(proposal.Id);
    await Task.Delay(TimeSpan.FromMinutes(5));  // Wait for metrics

    // Assert
    var metrics = await GetMetricsAsync(proposal.Id);
    Assert.True(metrics.PerformanceImproved || metrics.RolledBack);
}
```


---

## 📝 Commit Message Format

Use **Conventional Commits**:

```
<type>(<scope>): <subject>

<body>

<footer>
```

**Types:**
- `feat`: New feature
- `fix`: Bug fix
- `docs`: Documentation only
- `refactor`: Code restructuring (no behavior change)
- `test`: Adding tests
- `chore`: Build/config changes

**Examples:**

```
feat(agents): add Safety Agent with guardrails

- Implements validation for DROP/TRUNCATE operations
- Adds risk level classification (LOW/MEDIUM/HIGH)
- Integrates with Agent Group Chat

Closes #42
```

```
fix(signalr): prevent memory leak in ThoughtStream hub

The hub was not disposing connections properly, causing
memory to grow over time.

Fixes #58
```

---

## 🎨 UI/UX Guidelines

### **Design Principles**
1. **Terminal Aesthetic**: Use monospace fonts, dark theme
2. **Real-Time Feedback**: Show agent thoughts as they happen
3. **Clear CTAs**: Approval buttons must be prominent
4. **Dangerous Actions**: Use red for destructive operations

### **Component Library**

```typescript
// Use shadcn/ui components
import { Button } from "@/components/ui/button";
import { Alert } from "@/components/ui/alert";

<Button variant="destructive" size="lg">
  Reject Proposal
</Button>
```


### **Accessibility**
- Use semantic HTML (`<main>`, `<nav>`, `<article>`)
- Include ARIA labels for screen readers
- Keyboard navigation support (Tab, Enter, Esc)

---

## 🔐 Security Checklist

Before merging any code:

- [ ] All SQL queries are parameterized
- [ ] API endpoints require authentication
- [ ] Sensitive data (API keys) in user secrets, not code
- [ ] CORS configured correctly (not `AllowAnyOrigin` in prod)
- [ ] Input validation on all user-facing fields
- [ ] Audit logging for all TSQL executions

---

## 🚀 Performance Targets

- **Agent Response Time**: < 5 seconds (P95)
- **SignalR Latency**: < 100ms
- **DMV Query Time**: < 500ms
- **Frontend Bundle Size**: < 500KB (gzipped)

---

## 📚 Key Files Reference

| File | Purpose |
|------|---------|
| `architecture.md` | System design, data flow diagrams |
| `api_spec.md` | REST + SignalR API contracts |
| `data_model.md` | SQL schema, ERD |
| `AGENTS.md` | Agent prompts and behavior |
| `MEMORY.md` | Agent memory/context management |
| `Plan.md` | Feature roadmap |

---

## 🤝 When in Doubt

1. **Ask the user** if requirements are unclear
2. **Check existing code** for patterns
3. **Refer to Microsoft Docs** for .NET/SQL Server
4. **Follow SOLID principles** (Single Responsibility, Open/Closed, etc.)

---

## 💡 Code Review Focus Areas

When reviewing AI-generated code:

1. **Security**: SQL injection, XSS, CSRF
2. **Performance**: N+1 queries, memory leaks
3. **Testability**: Can this be unit tested?
4. **Readability**: Will another dev understand this in 6 months?
5. **Error Handling**: Are exceptions caught and logged?

---

**Remember**: This is a senior-level project. Write code that you'd be proud to show in an interview! 🚀









