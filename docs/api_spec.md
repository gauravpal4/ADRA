# ?? ADRA API Specification

**Version**: 1.0  
**Last Updated**: 2024  
**Base URL**: `http://localhost:5000/api` (Development)  
**Base URL**: `https://adra.azurewebsites.net/api` (Production)

---

## ?? Table of Contents

1. [REST API Endpoints](#rest-api-endpoints)
2. [SignalR Hub Events](#signalr-hub-events)
3. [Authentication](#authentication)
4. [Error Handling](#error-handling)
5. [Rate Limiting](#rate-limiting)

---

## ?? REST API Endpoints

### **Authentication**

All endpoints require an `Authorization` header with a JWT token (except health check).

```http
Authorization: Bearer <JWT_TOKEN>
```

---

### **1. Proposals API**

#### **GET /api/proposals**

Get all pending proposals.

**Query Parameters:**
| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `status` | string | No | Filter by status: `pending`, `approved`, `executed`, `rejected` |
| `riskLevel` | string | No | Filter by risk: `LOW`, `MEDIUM`, `HIGH` |
| `limit` | int | No | Max results (default: 50) |

**Response:**
```json
{
  "proposals": [
    {
      "id": 42,
      "tsqlCode": "CREATE NONCLUSTERED INDEX IX_Orders_CustomerId ON Orders(CustomerId)",
      "reasoning": "Missing index detected. Query scans 2.4M rows.",
      "rollbackSql": "DROP INDEX IX_Orders_CustomerId ON Orders",
      "riskLevel": "LOW",
      "estimatedImpact": "Duration: 850ms ? 10ms (98.8% faster)",
      "status": "pending",
      "createdAt": "2024-01-15T14:23:10Z",
      "createdBy": "DBAAgent"
    }
  ],
  "total": 1,
  "page": 1,
  "pageSize": 50
}
```

**Status Codes:**
- `200 OK` - Success
- `401 Unauthorized` - Missing/invalid token
- `403 Forbidden` - Insufficient permissions

---

#### **GET /api/proposals/{id}**

Get a specific proposal by ID.

**Path Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `id` | int | Proposal ID |

**Response:**
```json
{
  "id": 42,
  "tsqlCode": "CREATE NONCLUSTERED INDEX IX_Orders_CustomerId ON Orders(CustomerId)",
  "reasoning": "Missing index detected on Orders.CustomerId...",
  "rollbackSql": "DROP INDEX IX_Orders_CustomerId ON Orders",
  "riskLevel": "LOW",
  "estimatedImpact": "Duration: 850ms ? 10ms (98.8% faster)",
  "status": "pending",
  "targetQuery": "SELECT * FROM Orders WHERE CustomerId = @id",
  "executionPlan": "<xml>...</xml>",
  "createdAt": "2024-01-15T14:23:10Z",
  "createdBy": "DBAAgent",
  "validatedBy": "SafetyAgent",
  "validatedAt": "2024-01-15T14:23:12Z"
}
```

**Status Codes:**
- `200 OK` - Success
- `404 Not Found` - Proposal not found
- `401 Unauthorized`

---

#### **POST /api/proposals/{id}/approve**

Approve a proposal (requires DBA role).

**Path Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `id` | int | Proposal ID |

**Request Body:**
```json
{
  "approverName": "john.doe@company.com",
  "comments": "Approved after reviewing execution plan"
}
```

**Response:**
```json
{
  "id": 42,
  "status": "approved",
  "approvedBy": "john.doe@company.com",
  "approvedAt": "2024-01-15T14:30:00Z",
  "message": "Proposal approved. Execution queued."
}
```

**Status Codes:**
- `200 OK` - Approval successful
- `400 Bad Request` - Proposal already approved/executed
- `403 Forbidden` - User lacks DBA role
- `404 Not Found`

---

#### **POST /api/proposals/{id}/reject**

Reject a proposal.

**Path Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `id` | int | Proposal ID |

**Request Body:**
```json
{
  "rejectorName": "john.doe@company.com",
  "reason": "Index already exists on this column"
}
```

**Response:**
```json
{
  "id": 42,
  "status": "rejected",
  "rejectedBy": "john.doe@company.com",
  "rejectedAt": "2024-01-15T14:30:00Z",
  "reason": "Index already exists on this column"
}
```

**Status Codes:**
- `200 OK` - Rejection successful
- `404 Not Found`

---

#### **POST /api/proposals/{id}/execute**

Execute an approved proposal (internal use - called by Gatekeeper Service).

**Path Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `id` | int | Proposal ID |

**Response:**
```json
{
  "id": 42,
  "status": "executed",
  "executedAt": "2024-01-15T14:35:00Z",
  "baselineMetrics": {
    "cpuTime": 320,
    "logicalReads": 45000,
    "duration": 850
  },
  "message": "Execution successful. Monitoring performance..."
}
```

**Status Codes:**
- `200 OK` - Execution started
- `400 Bad Request` - Proposal not approved
- `500 Internal Server Error` - Execution failed

---

### **2. Metrics API**

#### **GET /api/metrics/queries**

Get performance metrics for queries.

**Query Parameters:**
| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `startDate` | string (ISO 8601) | No | Filter start date |
| `endDate` | string (ISO 8601) | No | Filter end date |
| `limit` | int | No | Max results (default: 100) |

**Response:**
```json
{
  "queries": [
    {
      "queryId": "query_12345",
      "queryText": "SELECT * FROM Orders WHERE CustomerId = @id",
      "metrics": {
        "cpuTime": 320,
        "logicalReads": 45000,
        "duration": 850,
        "executionCount": 1250,
        "planHandle": "0x060006..."
      },
      "lastExecuted": "2024-01-15T14:23:00Z"
    }
  ]
}
```

---

#### **GET /api/metrics/proposals/{id}/comparison**

Get before/after metrics for a proposal.

**Path Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `id` | int | Proposal ID |

**Response:**
```json
{
  "proposalId": 42,
  "baseline": {
    "cpuTime": 320,
    "logicalReads": 45000,
    "duration": 850,
    "capturedAt": "2024-01-15T14:35:00Z"
  },
  "current": {
    "cpuTime": 5,
    "logicalReads": 50,
    "duration": 10,
    "capturedAt": "2024-01-15T14:40:00Z"
  },
  "improvement": {
    "cpuTimeReduction": "98.4%",
    "logicalReadsReduction": "99.9%",
    "durationReduction": "98.8%"
  },
  "status": "improved"
}
```

**Status Codes:**
- `200 OK` - Metrics available
- `404 Not Found` - Proposal not executed yet

---

### **3. Schema API**

#### **GET /api/schema/tables/{tableName}**

Get schema information for a table.

**Path Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `tableName` | string | Fully qualified table name (e.g., `dbo.Orders`) |

**Response:**
```json
{
  "tableName": "dbo.Orders",
  "columns": [
    {
      "name": "OrderId",
      "dataType": "int",
      "isNullable": false,
      "isPrimaryKey": true
    },
    {
      "name": "CustomerId",
      "dataType": "int",
      "isNullable": false,
      "isPrimaryKey": false
    }
  ],
  "indexes": [
    {
      "name": "PK_Orders",
      "type": "CLUSTERED",
      "columns": ["OrderId"],
      "isUnique": true
    }
  ],
  "rowCount": 2400000,
  "dataSizeMB": 1250.5
}
```

---

### **4. Health Check**

#### **GET /health**

Health check endpoint (no auth required).

**Response:**
```json
{
  "status": "Healthy",
  "checks": [
    {
      "name": "production-db",
      "status": "Healthy",
      "duration": "00:00:00.0234567"
    },
    {
      "name": "metadata-db",
      "status": "Healthy",
      "duration": "00:00:00.0123456"
    },
    {
      "name": "openai-api",
      "status": "Healthy",
      "duration": "00:00:00.5678901"
    }
  ],
  "totalDuration": "00:00:00.6036924"
}
```

**Status Codes:**
- `200 OK` - All checks passed
- `503 Service Unavailable` - One or more checks failed

---

## ?? SignalR Hub Events

### **Hub URL**

```
ws://localhost:5000/hubs/thoughtstream
```

### **Connection**

```typescript
import * as signalR from '@microsoft/signalr';

const connection = new signalR.HubConnectionBuilder()
  .withUrl('http://localhost:5000/hubs/thoughtstream', {
    accessTokenFactory: () => getJwtToken()
  })
  .withAutomaticReconnect()
  .build();

await connection.start();
```

---

### **Server ? Client Events**

#### **Event: `ThoughtReceived`**

Sent when an agent produces a thought, observation, or action.

**Payload:**
```typescript
interface AgentThought {
  id: string;
  timestamp: string; // ISO 8601
  agentName: "DBA" | "Safety" | "Orchestrator";
  type: "observation" | "thought" | "action" | "validation";
  content: string;
  metadata?: {
    proposalId?: number;
    queryId?: string;
  };
}
```

**Example:**
```json
{
  "id": "thought_1234",
  "timestamp": "2024-01-15T14:23:10Z",
  "agentName": "DBA",
  "type": "thought",
  "content": "Analyzing execution plan for query_12345. Detected table scan on Orders table.",
  "metadata": {
    "queryId": "query_12345"
  }
}
```

**Client Handler:**
```typescript
connection.on('ThoughtReceived', (thought: AgentThought) => {
  console.log(`[${thought.agentName}] ${thought.content}`);
  addThoughtToUI(thought);
});
```

---

#### **Event: `ProposalCreated`**

Sent when a new proposal is saved.

**Payload:**
```typescript
interface ProposalCreated {
  proposalId: number;
  tsqlCode: string;
  reasoning: string;
  riskLevel: "LOW" | "MEDIUM" | "HIGH";
  estimatedImpact: string;
  createdAt: string;
}
```

**Example:**
```json
{
  "proposalId": 42,
  "tsqlCode": "CREATE NONCLUSTERED INDEX IX_Orders_CustomerId...",
  "reasoning": "Missing index detected...",
  "riskLevel": "LOW",
  "estimatedImpact": "Duration: 850ms ? 10ms",
  "createdAt": "2024-01-15T14:23:10Z"
}
```

**Client Handler:**
```typescript
connection.on('ProposalCreated', (proposal: ProposalCreated) => {
  showNotification(`New proposal #${proposal.proposalId} ready for approval`);
  refreshProposalList();
});
```

---

#### **Event: `ProposalStatusChanged`**

Sent when a proposal's status changes (approved, rejected, executed, rolled back).

**Payload:**
```typescript
interface ProposalStatusChanged {
  proposalId: number;
  oldStatus: string;
  newStatus: "approved" | "rejected" | "executed" | "rolled_back";
  changedBy: string;
  changedAt: string;
  reason?: string;
}
```

**Example:**
```json
{
  "proposalId": 42,
  "oldStatus": "pending",
  "newStatus": "approved",
  "changedBy": "john.doe@company.com",
  "changedAt": "2024-01-15T14:30:00Z"
}
```

---

#### **Event: `MetricsUpdated`**

Sent when performance metrics are captured (before/after execution).

**Payload:**
```typescript
interface MetricsUpdated {
  proposalId: number;
  phase: "baseline" | "current";
  metrics: {
    cpuTime: number;
    logicalReads: number;
    duration: number;
  };
  capturedAt: string;
}
```

**Example:**
```json
{
  "proposalId": 42,
  "phase": "current",
  "metrics": {
    "cpuTime": 5,
    "logicalReads": 50,
    "duration": 10
  },
  "capturedAt": "2024-01-15T14:40:00Z"
}
```

---

#### **Event: `RollbackExecuted`**

Sent when a proposal is automatically rolled back.

**Payload:**
```typescript
interface RollbackExecuted {
  proposalId: number;
  reason: string;
  baselineMetrics: object;
  currentMetrics: object;
  executedAt: string;
}
```

**Example:**
```json
{
  "proposalId": 42,
  "reason": "Performance degraded by 15%. CPU time increased.",
  "baselineMetrics": { "cpuTime": 320, "duration": 850 },
  "currentMetrics": { "cpuTime": 420, "duration": 950 },
  "executedAt": "2024-01-15T14:45:00Z"
}
```

---

### **Client ? Server Methods**

#### **Method: `SubscribeToProposal`**

Subscribe to updates for a specific proposal.

**Invocation:**
```typescript
await connection.invoke('SubscribeToProposal', 42);
```

**Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `proposalId` | int | Proposal ID to subscribe to |

---

#### **Method: `UnsubscribeFromProposal`**

Unsubscribe from proposal updates.

**Invocation:**
```typescript
await connection.invoke('UnsubscribeFromProposal', 42);
```

---

## ?? Authentication

### **JWT Token Structure**

```json
{
  "sub": "john.doe@company.com",
  "name": "John Doe",
  "role": "DBA",
  "exp": 1705334400,
  "iss": "https://adra.azurewebsites.net",
  "aud": "adra-api"
}
```

### **Required Claims**

| Claim | Description | Values |
|-------|-------------|--------|
| `sub` | User identifier | Email address |
| `role` | User role | `DBA`, `Viewer`, `Admin` |

### **Role Permissions**

| Role | Permissions |
|------|-------------|
| **Viewer** | Read proposals, metrics, thoughts |
| **DBA** | Approve/reject proposals, view all data |
| **Admin** | All DBA permissions + manage users |

---

## ?? Error Handling

### **Standard Error Response**

```json
{
  "error": {
    "code": "PROPOSAL_NOT_FOUND",
    "message": "Proposal with ID 99 does not exist",
    "timestamp": "2024-01-15T14:30:00Z",
    "path": "/api/proposals/99",
    "requestId": "req_abc123"
  }
}
```

### **Error Codes**

| Code | HTTP Status | Description |
|------|-------------|-------------|
| `UNAUTHORIZED` | 401 | Missing or invalid token |
| `FORBIDDEN` | 403 | Insufficient permissions |
| `PROPOSAL_NOT_FOUND` | 404 | Proposal doesn't exist |
| `INVALID_STATUS_TRANSITION` | 400 | Can't approve already-executed proposal |
| `VALIDATION_ERROR` | 400 | Invalid request body |
| `EXECUTION_FAILED` | 500 | TSQL execution error |
| `OPENAI_API_ERROR` | 503 | AI service unavailable |

---

## ?? Rate Limiting

### **Limits**

| Endpoint | Limit | Window |
|----------|-------|--------|
| `GET /api/proposals` | 100 requests | 1 minute |
| `POST /api/proposals/{id}/approve` | 10 requests | 1 minute |
| `POST /api/proposals/{id}/execute` | 5 requests | 1 minute |
| SignalR connections | 500 concurrent | N/A |

### **Rate Limit Headers**

```http
X-RateLimit-Limit: 100
X-RateLimit-Remaining: 75
X-RateLimit-Reset: 1705334400
```

### **Rate Limit Exceeded Response**

```json
{
  "error": {
    "code": "RATE_LIMIT_EXCEEDED",
    "message": "Too many requests. Try again in 45 seconds.",
    "retryAfter": 45
  }
}
```

**Status Code:** `429 Too Many Requests`

---

## ?? API Versioning

**Current Version**: `v1`  
**URL Pattern**: `/api/v1/...`

Future versions will be accessible via:
- `/api/v2/proposals`
- Header-based: `Accept: application/vnd.adra.v2+json`

---

## ?? Example API Usage

### **Full Workflow Example**

```typescript
// 1. Get pending proposals
const response = await fetch('/api/proposals?status=pending', {
  headers: { 'Authorization': `Bearer ${token}` }
});
const { proposals } = await response.json();

// 2. Approve proposal
const approvalResponse = await fetch(`/api/proposals/${proposals[0].id}/approve`, {
  method: 'POST',
  headers: {
    'Authorization': `Bearer ${token}`,
    'Content-Type': 'application/json'
  },
  body: JSON.stringify({
    approverName: 'john.doe@company.com',
    comments: 'LGTM'
  })
});

// 3. Subscribe to real-time updates
connection.on('ProposalStatusChanged', (event) => {
  if (event.proposalId === proposals[0].id) {
    console.log(`Proposal status: ${event.newStatus}`);
  }
});

// 4. Wait for execution completion
connection.on('MetricsUpdated', async (event) => {
  if (event.phase === 'current') {
    const comparison = await fetch(`/api/metrics/proposals/${event.proposalId}/comparison`);
    const { improvement } = await comparison.json();
    console.log(`Performance improved: ${improvement.durationReduction}`);
  }
});
```

---

**Document Owner**: Gaurav Pal  
**Last Reviewed**: 2024  
**API Status**: Draft
