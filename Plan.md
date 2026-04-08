# ??? ADRA Development Roadmap

**Version**: 1.0  
**Last Updated**: 2024  
**Project Status**: In Development

---

## ?? Vision

Build an **autonomous, production-ready database reliability agent** that demonstrates:
- Senior-level system design skills
- Multi-agent AI orchestration expertise
- Enterprise-grade software engineering practices
- Real-world database optimization knowledge

**Target Completion**: 3-4 months (MVP)

---

## ?? Development Phases

### **Phase 1: Foundation (Weeks 1-2)** ? CURRENT PHASE

**Goal**: Set up project structure, documentation, and development environment.

#### **Week 1: Documentation & Planning**
- [x] Create `README.md` with project overview
- [x] Create `AGENTS.md` with agent architecture
- [x] Create `AI_GUIDELINES.md` for AI assistant context
- [x] Create `product_spec.md` with feature requirements
- [x] Create `architecture.md` with system design
- [x] Create `api_spec.md` with API contracts
- [x] Create `data_model.md` with database schema
- [x] Create `MEMORY.md` with context management strategy
- [x] Create `Plan.md` (this file)
- [x] Create `.cursorrules` for AI coding standards

#### **Week 2: Infrastructure Setup**
- [ ] Initialize .NET 8 Web API project
- [ ] Set up SQL Server (Docker container)
- [ ] Initialize React + Vite + TypeScript project
- [ ] Configure Docker Compose for local development
- [ ] Set up GitHub Actions CI/CD pipeline
- [ ] Create `CONTRIBUTING.md` with developer guidelines
- [ ] Add `.gitignore`, `.editorconfig`, `LICENSE`

**Deliverables**:
- ? Complete documentation suite
- [ ] Working Docker Compose setup
- [ ] CI/CD pipeline running tests

---

### **Phase 2: Backend Core (Weeks 3-6)**

**Goal**: Implement .NET backend with Semantic Kernel agents.

#### **Week 3: Database Layer**
- [ ] Create `ADRAMetadata` database
- [ ] Implement all tables from `data_model.md`:
  - [ ] `PendingActions`
  - [ ] `ExecutionLogs`
  - [ ] `PerformanceMetrics`
  - [ ] `AgentThoughts`
  - [ ] `AuditLog`
- [ ] Implement stored procedures:
  - [ ] `sp_GetTopExpensiveQueries`
  - [ ] `sp_GetTableSchema`
  - [ ] `sp_CaptureMetrics`
- [ ] Create views (`vw_ProposalSummary`, `vw_PerformanceComparison`)
- [ ] Seed test data

**Acceptance Criteria**:
- All tables created with proper indexes
- Stored procedures return valid data
- Seed data populates successfully

#### **Week 4: Semantic Kernel Integration**
- [ ] Install NuGet packages:
  - [ ] `Microsoft.SemanticKernel`
  - [ ] `Microsoft.SemanticKernel.Plugins.Core`
  - [ ] `Azure.AI.OpenAI`
- [ ] Implement kernel plugins:
  - [ ] `DatabaseMonitorPlugin.cs` (DMV queries)
  - [ ] `SchemaPlugin.cs` (table schemas)
  - [ ] `ProposalPlugin.cs` (save proposals)
- [ ] Create agent definitions:
  - [ ] `DBAAgent.cs` (optimization expert)
  - [ ] `SafetyAgent.cs` (validation)
  - [ ] `OrchestratorAgent.cs` (workflow coordinator)
- [ ] Implement `AgentGroupChat` for multi-agent collaboration

**Acceptance Criteria**:
- Agents can invoke plugins successfully
- DBA Agent generates index proposals
- Safety Agent validates proposals
- Agent thoughts are captured in database

#### **Week 5: Background Services**
- [ ] Implement `MonitoringBackgroundService.cs`:
  - [ ] Query DMVs every 60 seconds
  - [ ] Detect slow queries
  - [ ] Invoke DBA Agent for analysis
- [ ] Implement `GatekeeperService.cs`:
  - [ ] Execute approved TSQL
  - [ ] Capture baseline metrics
  - [ ] Capture post-execution metrics
  - [ ] Compare and verify improvement
- [ ] Implement `RollbackService.cs`:
  - [ ] Auto-rollback if performance degrades
  - [ ] Log rollback reasons

**Acceptance Criteria**:
- Background worker runs continuously
- Slow queries trigger agent analysis
- Approved proposals execute successfully
- Auto-rollback works when performance worsens

#### **Week 6: REST API & SignalR**
- [ ] Implement REST API controllers:
  - [ ] `ProposalsController.cs` (GET, POST approve/reject)
  - [ ] `MetricsController.cs` (GET query stats, comparisons)
  - [ ] `SchemaController.cs` (GET table info)
- [ ] Implement SignalR hub:
  - [ ] `ThoughtStreamHub.cs`
  - [ ] Emit `ThoughtReceived` events
  - [ ] Emit `ProposalCreated` events
  - [ ] Emit `ProposalStatusChanged` events
- [ ] Add authentication (JWT)
- [ ] Add health checks
- [ ] Add rate limiting

**Acceptance Criteria**:
- All REST endpoints return correct responses
- SignalR broadcasts agent thoughts in real-time
- API is documented with Swagger/OpenAPI
- Postman collection works end-to-end

---

### **Phase 3: Frontend Development (Weeks 7-9)**

**Goal**: Build React dashboard with real-time updates.

#### **Week 7: Core UI Components**
- [ ] Set up Tailwind CSS + shadcn/ui
- [ ] Implement layout:
  - [ ] `AppLayout.tsx` (nav, sidebar, main content)
  - [ ] `Header.tsx` (user info, notifications)
  - [ ] `Sidebar.tsx` (navigation)
- [ ] Implement components:
  - [ ] `AgentThoughtStream.tsx` (terminal-style feed)
  - [ ] `ProposalCard.tsx` (proposal display)
  - [ ] `MetricsDashboard.tsx` (charts with Recharts)
  - [ ] `RiskBadge.tsx` (LOW/MEDIUM/HIGH indicators)
- [ ] Create Zustand stores:
  - [ ] `thoughtStreamStore.ts`
  - [ ] `proposalStore.ts`
  - [ ] `metricsStore.ts`

**Acceptance Criteria**:
- UI matches terminal aesthetic (dark theme, monospace fonts)
- Components are responsive (mobile-friendly)
- Tailwind styles are applied correctly

#### **Week 8: SignalR Integration**
- [ ] Implement `useSignalRConnection` hook
- [ ] Connect to `/hubs/thoughtstream`
- [ ] Handle SignalR events:
  - [ ] `ThoughtReceived` ? Update thought stream
  - [ ] `ProposalCreated` ? Show notification
  - [ ] `ProposalStatusChanged` ? Update UI
  - [ ] `MetricsUpdated` ? Update charts
- [ ] Implement auto-reconnect logic
- [ ] Add connection status indicator

**Acceptance Criteria**:
- Thoughts appear in real-time as agents think
- Proposals show up immediately when created
- No missed events during network issues

#### **Week 9: Approval Workflow UI**
- [ ] Implement `ProposalApprovalCard.tsx`:
  - [ ] Display TSQL with syntax highlighting (Prism.js)
  - [ ] Show reasoning, risk level, estimated impact
  - [ ] Approve/Reject buttons
  - [ ] Diff viewer for rollback SQL
- [ ] Implement approval API calls:
  - [ ] `POST /api/proposals/{id}/approve`
  - [ ] `POST /api/proposals/{id}/reject`
- [ ] Add toast notifications (success/error)
- [ ] Implement metrics comparison view:
  - [ ] Before/after charts
  - [ ] % improvement display

**Acceptance Criteria**:
- User can approve/reject proposals from UI
- Syntax highlighting works for TSQL
- Metrics comparison shows clear visual feedback

---

### **Phase 4: Testing & Refinement (Weeks 10-11)**

**Goal**: Ensure production-ready quality.

#### **Week 10: Unit & Integration Tests**
- [ ] Backend tests (xUnit):
  - [ ] `DBAAgentTests.cs` (index generation)
  - [ ] `SafetyAgentTests.cs` (validation rules)
  - [ ] `GatekeeperServiceTests.cs` (execution logic)
  - [ ] `RollbackServiceTests.cs` (performance verification)
  - [ ] `ProposalsControllerTests.cs` (API endpoints)
- [ ] Frontend tests (Vitest):
  - [ ] `AgentThoughtStream.test.tsx`
  - [ ] `ProposalCard.test.tsx`
  - [ ] `useSignalRConnection.test.ts`
- [ ] Integration tests:
  - [ ] End-to-end workflow: Detection ? Proposal ? Approval ? Execution
  - [ ] Rollback scenario: Proposal degrades performance

**Acceptance Criteria**:
- Code coverage > 80%
- All tests pass in CI/CD pipeline
- Integration tests cover happy path + edge cases

#### **Week 11: Performance & Security**
- [ ] Performance optimization:
  - [ ] Add Redis caching for table schemas
  - [ ] Optimize DMV queries (add indexes)
  - [ ] Reduce SignalR message size
  - [ ] Bundle size < 500KB (gzipped)
- [ ] Security hardening:
  - [ ] Parameterize all SQL queries
  - [ ] Add CORS policies
  - [ ] Implement rate limiting
  - [ ] Add input validation (FluentValidation)
  - [ ] Scan for vulnerabilities (Snyk, OWASP)
- [ ] Monitoring setup:
  - [ ] Application Insights integration
  - [ ] Custom metrics (proposals created, rollbacks)
  - [ ] Error tracking (Sentry)

**Acceptance Criteria**:
- API responds in < 200ms (P95)
- No SQL injection vulnerabilities
- All secrets in Azure Key Vault
- Monitoring dashboards show real data

---

### **Phase 5: Deployment & Documentation (Week 12)**

**Goal**: Deploy to Azure and finalize documentation.

#### **Week 12: Azure Deployment**
- [ ] Provision Azure resources:
  - [ ] Azure App Service (Premium P1v3)
  - [ ] Azure SQL Database (S3 or GP_Gen5_4)
  - [ ] Azure Static Web Apps (React frontend)
  - [ ] Azure Key Vault (secrets)
  - [ ] Application Insights (monitoring)
- [ ] Configure CI/CD:
  - [ ] GitHub Actions ? Azure App Service
  - [ ] Automated database migrations (DbUp)
- [ ] Set up custom domain (optional)
- [ ] Configure SSL/TLS certificates
- [ ] Add CDN for static assets (Azure Front Door)

**Acceptance Criteria**:
- Production deployment is live and accessible
- CI/CD pipeline deploys on every merge to `main`
- Health checks return `200 OK`

#### **Week 12: Final Documentation**
- [ ] Update `README.md` with production URLs
- [ ] Create `DEPLOYMENT.md` (Azure setup guide)
- [ ] Create `TROUBLESHOOTING.md` (common issues)
- [ ] Record demo video (5-10 minutes):
  - [ ] System walkthrough
  - [ ] Live proposal approval
  - [ ] Auto-rollback demonstration
- [ ] Write blog post (Dev.to / Medium)
- [ ] Create GitHub release (v1.0.0)

**Deliverables**:
- ? Production deployment
- ? Complete documentation
- ? Demo video
- ? GitHub release

---

## ?? Post-MVP Enhancements (Phase 6+)

### **Phase 6: Advanced Optimization (Q2 2024)**
- [ ] Query rewriting (automatic SQL refactoring)
- [ ] Columnstore index recommendations
- [ ] Table partitioning strategies
- [ ] Compression analysis (ROW/PAGE)

### **Phase 7: Multi-Database Support (Q3 2024)**
- [ ] PostgreSQL support
- [ ] MySQL support
- [ ] Azure SQL-specific optimizations
- [ ] Cross-database migration recommendations

### **Phase 8: Predictive Analytics (Q4 2024)**
- [ ] Capacity planning (predict when to scale)
- [ ] Anomaly detection (ML-based)
- [ ] Cost optimization (Azure SQL DTU/vCore)
- [ ] Historical trend analysis

### **Phase 9: Collaboration Features (Q1 2025)**
- [ ] Slack/Teams integration
- [ ] Multi-person approval workflows
- [ ] Scheduled maintenance windows
- [ ] Runbook generation (export optimizations)

---

## ?? Success Metrics

| Metric | Target | Current | Status |
|--------|--------|---------|--------|
| **Documentation Completeness** | 100% | 100% | ? Done |
| **Code Coverage** | > 80% | 0% | ?? Not Started |
| **API Response Time (P95)** | < 200ms | N/A | ?? In Progress |
| **Agent Response Time** | < 5 seconds | N/A | ?? In Progress |
| **UI Bundle Size** | < 500KB | N/A | ?? In Progress |
| **Production Uptime** | 99.9% | N/A | ?? Not Started |

---

## ?? Risk Mitigation

| Risk | Likelihood | Impact | Mitigation |
|------|------------|--------|------------|
| **OpenAI API rate limits** | High | High | Implement retry logic, fallback to cached recommendations |
| **SQL Server permissions** | Medium | High | Document required permissions, provide setup scripts |
| **Agent hallucinations** | Medium | Critical | Safety Agent validation, human approval required |
| **Production incidents** | Low | Critical | Auto-rollback, extensive testing, monitoring |
| **Cost overruns (Azure)** | Medium | Medium | Set budget alerts, optimize resource usage |

---

## ?? Current Sprint (Week 1-2)

### **Sprint Goal**: Complete project foundation and infrastructure setup.

**In Progress**:
- [x] Documentation suite (README, AGENTS, specs)
- [ ] Docker Compose configuration
- [ ] .NET 8 project scaffold
- [ ] React + Vite project scaffold

**Next Up**:
- [ ] Database schema implementation
- [ ] Semantic Kernel agent setup
- [ ] First DMV query integration

---

## ?? Notes & Decisions

### **Technology Choices**

| Decision | Rationale |
|----------|-----------|
| **Semantic Kernel over LangChain** | Better .NET integration, Microsoft support |
| **SignalR over WebSockets** | Easier setup, auto-reconnect, Azure support |
| **Dapper over Entity Framework** | Lightweight, full control over SQL, better performance |
| **Zustand over Redux** | Simpler API, less boilerplate, TypeScript-friendly |
| **shadcn/ui over Material-UI** | Modern, accessible, Tailwind-based |

### **Deferred Features**

These features are out of scope for MVP but may be added later:
- ? Multi-tenancy (single SQL Server instance only)
- ? Query store integration (DMVs are sufficient)
- ? Distributed tracing (Application Insights is enough)
- ? Mobile app (responsive web UI is sufficient)

---

## ?? Contribution Guidelines

Once the project is stable:
1. Open GitHub Discussions for feature requests
2. Accept community PRs (with tests + documentation)
3. Maintain CHANGELOG.md for releases
4. Host monthly community calls (optional)

---

## ?? Learning Resources

For developers new to the tech stack:

- **Semantic Kernel**: [Microsoft Learn](https://learn.microsoft.com/semantic-kernel/)
- **SQL Server DMVs**: [Brent Ozar's Guide](https://www.brentozar.com/archive/2018/02/dmvs-important-metrics/)
- **SignalR**: [Official Tutorial](https://learn.microsoft.com/aspnet/core/signalr/)
- **React + TypeScript**: [React TypeScript Cheatsheet](https://react-typescript-cheatsheet.netlify.app/)

---

## ?? Milestones

- [x] **Milestone 1**: Documentation complete (Week 1)
- [ ] **Milestone 2**: Backend MVP (Week 6)
- [ ] **Milestone 3**: Frontend MVP (Week 9)
- [ ] **Milestone 4**: Testing complete (Week 11)
- [ ] **Milestone 5**: Production deployment (Week 12)

---

**Document Owner**: Gaurav Pal  
**Project Manager**: Gaurav Pal  
**Tech Lead**: Gaurav Pal  
**Last Updated**: 2024  

?? **Let's build an amazing autonomous DBA!**
