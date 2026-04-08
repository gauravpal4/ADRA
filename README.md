# 🤖 ADRA - Autonomous Database Reliability Agent
# 🤖 ADRA - Autonomous Database Reliability Agent

[![.NET 8](https://img.shields.io/badge/.NET-8.0-purple)](https://dotnet.microsoft.com/)
[![React](https://img.shields.io/badge/React-18.x-blue)](https://react.dev/)
[![Semantic Kernel](https://img.shields.io/badge/Semantic_Kernel-Latest-green)](https://github.com/microsoft/semantic-kernel)
[![SQL Server](https://img.shields.io/badge/SQL_Server-2019+-red)](https://www.microsoft.com/sql-server)

An **intelligent multi-agent system** that autonomously monitors SQL Server performance, diagnoses bottlenecks, proposes optimizations, and safely applies them with human oversight.

---

## 🎯 What is ADRA?

ADRA is **not a chatbot**—it's a **closed-loop, human-in-the-loop AI system** that:

- 🔍 **Monitors** SQL Server continuously using DMV queries
- 🧠 **Analyzes** performance bottlenecks with AI agents
- 💡 **Proposes** optimized indexes, query rewrites, and TSQL fixes
- ✅ **Requires** human approval before execution
- 🔄 **Verifies** if fixes improved performance
- ↩️ **Rolls back** changes automatically if performance regresses

---

## 🏗️ Architecture

**System Overview:**

```
┌─────────────────────────────────────────────────────────────┐
│                      React Dashboard                        │
│  (Real-time thought stream, approval UI, metrics)           │
└───────────────────┬─────────────────────────────────────────┘
					│ SignalR WebSocket
┌───────────────────▼─────────────────────────────────────────┐
│              .NET 8 Backend + Semantic Kernel               │
│  ┌─────────────┐  ┌─────────────┐  ┌──────────────────┐     │
│  │ DBA Agent   │  │Safety Agent │  │ Orchestrator     │     │
│  └─────────────┘  └─────────────┘  └──────────────────┘     │
└───────────────────┬─────────────────────────────────────────┘
					│ TSQL
┌───────────────────▼─────────────────────────────────────────┐
│                    SQL Server                               │
│  ┌──────────────┐  ┌──────────────┐  ┌─────────────────┐    │
│  │ Production DB│  │  Metadata DB │  │  DMVs & Plans   │    │
│  └──────────────┘  └──────────────┘  └─────────────────┘    │
└─────────────────────────────────────────────────────────────┘
```

**Component Overview:**

| Layer | Components | Purpose |
|-------|-----------|---------|
| **Frontend** | React Dashboard | Real-time monitoring, approval UI, metrics visualization |
| **Backend** | DBA Agent, Safety Agent, Orchestrator | AI-driven analysis, safety validation, workflow coordination |
| **Database** | Production DB, Metadata DB, DMVs | Data storage, monitoring metrics, performance views |

**Data Flow:**

1. **Monitor**: Background worker queries DMVs every 60 seconds
2. **Analyze**: DBA Agent examines slow queries and execution plans
3. **Propose**: Agent generates optimized TSQL and saves to `PendingActions`
4. **Validate**: Safety Agent checks for dangerous operations
5. **Approve**: Human reviews in React UI
6. **Execute**: Gatekeeper API runs approved TSQL
7. **Verify**: System compares before/after metrics
8. **Rollback**: Automatic revert if performance worsens

---

## 🚀 Quick Start

### Prerequisites

- **.NET 8 SDK** or later
- **Node.js 18+** and npm/pnpm
- **SQL Server 2019+** (or Azure SQL)
- **OpenAI API Key** or Azure OpenAI endpoint
- **Docker** (optional, for containerized deployment)

### 1. Clone the Repository

```bash
git clone https://github.com/gauravpal4/ADRA.git
cd ADRA
```

### 2. Backend Setup

```bash
cd src/Agent.Backend
dotnet restore
dotnet user-secrets set "OpenAI:ApiKey" "your-api-key-here"
dotnet run
```

Backend will start at: **http://localhost:5000**

### 3. Database Setup

```bash
cd src/Agent.Database
sqlcmd -S localhost -d master -i schema.sql
sqlcmd -S localhost -d ADRAMetadata -i seed-data.sql
```

### 4. Frontend Setup

```bash
cd src/Agent.Frontend
npm install
npm run dev
```

Frontend will start at: **http://localhost:5173**

### 5. Access the Dashboard

Open **http://localhost:5173** and watch the agents work! 🎉

---

## 📁 Project Structure

```
/ADRA
├── src/
│   ├── Agent.Backend/          # .NET 8 Web API + Semantic Kernel
│   │   ├── Agents/             # DBA Agent, Safety Agent
│   │   ├── Plugins/            # Kernel functions for DB access
│   │   ├── Hubs/               # SignalR real-time streaming
│   │   └── Services/           # Background worker, gatekeeper
│   ├── Agent.Frontend/         # React + Vite + Tailwind
│   │   ├── components/         # UI components
│   │   ├── hooks/              # SignalR hooks
│   │   └── stores/             # Zustand state management
│   └── Agent.Database/         # TSQL scripts, schema, DMV queries
├── docs/                       # Architecture diagrams, specs
├── tests/                      # Unit + integration tests
├── docker-compose.yml
└── README.md
```


---

## 🔑 Key Features

### 1. **Multi-Agent Reasoning**
- **DBA Agent**: Generates optimized TSQL, indexes, query rewrites
- **Safety Agent**: Enforces guardrails ("Never DROP tables", validates schema changes)
- **Agent Group Chat**: Agents debate and refine solutions before proposing

### 2. **Human-in-the-Loop Approval**
- All proposed changes written to `PendingActions` table
- React UI displays diff view with syntax highlighting
- Gatekeeper API validates and executes only approved TSQL

### 3. **Self-Correcting Loop**

```
Monitor → Analyze → Propose → Approve → Execute → Verify → Rollback (if needed)
```

### 4. **Real-Time Observability**
- SignalR streams agent thoughts, actions, observations
- Terminal-style feed mimics LangSmith traceability
- React Flow visualizes agent reasoning chains

---

## 🧪 Example: Agent in Action

```
🔍 [Monitor] Found slow query: SELECT * FROM Orders WHERE CustomerId = @id
🧠 [DBA Agent] Missing index detected on Orders.CustomerId
💡 [Proposal] CREATE NONCLUSTERED INDEX IX_Orders_CustomerId ON Orders(CustomerId)
🛡️ [Safety Agent] Validated: No destructive operations, safe to proceed
✅ [Human Approved] Executing...
✔️ [Verification] Query time reduced from 850ms → 12ms (98.6% improvement)
```

---

## 📚 Documentation

- **[AGENTS.md](./AGENTS.md)** - Agent architecture and prompts
- **[architecture.md](./docs/architecture.md)** - System design and data flow
- **[api_spec.md](./docs/api_spec.md)** - REST and SignalR API contracts
- **[data_model.md](./docs/data_model.md)** - Database schema and ERD
- **[product_spec.md](./docs/product_spec.md)** - Feature requirements
- **[MEMORY.md](./MEMORY.md)** - Agent memory and context management
- **[Plan.md](./Plan.md)** - Development roadmap

---

## 🤝 Contributing

We welcome contributions! Please read **[CONTRIBUTING.md](./CONTRIBUTING.md)** for:
- Code style guidelines
- Pull request process
- Development workflow

---

## 🔐 Security

ADRA implements multiple security layers:
- ✅ All TSQL is parameterized (no SQL injection)
- ✅ Read-only DMV access for monitoring
- ✅ Safety agent validates all proposals
- ✅ Human approval required before execution
- ✅ Audit log for all actions

See **[SECURITY.md](./SECURITY.md)** for details.

---

## 📊 Performance

- **Monitoring Overhead**: < 1% CPU (DMV queries run every 60s)
- **Agent Response Time**: 2-5 seconds (GPT-4 Turbo)
- **UI Latency**: < 100ms (SignalR WebSocket)

---

## 📝 License

MIT License - see **[LICENSE](./LICENSE)** for details.

---

## 🙏 Acknowledgments

Built with:
- [Semantic Kernel](https://github.com/microsoft/semantic-kernel) - Microsoft's AI orchestration SDK
- [SignalR](https://dotnet.microsoft.com/apps/aspnet/signalr) - Real-time communication
- [React Flow](https://reactflow.dev/) - Agent visualization
- [Tailwind CSS](https://tailwindcss.com/) - UI styling

---

## 📧 Contact

**Gaurav Pal** - [GitHub](https://github.com/gauravpal4)

⭐ **Star this repo** if you find it useful!