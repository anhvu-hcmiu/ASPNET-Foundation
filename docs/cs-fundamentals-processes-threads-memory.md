# CS Fundamentals: Processes, Threads & Memory

## 1. Process Memory Layout

Every running process gets 4 segments in RAM:

```
High address
┌─────────────┐
│    Stack    │  ← grows downward (local vars, call frames, return addresses)
│      ↓      │
│             │
│      ↑      │
│    Heap     │  ← grows upward (dynamic allocations: new, malloc)
├─────────────┤
│    Data     │  global & static variables (.data = initialized, .bss = uninitialized)
├─────────────┤
│    Code     │  compiled machine instructions (read-only)
└─────────────┘
Low address
```

| Segment | What lives here | Who manages it |
|---|---|---|
| Code | Machine instructions | OS/loader |
| Data | Global & static vars | Compiler |
| Heap | Dynamic allocations (`new`, `malloc`) | You / GC |
| Stack | Local vars, return addresses, call frames | CPU/OS automatically |

---

## 2. Virtual Memory

Each process gets its own **virtual address space** — an illusion that it owns all of RAM.
The OS + CPU translate virtual → physical addresses via a **page table**.

- Pages not actively used get **swapped to disk** (pagefile/swap)
- Accessing a swapped page triggers a **page fault** → OS loads it back
- Two processes can have the same virtual address — they map to **different physical RAM**

**Why it matters:**
- Process isolation — Process A cannot read/write Process B's memory
- One process crashing doesn't corrupt another's memory
- Lets you run more programs than physical RAM alone would allow

```
Process A: virtual 0xA000 ──► physical RAM slot 1
Process B: virtual 0xA000 ──► physical RAM slot 2   ← same address, different physical location
```

---

## 3. Program vs Process

| | Program | Process |
|---|---|---|
| What | Static file on disk | Running instance in memory |
| State | Passive (just bytes) | Active (has RAM, CPU time) |
| Example | `chrome.exe` on disk | Chrome actually running |

**Analogy:** Program = recipe. Process = actually cooking it.

One program can spawn **multiple processes**:
- Chrome: 1 process per tab (for isolation)
- Your C# API: 1 process per server instance in multi-server deployments

**Chrome's multi-process architecture (concrete):**
```
chrome.exe (Browser Process)       ← UI, address bar, bookmarks
  ├── Renderer Process (Tab 1)     ← sandboxed, runs JS/HTML
  ├── Renderer Process (Tab 2)     ← isolated crash boundary
  ├── GPU Process                  ← hardware acceleration
  ├── Network Process              ← DNS, HTTP, sockets
  └── Plugin Process               ← PDF, legacy isolation
```

User sees: [ Chrome — one app ] | OS sees: [ 6+ processes, isolated memory ]

Why Chrome chose this:

| Reason | Single-process problem | Multi-process solution |
|--------|----------------------|----------------------|
| Stability | One bad tab crashes browser | Renderer crash = only that tab dies |
| Security | All tabs share memory = exploit one, own all | Each renderer sandboxed (no file system access) |
| Performance | One JS thread blocks everything | Renderers run in parallel on multi-core |

---

## 4. Process & Threads

A process is a **container** (memory, file handles, OS resources).
A thread is an **execution cursor** — a set of CPU register snapshots (instruction pointer + stack pointer + general-purpose registers) stored in memory so the CPU knows where to resume. The CPU is the only thing that truly executes; a thread is just the CPU's **bookmark**.

**A process MUST have at least 1 thread.** When all threads exit → process dies.

```
Process (container)
├── Virtual memory (Code / Data / Heap)  ← shared by ALL threads
├── File descriptors, handles
└── Threads (at least 1 required)
    ├── Main thread  → has its OWN Stack
    ├── Thread 2    → has its OWN Stack
    └── Thread N    → has its OWN Stack
```

Key: **each thread has its own Stack**, but all threads share Code, Data, and Heap.
Shared Heap = why multi-threading needs synchronization (mutexes, locks).

---

## 5. Why a Crashed Thread Kills the Whole Process

Threads share the same process memory. If one thread corrupts the shared Heap:
- All other threads see the corrupted memory
- OS has no safe way to rescue the process → kills the whole thing

```
Process (IE, single-process browser)
├── Thread → Tab 1 (Google)
├── Thread → Tab 2 (YouTube) ← Flash crashes, corrupts heap
└── Thread → Tab 3 (GitHub)

Result: entire browser dies
```

Chrome's fix → 1 process per tab → separate virtual memory → one tab crashes, others survive.

---

## 6. Multi-Process vs Multi-Thread

| Model | How | Trade-off |
|---|---|---|
| Multi-thread (1 process) | Thread pool shares process memory | Lightweight, but 1 crash = all die |
| Multi-process | Each has own memory | Isolated, but heavier (process spawn is costly) |

**When each is used:**

| App | Choice | Why |
|---|---|---|
| ASP.NET Core (Kestrel) | 1 process + thread pool | I/O-bound, async, threads are enough |
| Node.js (cluster) | Multi-process (1 per CPU core) | Single-threaded runtime, needs processes for CPU cores |
| Chrome | Multi-process (1 per tab) | Crash isolation + security |
| PostgreSQL | 1 process per connection | Strong isolation per client |
| Nginx | Multi-process (1 per core) + async I/O | Max throughput |

**For your C# API:** 1 process + .NET thread pool is the standard. Multi-server/multi-process is infrastructure-level (Kubernetes, Docker) — not something you configure in code.

---

## 7. IPC (Inter-Process Communication)

Since processes have isolated virtual memory, they need OS-provided mechanisms to talk:

| Method | Speed | Complexity | Cross-machine? |
|---|---|---|---|
| Shared Memory | Fastest | High (needs locks) | No |
| Pipes | Fast | Low | No |
| Sockets (TCP/UDP) | Medium | Medium | Yes |
| Files | Slow | Lowest | No |
| Message Queue (Redis, RabbitMQ) | Medium | Medium | Yes |

**Real example you already use:**
```
Your C# API (Process A) ──── TCP socket (localhost:5432) ────► PostgreSQL (Process B)
```
Every DB query = IPC via sockets.

---

## 8. PostgreSQL: Process-Per-Connection

PostgreSQL spawns 1 backend process per client connection:
```
postmaster (main) → backend process → Connection A
                  → backend process → Connection B
                  → backend process → Connection C
```

100 connections = 100 OS processes → expensive.
**That's why connection pooling (PgBouncer, EF Core pool) exists** — reuse connections instead of spawning new processes.

---

## 9. Unhandled Exceptions & Process Death

> **An unhandled exception kills the process.** This is the core principle.

Everything else is just different strategies to deal with this reality:

| App | Strategy |
|---|---|
| ASP.NET Core | Middleware pipeline wraps every request in try/catch — exceptions never escape |
| Chrome | Each tab in its own process — unhandled exception only kills that tab |
| PostgreSQL | Each connection in its own process — one bad query can't kill the DB server |

**In ASP.NET Core specifically:** a `throw` in your controller does NOT crash the server because the framework catches it first and returns a 500. The thread survives and goes back to the pool. Only truly catastrophic exceptions (`StackOverflowException`, unhandled background thread exceptions) can escape the pipeline and take down the process.

```
Request → Middleware (giant try/catch)
              └── your controller throws
                      ↑ caught here → 500 returned → thread recycled ✅
```

The fundamental rule is never broken — ASP.NET Core just ensures exceptions from request handlers are always handled.

---

---

## 10. Race Conditions & the Lost Update Problem

A **race condition** occurs when two or more threads/processes access the same shared resource concurrently and at least one is writing — without coordination.

**Classic example — bank account:**
```
Thread 1: read balance=4000 → compute 4000-100=3900 → write 3900
Thread 2: read balance=4000 → compute 4000+1000=5000 → write 5000 (overwrites 3900!)
```
$1000 deposit is lost. This is the **lost update problem**.

**Key insight:** even though each thread reads into its own private stack variable, the race lives at the **write-back to shared state** — not at the read step.

```
Thread 1 stack       Shared Heap / DB        Thread 2 stack
local_bal = 4000  ←── balance = 4000 ──→  local_bal = 4000
compute: 3900                               compute: 5000
write 3900 ──────► balance = 3900
                                            write 5000 ──► balance = 5000  ← lost update!
```

Stack isolation protects the local copy, not the shared source. The race is a **coordination problem** between read and write.

**This happens in both multithreading AND multiprocessing** — the race lives at the shared resource level (heap, DB, file), not at the execution model level.

---

## 11. Atomicity & Serialization

**Atomic** = the entire Read → Compute → Write cycle appears as one indivisible unit to the outside world. No other thread can observe or interleave between the steps.

**Serialized** = one thread's full R→C→W completes before the next thread can touch the same resource.

```
Without protection:           With atomic/serialized access:
T1: R → C → W                T1: [R → C → W]
T2:   R → C → W              T2:              [R → C → W]  ← waits for T1 to fully finish
         ↑ interleaved
```

| Mechanism | How it achieves atomicity |
|-----------|--------------------------|
| `lock` / `mutex` | Thread 1 acquires lock → others block until released |
| DB `SELECT FOR UPDATE` | Locks the row for update → other writers/protected readers wait until commit |
| `SERIALIZABLE` isolation | DB guarantees transactions don't see each other's partial state |
| Compare-and-swap (optimistic) | Write only succeeds if value hasn't changed since your read |

---

## 12. Database Transactions

**Every SQL statement is a transaction** — the difference is just whether the boundary is implicit or explicit.

**Implicit (auto-commit):** DB automatically wraps each statement:
```sql
-- you write:
UPDATE checkingAccount SET balance = 3900 WHERE account_no = 12345678;

-- DB internally does:
BEGIN;
  UPDATE checkingAccount SET balance = 3900 WHERE account_no = 12345678;
COMMIT;  -- immediately
```

**Important distinction: fixed-value update vs relative update**

The lost update example is dangerous when the application does this pattern:

```sql
SELECT balance FROM checkingAccount WHERE account_no = 12345678;
-- app computes a new value from a stale copy, e.g. 3900
UPDATE checkingAccount SET balance = 3900 WHERE account_no = 12345678;
```

Two users can both read `4000`, compute different answers, and then one fixed-value write can overwrite the other.

But this single SQL statement is different:

```sql
UPDATE checkingAccount
SET balance = balance - 100
WHERE account_no = 12345678;
```

And so is this:

```sql
UPDATE checkingAccount
SET balance = balance + 1000
WHERE account_no = 12345678;
```

In a real transactional database such as PostgreSQL or MySQL/InnoDB, two concurrent updates to the same row are serialized by row locking/MVCC. One update gets the row first; the other waits, then applies its relative change to the latest committed row version.

Example with initial balance `4000`:

```text
Withdraw first: 4000 -> 3900 -> 4900
Deposit first:  4000 -> 5000 -> 4900
```

Either order gives the correct final balance: `4900`.

So the rule is:

| Pattern | Risk |
|---------|------|
| `UPDATE account SET balance = balance + 100` | Safe as one atomic/serialized statement |
| `SELECT balance`, compute in app, then `UPDATE balance = fixed_value` | Risky unless protected by locks, version checks, or serializable logic |

**Explicit (manual):** you control the boundary — multiple SQL statements plus the app code between them are protected as one transaction.

From the application's timeline, it looks like this:

```text
C# starts transaction
  SQL: SELECT balance ... FOR UPDATE
  C#: check balance, validate rules, compute next value
  SQL: UPDATE checkingAccount ...
C# commits transaction
```

In EF Core, that looks like this:

```csharp
var accountNo = 12345678;
var amount = 100m;

await using var transaction = await db.Database.BeginTransactionAsync();

var account = await db.CheckingAccounts
    .FromSqlInterpolated($"""
        SELECT *
        FROM checkingAccount
        WHERE account_no = {accountNo}
        FOR UPDATE
        """)
    .SingleOrDefaultAsync();

if (account is null)
{
    throw new InvalidOperationException("Account not found.");
}

if (account.Balance < amount)
{
    throw new InvalidOperationException("Insufficient balance.");
}

// App code can run here while the row is still locked.
// Keep this section short; do not call slow external services while holding a DB lock.
account.Balance -= amount;

await db.SaveChangesAsync();
await transaction.CommitAsync();
```

From the database's transaction boundary, the same flow is:

```sql
BEGIN;
  SELECT balance FROM checkingAccount WHERE account_no = 12345678 FOR UPDATE;
  -- row is LOCKED for update; competing writers/protected readers must wait
  -- app code runs here before sending the next SQL statement
  UPDATE checkingAccount SET balance = balance - 100 WHERE account_no = 12345678;
COMMIT;  -- lock released here
```

The `SELECT` and `UPDATE` are not magically one SQL statement. They are separate round trips, and the C# code can run between them. The important part is that both SQL statements use the same open transaction, so the row lock taken by `FOR UPDATE` stays active until `COMMIT`.

With `SELECT FOR UPDATE`, another transaction using the same protected read/update path is blocked until `COMMIT`, so it reads the already-updated balance instead of a stale value.

| Term | Meaning |
|------|---------|
| Transaction | A unit of work treated as one atomic operation |
| Auto-commit | DB wraps each statement automatically, commits immediately |
| `BEGIN...COMMIT` | Manual boundary — multiple statements, one atomic block |
| "Other transactions" | Any other connection's SQL — single statement or explicit block |

---

## 13. Thread Size & Growth

A thread owns:
```
Thread
├── Program Counter     ← which instruction is executing
├── Register state      ← CPU registers (temp values mid-computation)
├── Stack               ← grows/shrinks as functions are called/returned
└── Thread metadata     ← ID, priority, scheduling info (fixed)
```

**The stack grows with call depth** — each function call pushes a stack frame (local vars, return address, parameters). When the function returns, the frame is popped.

```
call main()        → [main frame]
  call deposit()   → [main frame][deposit frame]
    call validate()→ [main frame][deposit frame][validate frame]
    return         → [main frame][deposit frame]
  return           → [main frame]
```

Stack has a **hard maximum** (Linux ~8MB, Windows ~1MB per thread). Exceeding it = **Stack Overflow**.

The heap grows dynamically but is **shared across all threads** — no single thread owns it.

---

## 14. Process vs Thread: Lightweight vs Heavyweight

| | Process | Thread |
|--|---------|--------|
| Creation time | ~1–10ms | ~10–100µs (10–100x faster) |
| Context switch | ~1–10µs (TLB flush, page table swap) | ~0.1–1µs (just swap registers) |
| Memory overhead | ~1–10MB per process | ~1MB (just stack) |
| Isolation | Own virtual address space | Shares process memory |

**Thread is lightweight because it borrows the process's infrastructure** instead of building its own.

The difference is unnoticeable for 5–10 workers. At scale (10,000 concurrent connections), it's the difference between handling it fine and running out of RAM.

**Green threads** (Go goroutines) go even lighter — managed by the language runtime, not the OS. Each goroutine starts at ~2–8KB. Go can run millions of goroutines; OS threads top out at thousands.

| Type | Managed by | Memory per unit |
|------|-----------|----------------|
| Process | OS | ~MB |
| OS Thread | OS | ~1MB stack |
| Goroutine (Go) | Go runtime | ~2–8KB |

---

## 15. Parent/Child Process — Lineage, Not Containment

"Parent process" does NOT mean child processes live inside the parent's memory. It means **who spawned whom**.

```
Parent calls CreateProcess() ──→ Child gets its OWN independent memory space
                                  They are now PEERS at the OS level
```

After spawn, the parent can only:
- Wait for the child to exit
- Kill the child (send termination signal)
- Receive the child's exit code
- Pass initial config (via args, env vars, or IPC pipe at startup)

That's it — **no memory access**. They communicate via IPC (pipes, sockets), not shared memory.

```
Browser Process [own memory]
  ├── spawns → Renderer [own memory] ──── IPC (named pipe) ──── Browser
  └── spawns → GPU Process [own memory]
```

**Analogy:** your manager didn't "contain" you — they hired you. You work independently. They can fire you. But your desk (memory) is yours alone.

The word "parent" is inherited from Unix `fork()` semantics (1970s). It implies containment to modern ears but that's misleading — it strictly means lineage.

---

## 16. Instruction Pointer & Stack Pointer

These are the two CPU registers that define "what a thread is doing right now."

**Instruction Pointer (IP / RIP on x64)**

Points to the next instruction to execute in the code segment:
```
Code segment:
  0x1000: MOV  eax, 1
  0x1004: ADD  eax, 2    ← IP points here = "execute this next"
  0x1008: RET
```
Every executed instruction automatically advances IP to the next one.

**Stack Pointer (SP / RSP on x64)**

Points to the top boundary of the thread's currently used stack space:
```
Thread's stack (grows downward):
  0x9000: [main() frame      ]
  0x8FF0: [calculate() frame ]
  0x8FE0: [add() frame       ] ← SP points here = "top of stack right now"
  0x8FD0: (unused)
```

Each function call pushes a new frame (SP moves down); each return pops it (SP moves up). The frame holds: local variables, return address, saved registers.

**Why threads each need their own stack:** each thread has its own independent call chain. Thread 1 might be in `HandleRequest() → ParseJson()` while Thread 2 is in `SendEmail() → SmtpConnect()`. They cannot share a stack.

```
Process memory:
├── Code segment        (shared — all threads run the same code)
├── Heap                (shared — all threads can allocate here)
├── Thread 1 stack      (private — its own call chain)
└── Thread 2 stack      (private — its own call chain)
```

**IP = where in the code | SP = where in the stack**
Together they fully describe "what a thread is doing right now."

---

## 17. Context Switching & Concurrency vs Parallelism

**Context switch** = the OS swapping the CPU's bookmarks between threads:

```
CPU running Thread 1:
  → Timer interrupt fires
  → OS saves Thread 1's registers to memory  (stores its bookmark)
  → OS loads Thread 2's registers from memory (loads its bookmark)
  → CPU resumes at Thread 2's instruction pointer

From Thread 2's perspective: it never stopped.
From Thread 1's perspective: it never knew it was paused.
```

The OS is just **swapping register snapshots** in and out of the CPU.

**Concurrency vs Parallelism:**

| | Definition | Hardware |
|--|-----------|---------|
| Concurrency | 1 CPU, many bookmarks, rapidly switching | Single core |
| Parallelism | Many CPUs, each holding a different bookmark simultaneously | Multi-core |

```
Concurrency (1 core):      T1──┐ T2──┐ T1──┐ T2──  (interleaved)
Parallelism (2 cores):     Core1: T1────────────────
                           Core2: T2────────────────  (simultaneous)
```

In .NET: `async/await` enables concurrency (one thread handles many requests by releasing it during I/O waits). The thread pool enables parallelism (multiple threads run simultaneously on multi-core CPUs).

---

## Key Takeaways

1. Process = container (memory + resources). Thread = execution cursor (CPU bookmark) inside it.
2. All threads in a process share Heap/Data/Code — each has its own Stack.
3. Virtual memory gives each process an isolated, private address space.
4. 1 program can spawn many processes — architecture decision, not a rule (Chrome: 1 process per tab).
5. Thread crash → whole process dies. Process crash → only that process dies.
6. .NET uses 1 process + thread pool for concurrent requests — sufficient for most APIs.
7. Multi-process = more isolation, more overhead. Multi-thread = lighter, less isolation.
8. These fundamentals resurface when debugging memory leaks, race conditions, connection pool exhaustion, and production crashes.
9. **An unhandled exception kills the process** — frameworks survive exceptions only because they catch them before they escape.
10. Race conditions live at the **write-back to shared state** — stack isolation doesn't protect you.
11. Atomicity = no thread can observe another's half-done R→C→W. Achieved via locks, transactions, CAS.
12. Every SQL statement is implicitly a transaction. Explicit `BEGIN...COMMIT` groups multiple statements atomically.
13. Single-statement relative updates like `SET balance = balance + 100` are serialized by real DB row locking; read-compute-write in app code needs explicit protection.
14. Thread stack grows with call depth but has a hard OS limit — exceeding it = Stack Overflow.
15. Parent/child process = lineage (who spawned whom), NOT containment. Child gets its own isolated memory immediately after spawn.
16. IP (instruction pointer) = where in the code. SP (stack pointer) = top of current stack. Together they are the thread's complete "where I am" state.
17. Context switch = OS saves one thread's register snapshot, loads another's. The CPU never "knows" it switched.
18. Concurrency = 1 CPU rapidly switching bookmarks. Parallelism = multiple CPUs each holding a bookmark simultaneously.
