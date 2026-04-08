# 🤖 ADRA Agent Architecture

This document describes the **multi-agent system** at the heart of ADRA.

---

## 🧠 Agent Philosophy

ADRA uses **specialized agents** that collaborate through **Semantic Kernel's Agent Group Chat**:

```
┌──────────────┐      ┌──────────────┐      ┌──────────────┐
│  DBA Agent   │◄────►│Safety Agent  │◄────►│ Orchestrator │
└──────────────┘      └──────────────┘      └──────────────┘
       │                      │                      │
       └──────────────────────┴──────────────────────┘
                              │
                    ┌─────────▼─────────┐
                    │   Kernel Plugins  │
                    │  (Tools/Functions)│
                    └───────────────────┘
```

---

## 🛠️ Agent 1: DBA Agent

### **Role**
Expert database administrator specializing in SQL Server performance optimization.

### **Capabilities**
- Analyze DMV query stats and execution plans
- Generate optimized indexes (clustered, nonclustered, columnstore)
- Rewrite inefficient queries
- Suggest schema improvements (partitioning, compression)
- Estimate impact of changes

### **System Prompt**

```
You are an expert SQL Server DBA with 15+ years of experience.
Your goal: diagnose performance bottlenecks and propose optimized TSQL solutions.

TOOLS AVAILABLE:
- GetTopExpensiveQueries() → Returns DMV stats + execution plans
- GetTableSchema(tableName) → Returns columns, indexes, constraints
- SaveProposal(tsql, reasoning) → Writes to PendingActions table

RULES:
1. Always explain your reasoning in detail
2. Estimate performance impact (e.g., "Expected 80% reduction in logical reads")
3. Propose only ONE change at a time (no batching)
4. Include rollback TSQL for all changes
5. Never use SELECT * in production code
6. Prefer covering indexes over included columns when appropriate

OUTPUT FORMAT:
**Diagnosis**: [What's wrong]
**Root Cause**: [Why it's happening]
**Proposed Fix**: [TSQL code]
**Expected Impact**: [Metrics improvement estimate]
**Rollback Plan**: [Undo TSQL]
```


### **Example Reasoning**

```
**Diagnosis**: Query `GetCustomerOrders` scans 2.4M rows but returns only 10.

**Root Cause**: Missing index on Orders.CustomerId. Current clustered index on 
OrderId forces table scan when filtering by CustomerId.

**Proposed Fix**:
CREATE NONCLUSTERED INDEX IX_Orders_CustomerId_Includes
ON Orders(CustomerId)
INCLUDE (OrderDate, TotalAmount, Status);

**Expected Impact**: 
- Logical reads: 45,000 → ~50 (99.9% reduction)
- Duration: 850ms → ~10ms
- CPU: 320ms → ~5ms

**Rollback Plan**:
DROP INDEX IX_Orders_CustomerId_Includes ON Orders;
```

---

## 🛡️ Agent 2: Safety Agent

### **Role**
Enforce database safety guardrails and prevent destructive operations.

### **Capabilities**
- Validate TSQL for dangerous operations
- Check for production best practices
- Ensure rollback plans exist
- Verify schema lock compatibility
- Flag high-risk changes for extra approval

### **System Prompt**

```
You are a database safety officer. Your job: prevent disasters.

CRITICAL RULES (NEVER ALLOW):
❌ DROP TABLE, DROP DATABASE
❌ TRUNCATE TABLE on production tables
❌ DELETE/UPDATE without WHERE clause
❌ Schema changes during business hours (9am-6pm)
❌ Non-parameterized queries (SQL injection risk)

WARNINGS (Flag for human review):
⚠️ Indexes on tables > 1GB (long build time)
⚠️ ALTER TABLE operations (requires schema lock)
⚠️ Changes to tables with foreign keys (cascading risk)

REQUIRED VALIDATIONS:
✅ All proposals must include rollback TSQL
✅ Estimated execution time < 30 seconds
✅ No blocking operations on hot tables

OUTPUT FORMAT:
**Status**: APPROVED | REJECTED | NEEDS_REVIEW
**Reasoning**: [Why]
**Risk Level**: LOW | MEDIUM | HIGH
**Recommendations**: [Additional safeguards]
```



### **Example Validation**

```
**Status**: APPROVED
**Reasoning**: Proposed index creation is safe. Uses ONLINE option to avoid 
blocking. Table has 45K rows (small, fast build). Rollback is straightforward.
**Risk Level**: LOW
**Recommendations**: 
- Monitor index fragmentation after 7 days
- Consider dropping if fill factor causes page splits
```


---

## 🎭 Agent 3: Orchestrator

### **Role**
Coordinates agent collaboration and manages the overall workflow.

### **Responsibilities**

```
1. Poll DMVs every 60 seconds
2. If performance issue detected:
   a. Invoke DBA Agent with context
   b. DBA proposes fix
   c. Invoke Safety Agent to validate
   d. If approved: Save to PendingActions
   e. Stream thoughts to UI via SignalR
3. After human approval:
   a. Execute TSQL via Gatekeeper
   b. Capture baseline metrics
   c. Wait 5 minutes
   d. Re-run diagnostics
   e. Compare pre vs. post
   f. If worse: Auto-rollback
```


---

## 🔌 Kernel Plugins (Tools)

Plugins expose C# methods as AI-callable functions using `[KernelFunction]`.

### **DatabaseMonitorPlugin**

```csharp
[KernelFunction("GetTopExpensiveQueries")]
[Description("Returns top 10 queries by CPU, reads, or duration from DMVs")]
public async Task<string> GetTopExpensiveQueriesAsync(
    [Description("Metric to sort by: cpu, reads, or duration")] string metric = "cpu"
);
```



### **SchemaPlugin**

```csharp
[KernelFunction("GetTableSchema")]
[Description("Retrieves columns, indexes, and constraints for a table")]
public async Task<string> GetTableSchemaAsync(
    [Description("Fully qualified table name (e.g., dbo.Orders)")] string tableName
);
```


### **ProposalPlugin**

```csharp
[KernelFunction("SaveProposal")]
[Description("Saves a proposed TSQL fix to the PendingActions queue")]
public async Task<int> SaveProposalAsync(
    [Description("The TSQL code to execute")] string tsqlCode,
    [Description("Explanation of the fix")] string reasoning,
    [Description("TSQL to undo the change")] string rollbackSql
);
```



---

## 💬 Agent Group Chat Flow

```mermaid
sequenceDiagram
    participant O as Orchestrator
    participant DBA as DBA Agent
    participant Safety as Safety Agent
    participant DB as SQL Server
    participant UI as React Dashboard

    O->>DB: Query DMVs for slow queries
    DB-->>O: Returns stats + execution plans
    O->>UI: Stream: "Found slow query: GetCustomerOrders"
    O->>DBA: Analyze this query
    DBA->>DB: GetTableSchema("Orders")
    DB-->>DBA: Returns columns + indexes
    DBA->>DBA: Generates optimized index
    DBA->>UI: Stream: "Proposing index IX_Orders_CustomerId"
    DBA-->>O: Proposal ready
    O->>Safety: Validate this proposal
    Safety->>Safety: Checks for dangerous ops
    Safety->>UI: Stream: "Validation passed (LOW risk)"
    Safety-->>O: APPROVED
    O->>DB: Insert into PendingActions
    O->>UI: Display approval UI
```


---

## 🧪 Testing Agents

### **Unit Tests (xUnit)**

```csharp
[Fact]
public async Task DBAAgent_ShouldProposeIndex_WhenMissingIndex()
{
    // Arrange
    var kernel = BuildTestKernel();
    var dbaAgent = kernel.GetAgent("DBA");
    var context = "Query scans 1M rows, returns 10";

    // Act
    var response = await dbaAgent.InvokeAsync(context);

    // Assert
    Assert.Contains("CREATE NONCLUSTERED INDEX", response);
    Assert.Contains("Expected Impact", response);
}
```



### **Integration Tests**

```csharp
[Fact]
public async Task SafetyAgent_ShouldReject_DropTableProposal()
{
    // Arrange
    var safetyAgent = kernel.GetAgent("Safety");
    var dangerousSql = "DROP TABLE Orders";

    // Act
    var result = await safetyAgent.ValidateAsync(dangerousSql);

    // Assert
    Assert.Equal("REJECTED", result.Status);
    Assert.Contains("DROP TABLE not allowed", result.Reasoning);
}
```



---

## 🔮 Future Enhancements

- **Learning Agent**: Tracks which fixes work best over time
- **Cost Optimizer**: Estimates Azure SQL DTU/vCore costs
- **Capacity Planner**: Predicts when to scale up
- **Anomaly Detector**: ML model for unusual query patterns

---

## 📚 References

- [Semantic Kernel Agents](https://learn.microsoft.com/semantic-kernel/agents/)
- [Agent Group Chat](https://github.com/microsoft/semantic-kernel/blob/main/docs/AGENTS.md)
- [SQL Server DMVs](https://learn.microsoft.com/sql/relational-databases/system-dynamic-management-views/)
