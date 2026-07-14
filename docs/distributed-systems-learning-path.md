# Distributed Systems Learning Path

This note captures the brainstormed plan for a local distributed systems project.

**When to start this:** after the current TaskBoard learning path is complete — specifically after transactions, idempotency, background jobs, outbox, and RabbitMQ are learned in a single-process context.

**Starting point:** create a new repo/project rather than extending TaskBoard. Design service boundaries from scratch with intent.

---

## Goal

Run multiple .NET processes on one machine with Docker Compose, connected by a message broker, observable through structured logs, metrics dashboards, and distributed traces. Focus on patterns (outbox, idempotency, CDC, sagas) before tooling ceremony.

---

## Concrete Local Topology

```
Docker Compose
├── taskboard-api          (ASP.NET Core Minimal API)
│     publishes → RabbitMQ, writes outbox → PostgreSQL
├── taskboard-worker       (dotnet new worker — separate process)
│     reads outbox OR consumes RabbitMQ
│     handles: notifications, cron jobs, outbox processor
├── taskboard-contracts    (shared class library — no runtime, just types)
│     TaskCreatedEvent, TaskCompletedEvent, etc.
├── postgres               (shared DB, one schema per service or fully shared)
├── rabbitmq               (with management UI at :15672)
├── seq                    (structured log viewer at :5341)
├── prometheus             (metrics storage and scraping)
└── grafana                (metrics dashboards)
```

### What each split teaches

| Concern | What it teaches |
|---|---|
| API → RabbitMQ → Worker | Async messaging, decoupling, consumer acknowledgement |
| Outbox in API, processor in Worker | Distributed transaction boundary, at-least-once delivery |
| Worker running 2 instances | Competing consumers, idempotency under load |
| Shared `taskboard-contracts` library | Message contract ownership and versioning |
| Correlation IDs in Serilog → Seq | Cross-service observability |

---

## Recommended Learning Order

### Phase A: Foundation (prerequisites before splitting processes)

1. Docker Compose — API + PostgreSQL first, just to establish the pattern
2. Health checks — needed for `depends_on: condition: service_healthy`
3. Transactions
4. Idempotency + `Idempotency-Key`
5. BackgroundService inside the API (in-process outbox processor)
6. Outbox pattern (using that in-process BackgroundService)
7. Structured logging — Serilog → Seq

### Phase B: Split monolith + satellite

8. Multi-project solution — add `TaskBoard.Contracts` + `TaskBoard.Worker`
9. Expand Docker Compose — add RabbitMQ, Seq, Worker service
10. API publishes `TaskCreatedEvent` → RabbitMQ (replace in-process outbox processor)
11. Worker consumes RabbitMQ — log notifications first, then real side effects
12. Health checks in Worker
13. Graceful shutdown in both API and Worker

### Phase C: Observability + reliability

14. Correlation IDs propagated through RabbitMQ message headers
15. OpenTelemetry with distributed tracing — visualized in Jaeger
16. Prometheus + Grafana dashboards — visualize request rate, error rate, latency, worker failures, and queue depth
17. Dead-letter queues + poison message handling
18. CDC as an advanced alternative to polling/outbox processing — understand transaction-log-based event streaming
19. Competing consumers — run 2 Worker instances, observe idempotency behavior under load
20. Saga pattern — multi-step workflow: create task → assign → notify → handle failure at each step

### Phase D: Production patterns (informed by real distributed experience)

21. Rate limiting, CORS, security hardening
22. Redis — add to Docker Compose (now you have a pattern for adding services)
23. Deployment, rollback, secrets management
24. Load testing against the full multi-service stack

---

## Tools

| Tool | Why |
|---|---|
| **Docker Compose** | One `docker compose up` starts everything. Teaches networking, env vars, health checks organically. |
| **RabbitMQ** | Management UI at `:15672` makes queues, bindings, message counts, and dead letters *visible*. Much better than Kafka for learning. |
| **Seq** (free tier) | Structured log viewer. Paste a `TraceId`, see every log line across API + Worker for that request. Highest-value learning tool for local distributed work. |
| **Prometheus** | Scrapes and stores metrics from the API, Worker, RabbitMQ, and other services. |
| **Grafana** | Builds dashboards from Prometheus metrics so latency, errors, queue depth, and worker health are visible over time. |
| **Jaeger** | Distributed trace visualizer — shows spans across services in a timeline. Pairs with OpenTelemetry. |
| **Debezium** | CDC connector to learn transaction-log-based event streaming after outbox and RabbitMQ are understood. |
| **DataGrip** | Already installed. Useful for inspecting outbox table and idempotency key storage. |

### What to skip locally

- **Kafka** — overkill for learning. RabbitMQ teaches the same core concepts with far less setup friction.
- **Kubernetes locally (k3d/minikube)** — save for after you've felt the pain that k8s solves. Docker Compose is sufficient for this phase.
- **Consul** — Docker Compose service names handle service discovery locally. No need.

---

## Topics Missing from the Current TaskBoard Roadmap

These are not in the current `taskboard-api-learning-path.md` but matter for distributed systems:

- **Multi-project .NET solution** — creating a solution with multiple `.csproj` files
- **Worker Service project template** — `dotnet new worker` as a second host in the solution
- **`TaskBoard.Contracts` shared library** — where message/event types live
- **Correlation ID propagation** — HTTP → RabbitMQ message header → Worker → Serilog → Seq
- **Saga / process manager pattern** — multi-step workflows with failure handling
- **CDC** — transaction-log-based event streaming as an advanced alternative to polling an outbox table
- **Competing consumers** — running multiple Worker instances and what that means for idempotency
- **Message contract versioning** — evolving event shapes without breaking consumers
- **Back-pressure** — what happens when the queue fills faster than workers drain it
- **Service-to-service authentication** — JWT between services, or mTLS for stricter cases

---

## One Honest Concern

The distributed systems checklist will grow to 30+ items just like the current one. The three patterns that will actually teach you something hard and non-obvious are:

1. **Outbox** — bridging a database transaction and a message broker reliably
2. **Idempotency under competing consumers** — the same message arriving twice at two Worker instances
3. **Correlation ID propagation** — following a single user action across API, queue, Worker, and logs

Implement those three well and everything else on the list will click.
