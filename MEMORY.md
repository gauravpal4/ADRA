# ?? ADRA Agent Memory & Context Management

**Version**: 1.0  
**Last Updated**: 2024  
**Status**: Design Document

---

## ?? Table of Contents

1. [Memory Architecture](#memory-architecture)
2. [Context Window Management](#context-window-management)
3. [Agent State Persistence](#agent-state-persistence)
4. [Knowledge Base](#knowledge-base)
5. [Conversation History](#conversation-history)
6. [Performance Optimization](#performance-optimization)

---

## ?? Memory Architecture

ADRA agents maintain three types of memory:

```
???????????????????????????????????????????????????????????
?                   AGENT MEMORY LAYERS                   ?
???????????????????????????????????????????????????????????
?                                                         ?
?  ???????????????????????????????????????????????????   ?
?  ?  1. SHORT-TERM MEMORY (In-Process)             ?   ?
?  ?  - Current conversation context                ?   ?
?  ?  - DMV query results (last 5 minutes)          ?   ?
?  ?  - Active proposal being discussed             ?   ?
?  ?  Duration: Session lifetime (~60 minutes)      ?   ?
?  ???????????????????????????????????????????????????   ?
?                                                         ?
?  ???????????????????????????????????????????????????   ?
?  ?  2. WORKING MEMORY (Redis Cache)               ?   ?
?  ?  - Table schemas (1 hour TTL)                  ?   ?
?  ?  - Recent query patterns                       ?   ?
?  ?  - Proposal draft state                        ?   ?
?  ?  Duration: 1-24 hours                          ?   ?
?  ???????????????????????????????????????????????????   ?
?                                                         ?
?  ???????????????????????????????????????????????????   ?
?  ?  3. LONG-TERM MEMORY (SQL Server)              ?   ?
?  ?  - Historical proposals                        ?   ?
?  ?  - Agent thoughts (AgentThoughts table)        ?   ?
?  ?  - Performance trends                          ?   ?
?  ?  Duration: Permanent (6-12 months retention)   ?   ?
?  ???????????????????????????????????????????????????   ?
?                                                         ?
???????????????????????????????????????????????????????????
```

---

## ?? Context Window Management

### **Problem: LLM Token Limits**

- GPT-4 Turbo: 128K token limit
- Average proposal analysis: ~5K tokens
- Execution plan XML: ~10K tokens
- Agent conversation: ~2K tokens per exchange

**Strategy**: Keep context under 30K tokens to leave room for responses.

### **Context Prioritization**

```csharp
public class ContextManager
{
    private const int MAX_CONTEXT_TOKENS = 30000;

    public async Task<string> BuildContextAsync(string queryText, int proposalId)
    {
        var contextBuilder = new StringBuilder();
        int estimatedTokens = 0;

        // 1. CRITICAL: Current query (always included)
        var queryContext = $"Query Text:\n{queryText}\n\n";
        contextBuilder.Append(queryContext);
        estimatedTokens += EstimateTokens(queryContext);

        // 2. HIGH PRIORITY: Execution plan
        if (estimatedTokens < MAX_CONTEXT_TOKENS - 10000)
        {
            var plan = await GetExecutionPlanAsync(queryText);
            var planSummary = SummarizeExecutionPlan(plan); // Reduce XML size
            contextBuilder.Append($"Execution Plan Summary:\n{planSummary}\n\n");
            estimatedTokens += EstimateTokens(planSummary);
        }

        // 3. MEDIUM PRIORITY: Table schema
        if (estimatedTokens < MAX_CONTEXT_TOKENS - 5000)
        {
            var tables = ExtractTableNames(queryText);
            foreach (var table in tables.Take(3)) // Max 3 tables
            {
                var schema = await _schemaCache.GetOrCreateAsync(table);
                contextBuilder.Append($"Schema for {table}:\n{schema}\n\n");
                estimatedTokens += EstimateTokens(schema);
            }
        }

        // 4. LOW PRIORITY: Similar past proposals
        if (estimatedTokens < MAX_CONTEXT_TOKENS - 2000)
        {
            var similarProposals = await GetSimilarProposalsAsync(queryText, limit: 2);
            contextBuilder.Append($"Similar past optimizations:\n{similarProposals}\n\n");
        }

        return contextBuilder.ToString();
    }

    private int EstimateTokens(string text)
    {
        // Rough estimate: 1 token ? 4 characters
        return text.Length / 4;
    }

    private string SummarizeExecutionPlan(XmlDocument plan)
    {
        // Extract key elements: table scans, index seeks, expensive operators
        var summary = new StringBuilder();

        var tableScans = plan.SelectNodes("//RelOp[@PhysicalOp='Table Scan']");
        if (tableScans.Count > 0)
            summary.AppendLine($"?? {tableScans.Count} table scan(s) detected");

        var indexScans = plan.SelectNodes("//RelOp[@PhysicalOp='Index Scan']");
        if (indexScans.Count > 0)
            summary.AppendLine($"?? {indexScans.Count} index scan(s) detected");

        var sorts = plan.SelectNodes("//RelOp[@PhysicalOp='Sort']");
        if (sorts.Count > 0)
            summary.AppendLine($"?? {sorts.Count} sort operation(s) (may need index)");

        return summary.ToString();
    }
}
```

---

## ?? Agent State Persistence

### **Conversation State Schema**

```json
{
  "sessionId": "session_abc123",
  "agentName": "DBA",
  "conversationHistory": [
    {
      "role": "user",
      "content": "Found slow query: SELECT * FROM Orders WHERE CustomerId = @id",
      "timestamp": "2024-01-15T14:23:00Z"
    },
    {
      "role": "assistant",
      "content": "Analyzing execution plan...",
      "timestamp": "2024-01-15T14:23:02Z",
      "metadata": {
        "thoughtType": "observation",
        "proposalId": null
      }
    },
    {
      "role": "assistant",
      "content": "Detected table scan on Orders. Missing index on CustomerId.",
      "timestamp": "2024-01-15T14:23:05Z",
      "metadata": {
        "thoughtType": "thought",
        "proposalId": null
      }
    },
    {
      "role": "assistant",
      "content": "Proposing nonclustered index IX_Orders_CustomerId",
      "timestamp": "2024-01-15T14:23:07Z",
      "metadata": {
        "thoughtType": "action",
        "proposalId": 42
      }
    }
  ],
  "currentProposalId": 42,
  "contextSnapshot": {
    "tablesAnalyzed": ["dbo.Orders"],
    "indexesConsidered": ["IX_Orders_CustomerId"],
    "metricsBaseline": {
      "cpuTime": 320,
      "logicalReads": 45000,
      "duration": 850
    }
  },
  "createdAt": "2024-01-15T14:23:00Z",
  "expiresAt": "2024-01-15T15:23:00Z"
}
```

### **Persistence Strategy**

```csharp
public interface IAgentMemoryStore
{
    Task SaveConversationAsync(string sessionId, AgentConversation conversation);
    Task<AgentConversation?> GetConversationAsync(string sessionId);
    Task AppendMessageAsync(string sessionId, Message message);
    Task ClearSessionAsync(string sessionId);
}

public class RedisAgentMemoryStore : IAgentMemoryStore
{
    private readonly IConnectionMultiplexer _redis;
    private readonly TimeSpan _sessionTtl = TimeSpan.FromHours(1);

    public async Task SaveConversationAsync(string sessionId, AgentConversation conversation)
    {
        var db = _redis.GetDatabase();
        var key = $"agent:session:{sessionId}";
        var json = JsonSerializer.Serialize(conversation);

        await db.StringSetAsync(key, json, _sessionTtl);
    }

    public async Task AppendMessageAsync(string sessionId, Message message)
    {
        var conversation = await GetConversationAsync(sessionId);
        if (conversation == null)
        {
            conversation = new AgentConversation { SessionId = sessionId };
        }

        conversation.ConversationHistory.Add(message);
        conversation.UpdatedAt = DateTime.UtcNow;

        await SaveConversationAsync(sessionId, conversation);
    }
}
```

---

## ?? Knowledge Base

### **Static Knowledge (Embedded in Prompts)**

The DBA Agent has built-in knowledge about:

1. **SQL Server Internals**
   - DMV queries
   - Execution plan operators
   - Index types (clustered, nonclustered, columnstore)
   - Statistics and cardinality estimation

2. **Best Practices**
   - Covering indexes vs. included columns
   - When to use filtered indexes
   - Partition strategies for large tables
   - Avoiding parameter sniffing

3. **Anti-Patterns**
   - SELECT *
   - Implicit conversions
   - Missing WHERE clauses
   - Non-SARGable predicates

**Example Knowledge Injection:**

```csharp
var dbaAgentInstructions = @"
You are an expert SQL Server DBA with deep knowledge of:

INDEX STRATEGIES:
- Clustered indexes: One per table, defines physical order
- Nonclustered indexes: Up to 999 per table, separate structure
- Covering indexes: Include all columns in SELECT/WHERE to avoid key lookups
- Filtered indexes: Use WHERE clause to index subset of rows
- Columnstore indexes: For analytical queries (GROUP BY, aggregations)

EXECUTION PLAN OPERATORS:
- Table Scan: ?? BAD - Reading entire table
- Index Scan: ?? MODERATE - Reading entire index
- Index Seek: ? GOOD - Using index to find specific rows
- Key Lookup: ?? EXPENSIVE - Going back to clustered index for missing columns
- Hash Match: ?? EXPENSIVE - Usually indicates missing index on JOIN

OPTIMIZATION PATTERNS:
- If you see 'Table Scan' ? Propose clustered or nonclustered index
- If you see 'Key Lookup' ? Add INCLUDE columns to index
- If you see 'Sort' operator ? Add index on ORDER BY columns
- If you see 'Hash Match (Inner Join)' ? Add index on JOIN columns
";
```

---

## ??? Conversation History

### **Retention Policy**

| Memory Type | Retention | Storage | Purpose |
|-------------|-----------|---------|---------|
| **Active Session** | 60 minutes | Redis | Current conversation |
| **Agent Thoughts** | 30 days | SQL (`AgentThoughts`) | Debugging, audit |
| **Proposals** | 6 months | SQL (`PendingActions`) | Historical analysis |
| **Metrics** | 90 days | SQL (`PerformanceMetrics`) | Trend analysis |

### **Conversation Retrieval**

```csharp
public async Task<string> GetRelevantHistoryAsync(int proposalId)
{
    // Get last 5 thoughts related to this proposal
    var thoughts = await _db.QueryAsync<AgentThought>(@"
        SELECT TOP 5 
            AgentName, 
            ThoughtType, 
            Content, 
            Timestamp
        FROM AgentThoughts
        WHERE ProposalId = @proposalId
        ORDER BY Timestamp DESC
    ", new { proposalId });

    var history = new StringBuilder();
    history.AppendLine("## Previous Analysis:");

    foreach (var thought in thoughts.Reverse())
    {
        history.AppendLine($"[{thought.Timestamp:HH:mm:ss}] {thought.AgentName}: {thought.Content}");
    }

    return history.ToString();
}
```

---

## ? Performance Optimization

### **Caching Strategy**

```csharp
public class SchemaCache
{
    private readonly IMemoryCache _cache;
    private readonly ISqlClient _db;

    public async Task<TableSchema> GetOrCreateAsync(string tableName)
    {
        var cacheKey = $"schema:{tableName}";

        if (_cache.TryGetValue(cacheKey, out TableSchema? schema))
        {
            return schema!;
        }

        // Cache miss - query database
        schema = await _db.QuerySingleAsync<TableSchema>(
            "EXEC sp_GetTableSchema @tableName",
            new { tableName }
        );

        // Cache for 1 hour
        _cache.Set(cacheKey, schema, TimeSpan.FromHours(1));

        return schema;
    }
}
```

### **Context Compression**

For large execution plans, use summarization:

```csharp
public class ExecutionPlanCompressor
{
    public string Compress(XmlDocument plan)
    {
        // Extract only critical information
        var summary = new
        {
            TotalCost = plan.SelectSingleNode("//StmtSimple/@StatementSubTreeCost")?.Value,
            ExpensiveOperators = plan.SelectNodes("//RelOp[@EstimatedTotalSubtreeCost > 10]")
                .Cast<XmlNode>()
                .Select(n => new {
                    Operator = n.Attributes["PhysicalOp"]?.Value,
                    Cost = n.Attributes["EstimatedTotalSubtreeCost"]?.Value
                })
                .ToList(),
            MissingIndexes = plan.SelectNodes("//MissingIndexGroup")
                .Cast<XmlNode>()
                .Select(n => n.InnerText)
                .ToList()
        };

        return JsonSerializer.Serialize(summary, new JsonSerializerOptions 
        { 
            WriteIndented = true 
        });
    }
}
```

---

## ?? Future Enhancements

### **1. Vector Embeddings for Semantic Search**

Store proposal embeddings to find similar past optimizations:

```csharp
// Generate embedding for new query
var embedding = await _openAI.CreateEmbeddingAsync(queryText);

// Find similar proposals using cosine similarity
var similarProposals = await _vectorDb.SearchAsync(embedding, topK: 3);

// Include in context: "Similar issues we've solved before..."
```

### **2. Learning Agent (Reinforcement Learning)**

Track which optimizations work best:

```sql
CREATE TABLE OptimizationFeedback (
    ProposalId INT PRIMARY KEY,
    PerformanceImprovement DECIMAL(5,2), -- Percentage
    WasRolledBack BIT,
    UserRating INT, -- 1-5 stars
    FeedbackNotes NVARCHAR(1000)
);

-- Query for best-performing index patterns
SELECT 
    IndexType,
    AVG(PerformanceImprovement) AS AvgImprovement,
    COUNT(*) AS TimesUsed
FROM OptimizationFeedback
WHERE WasRolledBack = 0
GROUP BY IndexType
ORDER BY AvgImprovement DESC;
```

### **3. Multi-Database Memory Sharing**

Learn from optimizations across all monitored databases:

```
????????????????     ????????????????     ????????????????
?  Database A  ?     ?  Database B  ?     ?  Database C  ?
????????????????     ????????????????     ????????????????
       ?                    ?                    ?
       ???????????????????????????????????????????
                            ?
                  ??????????????????????
                  ?  Global Knowledge  ?
                  ?  Base (Shared)     ?
                  ??????????????????????
```

---

## ?? Memory Usage Monitoring

```csharp
public class MemoryMetrics
{
    public long ShortTermMemoryBytes { get; set; } // In-process
    public long WorkingMemoryCacheHitRate { get; set; } // Redis
    public long LongTermMemoryTableSizeMB { get; set; } // SQL
    public int ActiveSessions { get; set; }
    public int TotalProposalsStored { get; set; }
}

// Expose via /api/metrics/memory
[HttpGet("memory")]
public async Task<MemoryMetrics> GetMemoryMetrics()
{
    return new MemoryMetrics
    {
        ShortTermMemoryBytes = GC.GetTotalMemory(forceFullCollection: false),
        WorkingMemoryCacheHitRate = await _redis.GetCacheHitRateAsync(),
        LongTermMemoryTableSizeMB = await GetTableSizeAsync("PendingActions"),
        ActiveSessions = await _sessionManager.GetActiveCountAsync(),
        TotalProposalsStored = await _db.QuerySingleAsync<int>("SELECT COUNT(*) FROM PendingActions")
    };
}
```

---

## ?? Best Practices

1. **Always expire cached data** - Stale schemas can lead to bad recommendations
2. **Compress execution plans** - Raw XML can exceed token limits
3. **Prioritize recent context** - Older thoughts are less relevant
4. **Use semantic search** - Find similar proposals via embeddings
5. **Monitor memory usage** - Prevent Redis/SQL bloat

---

**Document Owner**: Gaurav Pal  
**Last Reviewed**: 2024  
**Next Review**: Q2 2024
