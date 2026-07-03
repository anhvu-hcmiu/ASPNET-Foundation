# Background Jobs, Workers, PostgreSQL Queues, and RabbitMQ

This note captures the background-processing mental model for the TaskBoard API learning path.

The confusing part is that people often use the phrase "background job" to mean several different things.

## Core Distinction

There are three separate ideas:

```text
1. Background execution
   Code runs outside the HTTP request path.

2. Job storage or queueing
   Pending work is stored somewhere until a worker processes it.

3. Worker deployment
   The code that processes work runs inside the API process or in a separate process.
```

Key idea: `BackgroundService` is a .NET programming model. It is not automatically a separate process.

## BackgroundService

In ASP.NET Core, a `BackgroundService` can run inside the same API app:

```csharp
builder.Services.AddHostedService<TaskReminderWorker>();
```

Mental model:

```text
TaskBoard.Api process
  - Kestrel HTTP server
  - Minimal API endpoints
  - EF Core
  - TaskReminderWorker : BackgroundService
```

If the API process stops, the in-process background service stops too.

The same `BackgroundService` concept can also be used inside a separate worker project:

```text
TaskBoard.Api process
  - HTTP endpoints

TaskBoard.Worker process
  - TaskReminderWorker : BackgroundService
```

So the clean distinction is:

```text
BackgroundService = code pattern for running background loops
Process/container = runtime and deployment boundary
```

## In-Process Background Work

A simple in-process design can look like this:

```text
POST /tasks
  -> API creates task
  -> API puts work into an in-memory queue
  -> BackgroundService in the same API process reads the queue
```

This is useful for learning and for non-critical work.

Trade-offs:

- Simple to build.
- No extra infrastructure.
- Good for local or small non-critical work.
- Work stored only in memory can be lost if the process crashes.
- Scaling multiple API instances gets tricky because each instance has its own memory.

Use this when losing the background work is acceptable.

## Why Multiple API Instances Make In-Memory Queues Tricky

An API instance means one running copy of the API process. Two instances can run on the same server, on different servers, or as two containers. The key point is the same: each process has its own memory.

Example with two API instances:

```text
Load balancer
  -> TaskBoard.Api instance A
       - HTTP endpoints
       - in-memory queue A
       - BackgroundService A

  -> TaskBoard.Api instance B
       - HTTP endpoints
       - in-memory queue B
       - BackgroundService B
```

If a request goes to instance A, the background work is stored in instance A's memory:

```text
POST /tasks
  -> Load balancer
  -> TaskBoard.Api instance A
  -> queue A
```

Instance B cannot see `queue A`:

```text
TaskBoard.Api instance A memory:
  queue A:
    - send notification for task 123

TaskBoard.Api instance B memory:
  queue B:
    - empty
```

That creates several problems:

- If instance A crashes, jobs in `queue A` disappear.
- Instance B cannot help process jobs stuck in `queue A`.
- If instance A is busy and instance B is idle, B still cannot steal work from A's memory.
- Restarting or deploying instance A can lose queued work.
- There is no central place to inspect all pending jobs.
- Scaling from one API instance to three instances creates three separate in-memory queues, not one shared queue.

The fix is to put pending work in a shared durable place:

```text
TaskBoard.Api instance A ----\
                              -> PostgreSQL jobs table or RabbitMQ queue -> worker(s)
TaskBoard.Api instance B ----/
```

Now both API instances write to the same shared queue, and any worker can process the work:

```text
Shared durable queue:
  - send notification for task 123
  - send notification for task 124
  - generate report for user 42
```

Key idea: in-memory queues are local to one process. Production scaling usually means multiple processes, so important background work needs shared durable storage.

## Durable Work Storage

If work must survive restarts, store it somewhere durable:

```text
PostgreSQL table
RabbitMQ
Redis queue
Azure Service Bus
AWS SQS
```

For this project, PostgreSQL is the best durable queue to learn first because the app already depends on it.

## PostgreSQL As A Queue

PostgreSQL can be used as a queue by storing pending jobs in a table:

```text
jobs
  id
  type
  payload
  status
  attempts
  available_at
  created_at
  locked_at
  processed_at
```

Worker loop:

```text
1. Find a pending job.
2. Lock it.
3. Process it.
4. Mark it completed or failed.
```

For multiple workers, PostgreSQL supports useful locking patterns such as:

```sql
SELECT *
FROM jobs
WHERE status = 'pending'
  AND available_at <= now()
ORDER BY created_at
LIMIT 10
FOR UPDATE SKIP LOCKED;
```

`SKIP LOCKED` lets multiple workers claim different jobs without waiting on each other.

## PostgreSQL Queue Trade-Off

PostgreSQL as a queue is often enough for moderate workloads.

Benefits:

- Fewer moving parts.
- Uses infrastructure the app already has.
- Durable.
- Easy to query and inspect.
- Works well when jobs are closely tied to database state.
- Good fit for monoliths and small distributed systems.

Costs:

- Workers usually poll the database repeatedly.
- Polling consumes database connections, CPU, and query capacity.
- Job tables receive many inserts and updates.
- Queue traffic can compete with normal business queries.
- You must design retry, locking, cleanup, and dead-letter behavior yourself.

This polling pattern is the important cost:

```text
Ask database: any job available?
No.
Wait.
Ask again.
No.
Wait.
Ask again.
Found one.
Lock it and process it.
```

The database now acts as both source of truth and work broker.

## LISTEN/NOTIFY Note

PostgreSQL also has `LISTEN/NOTIFY`, which can reduce polling.

But it is not a complete durable queue by itself. Notifications can wake a worker, but the durable work should still be stored in a table.

Useful mental model:

```text
PostgreSQL table = durable job state
LISTEN/NOTIFY = wake-up signal
```

## Why RabbitMQ Exists

RabbitMQ is a message broker. It is specialized for moving messages between producers and consumers.

RabbitMQ model:

```text
Producer publishes message.
RabbitMQ stores/routes message.
Consumer receives message.
Consumer processes message.
Consumer sends acknowledgement.
```

Unlike a polling database worker, a RabbitMQ consumer subscribes to a queue and the broker delivers messages.

RabbitMQ gives queue-specific features:

- Push-based delivery.
- Built-in acknowledgements.
- Consumer prefetch and backpressure.
- Retry routing patterns.
- Dead-letter queues.
- Multiple competing consumers.
- Exchanges and routing keys.
- Fanout: one event can be routed to multiple queues.
- Queue load is moved away from the main database.

RabbitMQ is useful when queueing becomes a first-class communication layer between processes or services.

Example:

```text
TaskCreated event
  -> notification queue
  -> audit queue
  -> analytics queue
  -> webhook queue
```

With PostgreSQL, you can build this, but you must design and maintain the fanout and delivery logic yourself.

## PostgreSQL Queue vs RabbitMQ

Use PostgreSQL as a queue when:

- Workload is moderate.
- You want fewer moving parts.
- Jobs are internal to the app.
- Jobs are tightly connected to database state.
- Durability matters more than broker features.
- You are learning the first reliable background-processing pattern.

Use RabbitMQ when:

- Multiple independent workers or services need messages.
- Queue throughput becomes important.
- You want broker-managed acknowledgements, retries, and dead-letter queues.
- You need routing, fanout, or competing consumers.
- You want queue load away from the main database.
- You are building a local distributed-system lab.

Short version:

```text
PostgreSQL queue = durable app-internal work.
RabbitMQ = specialized broker for inter-process messaging.
```

## Why Outbox Still Matters

RabbitMQ does not replace the outbox pattern.

This can fail:

```text
API saves task to PostgreSQL.
API publishes message to RabbitMQ.
RabbitMQ publish fails.
```

Now the task exists, but no message was published.

The production-grade pattern is:

```text
API transaction:
  save task
  save outbox message

Publisher:
  read outbox
  publish to RabbitMQ
  mark outbox as published

Worker:
  consume RabbitMQ message
  process side effect
  ack message
```

The outbox bridges the database transaction and message publishing.

## Recommended Learning Sequence

For TaskBoard, learn this in layers:

```text
1. BackgroundService inside the API process.
2. In-memory background queue for non-critical work.
3. PostgreSQL jobs or outbox table for durable work.
4. Separate TaskBoard.Worker process reading PostgreSQL.
5. RabbitMQ broker between publisher and worker.
6. Outbox publisher that reliably publishes PostgreSQL outbox messages to RabbitMQ.
7. Retry, dead-letter, metrics, health checks, and graceful shutdown.
```

This sequence matters because each layer solves a concrete problem:

- `BackgroundService` teaches background execution.
- In-memory queue teaches request path vs background path.
- PostgreSQL queue teaches durable work.
- Separate worker teaches process boundaries.
- RabbitMQ teaches broker-based communication.
- Outbox teaches reliable database-to-message publishing.

## Good Mental Model

```text
Request path:
client waits for the result.

Background path:
client does not wait for all work to finish.

Durable queue:
pending work survives process crashes.

Separate worker:
background work can scale and fail independently.

Message broker:
messages move between independent processes with queue-specific delivery features.

Outbox:
database state change and future message publishing are recorded atomically.
```
