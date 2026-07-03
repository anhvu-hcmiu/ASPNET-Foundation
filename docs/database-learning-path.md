# Database Learning Path

This is the database-focused companion to the main ASP.NET Core learning path.

The goal is not to learn database theory in isolation. The goal is to understand the database concepts that make backend systems correct, fast, and safe under real production conditions.

Core mental model:

```text
C# coordinates behavior.
The database protects truth.
```

Backend application code still matters, but the database is where these hard problems meet:

```text
state
concurrency
transactions
constraints
indexes
query plans
network round trips
data integrity
failure recovery
performance under load
```

---

## Database Roadmap Overview

Use this map to understand where each database topic belongs before going into the phase-by-phase path.

`Build me a tree-structured learning roadmap for Database.`

```text
Databases
|-- Data modeling
|   |-- tables
|   |-- relationships
|   |-- nullable vs non-nullable data
|   `-- normalization
|-- SQL
|   |-- SELECT / INSERT / UPDATE / DELETE
|   |-- filtering and sorting
|   |-- joins
|   `-- aggregation
|-- Constraints
|   |-- primary keys
|   |-- foreign keys
|   |-- unique constraints
|   |-- check constraints
|   `-- default values
|-- Indexing and performance
|   |-- B-tree indexes
|   |-- query plans
|   |-- EXPLAIN / EXPLAIN ANALYZE
|   `-- optimization trade-offs
|-- Transactions
|   |-- ACID
|   |   |-- Atomicity
|   |   |-- Consistency
|   |   |-- Isolation
|   |   `-- Durability
|   |-- Isolation details
|   |   |-- Isolation anomalies
|   |   |   |-- dirty read
|   |   |   |-- non-repeatable read
|   |   |   |-- phantom read
|   |   |   |-- lost update
|   |   |   `-- write skew
|   |   `-- Isolation levels
|   |       |-- Read Committed
|   |       |-- Repeatable Read
|   |       `-- Serializable
|   `-- Concurrency control implementation
|       |-- locks
|       |-- MVCC
|       |-- deadlocks
|       `-- retries
|-- Failure recovery and durability
|   |-- write-ahead log
|   |-- redo
|   |-- undo / rollback concepts
|   |-- checkpoints
|   `-- crash recovery
|-- EF Core integration
|   |-- entity mapping
|   |-- generated SQL
|   |-- tracking vs no tracking
|   `-- migrations
`-- Production operations
    |-- backups and restore
    |-- WAL archiving and point-in-time recovery
    |-- safe schema changes
    |-- monitoring
    `-- connection management
```

The roadmap is the map of the territory. The phases below are the walking path.

## How This Roadmap Maps To The Phases

| Roadmap area                    | Main phases                                                 |
| ------------------------------- | ----------------------------------------------------------- |
| Data modeling                   | Phase 1, Phase 5                                            |
| SQL fluency                     | Phase 2, Phase 5                                            |
| Constraints                     | Phase 3                                                     |
| Indexing and performance        | Phase 4, Phase 9, Phase 11                                  |
| Transactions and ACID           | Phase 6                                                     |
| Concurrency control             | Phase 7                                                     |
| Isolation levels and anomalies  | Phase 8                                                     |
| Durability and failure recovery | Phase 6, Phase 12                                           |
| EF Core integration             | All phases, especially Phase 1, Phase 2, Phase 10, Phase 11 |
| Schema changes and migrations   | Phase 10                                                    |
| Production operations           | Phase 12                                                    |

When a term feels random, place it on the map first. For example, dirty reads and phantom reads are not general SQL topics. They belong under:

```text
Transactions -> Isolation details -> Isolation anomalies
```

---

## Current Database Stack

For this project, focus on:

| Layer             | Tool                       |
| ----------------- | -------------------------- |
| Database          | PostgreSQL                 |
| ORM               | Entity Framework Core      |
| App language      | C#                         |
| Main practice app | ASP.NET Core TaskBoard API |

Every topic should connect back to this flow:

```text
SQL concept -> EF Core usage -> backend bug it prevents
```

Example:

```text
SQL:
UNIQUE(title)

EF Core:
HasIndex(x => x.Title).IsUnique()

Bug prevented:
Two concurrent requests creating duplicate data.
```

Use the detailed roadmap checklist below as the single source of truth for progress. Use the phase sections later as study notes and practice references.

---

## Detailed Roadmap Checklist

This is the only checkbox-based progress tracker in this file. It follows the roadmap order, not the phase order. Each item should be checked only when you can connect the SQL concept, the EF Core usage, and the backend bug or production risk it prevents.

### 1. Data Modeling

- [x] Persist TaskBoard task data in PostgreSQL.
- [x] Map the `TodoTask` entity to a real database table.
- [x] Configure primary keys and required task properties.
- [ ] Design a `users` to `todo_tasks` one-to-many relationship.
- [ ] Choose nullable vs non-nullable columns intentionally.
- [ ] Explain basic normalization and why duplicated facts become bugs.

### 2. SQL

- [ ] Read rows with `SELECT`, `WHERE`, `ORDER BY`, and `LIMIT`.
- [ ] Create, modify, and remove rows with `INSERT`, `UPDATE`, and `DELETE`.
- [ ] Query related data with `INNER JOIN` and `LEFT JOIN`.
- [ ] Use simple aggregates: `COUNT`, `GROUP BY`, and `HAVING`.
- [ ] Read and write basic SQL without relying on EF Core.

### 3. Constraints

- [x] Add database constraints for required title, title length, and default `IsDone`.
- [x] Create and apply the constraint migration.
- [ ] Use `NOT NULL`, `UNIQUE`, `CHECK`, foreign keys, and defaults intentionally.
- [ ] Explain database constraints vs application validation.
- [ ] Explain which backend bug each constraint prevents.

### 4. Indexing And Performance

- [x] Add indexes on `IsDone` and `DueDate`.
- [ ] Explain what B-tree indexes are good at.
- [ ] Design indexes from real query patterns.
- [ ] Explain the read-speed vs write-cost trade-off of indexes.
- [ ] Capture EF Core generated SQL for common TaskBoard queries.
- [ ] Run generated SQL through `EXPLAIN ANALYZE`.
- [ ] Identify sequential scans, index scans, joins, sort cost, and row estimate problems.
- [ ] Compare query plans before and after adding an index.

### 5. Transactions

- [x] Explain the transaction, row-lock, batch, rollback, and round-trip mental model.
- [ ] Use explicit `BEGIN`, `COMMIT`, and `ROLLBACK`.
- [ ] Use EF Core `BeginTransactionAsync`.
- [ ] Explain ACID: Atomicity, Consistency, Isolation, and Durability.
- [ ] Connect transactions to idempotency, safe retries, and outbox processing.

### 6. Isolation And Concurrency Control

- [ ] Reproduce and fix a lost update problem.
- [ ] Use atomic SQL updates when the rule can be expressed in one statement.
- [ ] Use `SELECT ... FOR UPDATE` when app logic must inspect the current row.
- [ ] Explain PostgreSQL MVCC at a practical level.
- [ ] Recognize deadlocks and why databases abort one transaction.
- [ ] Recognize dirty reads, non-repeatable reads, phantom reads, lost updates, and write skew.
- [ ] Choose between Read Committed, Repeatable Read, and Serializable for simple scenarios.
- [ ] Handle serialization failures with retries.

### 7. Failure Recovery And Durability

- [ ] Explain write-ahead logging at a high level.
- [ ] Distinguish redo, undo, rollback, checkpoints, and crash recovery conceptually.
- [ ] Know that PostgreSQL uses WAL for redo-style recovery and MVCC visibility for rollback behavior, not a classic separate undo log.
- [ ] Explain why committed PostgreSQL transactions can survive crashes.

### 8. EF Core Integration

- [x] Register EF Core `DbContext`.
- [x] Use async EF Core service methods.
- [x] Create and apply basic migrations.
- [x] Configure explicit `TodoTask` mapping with `OnModelCreating`.
- [x] Use no-tracking read queries for task reads.
- [ ] Predict the SQL generated by common EF Core LINQ queries.
- [ ] Choose between `Include` and projection.
- [ ] Use projection DTOs for read endpoints.
- [ ] Avoid N+1 queries, unbounded reads, unnecessary tracking, and excessive round trips.
- [ ] Read migration files before applying them.
- [ ] Plan safe changes for non-null columns, renames, and data backfills.

### 9. Production Operations

- [ ] Back up and restore data in a local practice environment.
- [ ] Explain the difference between a normal backup and point-in-time recovery.
- [ ] Explain WAL archiving and point-in-time recovery at a high level.
- [ ] Size connection pools intentionally.
- [ ] Monitor long-running queries, locks, blocked queries, and connection usage.
- [ ] Plan safe migration rollout strategy.
- [ ] Protect database credentials and secrets.
- [ ] Understand read replicas at a high level.
- [ ] Add observability for database behavior.

---

## Phase 1: Relational Foundations

Learn how data is represented and connected.

### Learning Notes

- Explain tables, rows, and columns.
- Define primary keys.
- Define foreign keys.
- Model one-to-many relationships.
- Choose nullable vs non-nullable columns intentionally.
- Apply basic normalization to avoid duplicated facts.

### SQL Practice

Create a small relational schema:

```sql
CREATE TABLE users (
    id integer PRIMARY KEY,
    email text NOT NULL UNIQUE
);

CREATE TABLE todo_tasks (
    id integer PRIMARY KEY,
    user_id integer NOT NULL REFERENCES users(id),
    title text NOT NULL,
    is_done boolean NOT NULL
);
```

### EF Core Practice

- Map entity classes to tables.
- Configure primary keys.
- Configure required properties.
- Configure relationships with `HasOne`, `WithMany`, and `HasForeignKey`.

### Backend Bug Prevented

Bad schema design lets invalid data enter the system. Once invalid data is stored, every future query and feature becomes harder.

---

## Phase 2: CRUD and SQL Fluency

Learn the basic operations that every backend eventually generates.

### Learning Notes

- Read rows with `SELECT`.
- Create rows with `INSERT`.
- Modify rows with `UPDATE`.
- Remove rows with `DELETE`.
- Filter rows with `WHERE`.
- Sort rows with `ORDER BY`.
- Bound result sets with `LIMIT`.
- Filter by dates, booleans, and text.
- Count rows with `COUNT`.
- Group rows with `GROUP BY`.
- Filter grouped results with `HAVING`.

### SQL Practice

Query incomplete tasks in a stable order:

```sql
SELECT *
FROM todo_tasks
WHERE is_done = false
ORDER BY id DESC
LIMIT 20;
```

Update a specific task:

```sql
UPDATE todo_tasks
SET is_done = true
WHERE id = 10;
```

Count tasks by completion status:

```sql
SELECT is_done, COUNT(*) AS task_count
FROM todo_tasks
GROUP BY is_done;
```

### EF Core Practice

- Use `Where`, `OrderBy`, `Take`, and `SingleOrDefaultAsync`.
- Use `GroupBy` for simple aggregate queries.
- Explain when EF Core sends SQL to the database.
- Inspect generated SQL with logging.

### Backend Bug Prevented

If you do not understand SQL, ORM code can look simple while generating expensive or incorrect database queries.

---

## Phase 3: Constraints Protect Data

Learn how the database enforces rules even when app code has bugs or concurrent requests.

### Learning Notes

- Enforce required values with `NOT NULL`.
- Prevent duplicates with `UNIQUE`.
- Protect custom rules with `CHECK`.
- Enforce relationships with foreign key constraints.
- Use default values where the database should fill data.
- Explain database constraints vs app validation.

### SQL Practice

Add a database-level rule that rejects empty titles:

```sql
ALTER TABLE todo_tasks
ADD CONSTRAINT title_not_empty
CHECK (length(trim(title)) > 0);
```

### EF Core Practice

Configure matching EF Core rules:

```csharp
modelBuilder.Entity<TodoTask>(entity =>
{
    entity.Property(x => x.Title)
        .IsRequired()
        .HasMaxLength(200);

    entity.HasIndex(x => x.Title)
        .IsUnique();
});
```

### Backend Bug Prevented

App validation improves user experience. Database constraints protect the actual source of truth.

---

## Phase 4: Indexes and Query Speed

Learn why queries get slow and how indexes help.

### Learning Notes

- Compare sequential scan vs index scan.
- Explain what B-tree indexes are good at.
- Create a single-column index.
- Create a composite index.
- Use unique indexes for both speed and correctness.
- Explain the write-cost trade-off of indexes.
- Design indexes from real query patterns.

### SQL Practice

Create an index for the most common task list query:

```sql
CREATE INDEX idx_todo_tasks_is_done_due_date
ON todo_tasks (is_done, due_date);
```

### EF Core Practice

Configure the same index in EF Core:

```csharp
modelBuilder.Entity<TodoTask>()
    .HasIndex(x => new { x.IsDone, x.DueDate });
```

### Backend Bug Prevented

A query that works with 100 rows can become a production incident with 10 million rows.

---

## Phase 5: Joins and Data Modeling

Learn how related data is queried and when relationships should exist.

### Learning Notes

- Query required relationships with `INNER JOIN`.
- Query optional relationships with `LEFT JOIN`.
- Model one-to-many relationships.
- Model many-to-many relationships.
- Use join tables when relationships have their own meaning.
- Avoid duplicated data by modeling relationships correctly.

### SQL Practice

Join users to their incomplete tasks:

```sql
SELECT u.email, t.title
FROM users u
JOIN todo_tasks t ON t.user_id = u.id
WHERE t.is_done = false;
```

### EF Core Practice

- Use navigation properties.
- Use `Include` intentionally.
- Choose projection when loading full entities is unnecessary.

### Backend Bug Prevented

Poor modeling creates duplicate data, inconsistent data, and expensive query workarounds.

---

## Phase 6: Transactions and Rollback

Learn how multiple database changes become one all-or-nothing operation.

### Learning Notes

- Explain auto-commit.
- Explain ACID: Atomicity, Consistency, Isolation, and Durability.
- Explain write-ahead logging at a high level.
- Distinguish redo, undo, rollback, and crash recovery conceptually.
- Know that PostgreSQL uses WAL for redo-style recovery and MVCC visibility for rollback behavior, not a classic separate undo log.
- Use explicit `BEGIN ... COMMIT`.
- Roll back failed work with `ROLLBACK`.
- Use EF Core `BeginTransactionAsync`.
- Separate transaction boundaries from network round trips.
- Explain SQL batch vs transaction.
- Connect transactions to idempotency, safe retries, and outbox processing.

### SQL Practice

Wrap multiple changes in one transaction:

```sql
BEGIN;
  UPDATE checkingAccount
  SET balance = balance - 100
  WHERE account_no = 12345678;

  INSERT INTO accountAuditLog(account_no, message)
  VALUES (12345678, 'Withdraw 100');
COMMIT;
```

### EF Core Practice

Wrap multiple EF Core operations in one transaction:

```csharp
await using var transaction = await db.Database.BeginTransactionAsync();

try
{
    await db.Database.ExecuteSqlRawAsync("UPDATE ...");
    await db.Database.ExecuteSqlRawAsync("INSERT ...");

    await transaction.CommitAsync();
}
catch
{
    await transaction.RollbackAsync();
    throw;
}
```

### Related Note

Read: `docs/database-transactions-round-trips.md`

### Backend Bug Prevented

Without transactions, one business operation can partially succeed and leave data inconsistent.

This also becomes important for idempotency. Retried requests usually need a database-backed idempotency key with a unique constraint, and the key/result should be stored in the same transaction as the business change.

---

## Phase 7: Concurrency, Locks, and Lost Updates

Learn what happens when two users modify the same data at the same time.

### Learning Notes

- Explain race conditions.
- Reproduce a lost update problem.
- Use row locks.
- Use `SELECT ... FOR UPDATE`.
- Prefer relative updates when possible.
- Identify read-compute-write risks in app code.
- Explain PostgreSQL MVCC at a practical level.
- Recognize deadlocks and why databases abort one transaction.
- Keep lock duration short.

### Safe Single-Statement Pattern

Use one SQL statement when the rule can be expressed in SQL:

```sql
UPDATE checkingAccount
SET balance = balance - 100
WHERE account_no = 12345678
  AND balance >= 100;
```

### Protected App-Logic Pattern

Use a transaction and row lock when app logic must inspect the current row:

```csharp
await using var transaction = await db.Database.BeginTransactionAsync();

var account = await db.CheckingAccounts
    .FromSqlInterpolated($"""
        SELECT *
        FROM checkingAccount
        WHERE account_no = {accountNo}
        FOR UPDATE
        """)
    .SingleAsync();

if (account.Balance < amount)
{
    throw new InvalidOperationException("Insufficient balance.");
}

account.Balance -= amount;

await db.SaveChangesAsync();
await transaction.CommitAsync();
```

### Backend Bug Prevented

Concurrency bugs often do not appear in local testing, but they corrupt real data under load.

---

## Phase 8: Isolation Levels and Anomalies

Learn what each transaction is allowed to see while other transactions are running.

### Learning Notes

- Explain read committed.
- Explain repeatable read.
- Explain serializable.
- Recognize dirty reads.
- Recognize non-repeatable reads.
- Recognize phantom reads.
- Recognize lost updates.
- Recognize write skew.
- Handle serialization failures with retries.

### Practice

- Run two database sessions side by side.
- Start transactions in both sessions.
- Observe what each transaction can see before and after `COMMIT`.
- Test the same example under different isolation levels.

### Backend Bug Prevented

Choosing the wrong isolation strategy can produce subtle correctness bugs or unnecessary locking.

---

## Phase 9: Query Plans and EXPLAIN

Learn how the database actually executes a query.

### Learning Notes

- Read a plan with `EXPLAIN`.
- Measure real execution with `EXPLAIN ANALYZE`.
- Identify a sequential scan.
- Identify an index scan.
- Recognize nested loop joins.
- Recognize hash joins.
- Notice sort cost.
- Compare estimated rows vs actual rows.

### SQL Practice

Analyze a common task query:

```sql
EXPLAIN ANALYZE
SELECT *
FROM todo_tasks
WHERE is_done = false
ORDER BY due_date
LIMIT 20;
```

### EF Core Practice

- Capture generated SQL.
- Run generated SQL through `EXPLAIN ANALYZE`.
- Compare query plans before and after adding an index.

### Backend Bug Prevented

Performance problems are easier to fix when you can see what the database is actually doing.

---

## Phase 10: EF Core Migrations and Schema Changes

Learn how app models become real database schema changes.

### Learning Notes

- Read migration files before applying them.
- Apply migrations locally.
- Roll back migrations locally.
- Explain safe production migrations.
- Add non-null columns safely.
- Rename columns carefully.
- Plan data backfills.

### EF Core Practice

Create and apply a migration:

```text
dotnet ef migrations add AddTaskDueDate
dotnet ef database update
```

### Backend Bug Prevented

Schema changes can break production if they lock large tables, drop data, or deploy out of order with app code.

---

## Phase 11: Application Performance Patterns

Learn common backend/database performance traps.

### Learning Notes

- Recognize the N+1 query problem.
- Add pagination to list endpoints.
- Use projection DTOs.
- Choose tracking vs no tracking intentionally.
- Understand connection pooling.
- Set command timeouts intentionally.
- Understand batch size.
- Reduce unnecessary round trips.

### EF Core Practice

Write a bounded, no-tracking projection query:

```csharp
var tasks = await db.TodoTasks
    .AsNoTracking()
    .Where(x => !x.IsDone)
    .OrderBy(x => x.Id)
    .Select(x => new TodoTaskResponse(x.Id, x.Title, x.IsDone, x.DueDate))
    .Take(20)
    .ToListAsync();
```

### Backend Bug Prevented

Slow APIs often come from too many database calls, loading too much data, or letting EF Core track objects unnecessarily.

---

## Phase 12: Production Database Operations

Learn the operational topics that keep data safe after deployment.

### Learning Notes

- Create backups and test restore.
- Explain why PostgreSQL WAL matters for durability.
- Understand WAL archiving and point-in-time recovery at a high level.
- Size connection pools intentionally.
- Find long-running queries.
- Monitor locks and blocked queries.
- Plan migration rollout strategy.
- Protect database credentials and secrets.
- Understand read replicas.
- Add observability for database behavior.

### Practice

- Learn how to inspect active connections.
- Learn how to find blocked queries.
- Explain the difference between a normal backup and point-in-time recovery.
- Practice restoring from a backup in a local environment.
- Practice applying a migration to a copy of production-like data.

### Backend Bug Prevented

Production database work is not only about writing queries. It is also about protecting data during failures, deploys, and traffic spikes.

---

## Recommended Order For This Project

Given the current TaskBoard API, the next practical order is:

1. EF Core table mapping and constraints.
2. Migrations for mapping changes.
3. Basic indexes for current task queries.
4. Tracking vs no tracking.
5. Inspect generated SQL and query plans.
6. Transactions and round trips.
7. Relationships: users and tasks.
8. Concurrency examples with two sessions.
9. Isolation levels and retry logic.
10. Production migration safety.

## Good Mental Model

Application code should make the intended behavior clear.

Database design should make invalid data impossible.

Indexes should match real query patterns.

Transactions should protect multi-step business operations.

Constraints should protect truth even when the application has bugs.

Write-ahead logging is why committed database changes can survive crashes, and why PostgreSQL can support replication and point-in-time recovery.
