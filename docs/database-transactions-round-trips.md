# Database Transactions, Row Locks, and Round Trips

This note summarizes the database concurrency ideas we learned from the bank-account example.

The main distinction:

```text
Transaction boundary = correctness / atomicity
Round trips = performance / latency
```

One transaction does not always mean one round trip.
One round trip does not automatically mean one transaction.

---

## 1. Single Relative UPDATE Is Safe

This kind of update is safe as one SQL statement:

```sql
UPDATE checkingAccount
SET balance = balance - 100
WHERE account_no = 12345678;
```

If another user runs this at the same time:

```sql
UPDATE checkingAccount
SET balance = balance + 1000
WHERE account_no = 12345678;
```

a real transactional database such as PostgreSQL or MySQL/InnoDB serializes the row updates. One update gets the row first; the other waits, then applies its change to the latest row value.

Starting balance:

```text
4000
```

Possible orders:

```text
Withdraw first: 4000 -> 3900 -> 4900
Deposit first:  4000 -> 5000 -> 4900
```

Either way, the final balance is:

```text
4900
```

So this pattern is good:

```sql
SET balance = balance + 100
```

because the read, compute, and write happen inside one database statement.

---

## 2. Lost Update Happens With App-Side Read/Compute/Write

This pattern is dangerous:

```sql
SELECT balance
FROM checkingAccount
WHERE account_no = 12345678;

-- C# computes a fixed value from the old balance, e.g. 3900

UPDATE checkingAccount
SET balance = 3900
WHERE account_no = 12345678;
```

Bad timeline:

```text
Initial balance = 4000

User A reads 4000
User B reads 4000

User B writes 5000
User A writes 3900
```

Final balance becomes `3900`, so the deposit was lost.

The problem is not that C# has local variables. The problem is that the app read a stale copy, computed a fixed value, then wrote that fixed value back later.

---

## 3. Best Simple Withdrawal: One Conditional UPDATE

If the business rule is simple, keep it as one SQL statement:

```csharp
var accountNo = 12345678;
var amount = 100m;

var affectedRows = await db.Database.ExecuteSqlInterpolatedAsync($"""
    UPDATE checkingAccount
    SET balance = balance - {amount}
    WHERE account_no = {accountNo}
      AND balance >= {amount}
    """);

if (affectedRows == 0)
{
    throw new InvalidOperationException("Insufficient balance or account not found.");
}
```

This gives you:

```text
one SQL statement
one round trip
atomic update
no SELECT FOR UPDATE needed
```

---

## 4. SELECT FOR UPDATE Is For App-Side Decisions

Use `SELECT ... FOR UPDATE` when C# must read the row, make decisions, and update later while protecting the row from competing writers.

Application timeline:

```text
C# starts transaction
  SQL: SELECT balance ... FOR UPDATE
  C#: check balance, validate rules, compute next value
  SQL: UPDATE checkingAccount ...
C# commits transaction
```

EF Core example:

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
// Keep this short. Do not call slow external services while holding a DB lock.
account.Balance -= amount;

await db.SaveChangesAsync();
await transaction.CommitAsync();
```

Database boundary view:

```sql
BEGIN;
  SELECT balance FROM checkingAccount WHERE account_no = 12345678 FOR UPDATE;
  -- row is locked for update
  -- C# code runs here before sending the next SQL statement
  UPDATE checkingAccount SET balance = balance - 100 WHERE account_no = 12345678;
COMMIT;
```

The `SELECT` and `UPDATE` are separate database calls. The important part is that they use the same open transaction, so the row lock stays active until `COMMIT`.

---

## 5. Transaction Boundary vs Round Trips

This C# transaction is one transaction, but it is multiple round trips:

```csharp
await using var transaction = await db.Database.BeginTransactionAsync();

await db.Database.ExecuteSqlRawAsync("UPDATE checkingAccount SET balance = balance - 100 WHERE account_no = 12345678;");
await db.Database.ExecuteSqlRawAsync("INSERT INTO accountAuditLog(account_no, message) VALUES (12345678, 'Withdraw 100');");
await db.Database.ExecuteSqlRawAsync("DELETE FROM pendingWithdrawals WHERE account_no = 12345678;");

await transaction.CommitAsync();
```

Roughly:

```text
Round trip 1: BEGIN
Round trip 2: UPDATE
Round trip 3: INSERT
Round trip 4: DELETE
Round trip 5: COMMIT
```

So:

```text
one transaction
many round trips
```

---

## 6. One SQL Batch Can Be One Round Trip

C# can send a whole SQL batch to the database, similar to running a `.sql` file:

```csharp
await db.Database.ExecuteSqlRawAsync("""
    BEGIN;

    UPDATE checkingAccount
    SET balance = balance - 100
    WHERE account_no = 12345678;

    INSERT INTO accountAuditLog(account_no, message)
    VALUES (12345678, 'Withdraw 100');

    DELETE FROM pendingWithdrawals
    WHERE account_no = 12345678;

    COMMIT;
    """);
```

This can be:

```text
one network round trip
one explicit transaction
```

But C# cannot run logic in the middle of that batch. The database receives the SQL text and executes it internally.

This is not possible inside one SQL batch:

```text
DB executes SELECT
C# reads result
C# decides what to do
DB executes UPDATE
```

For that, use multiple round trips inside one open transaction.

---

## 7. One Batch Does Not Replace BEGIN/COMMIT

There are three cases that look similar but mean different things.

### Case 1: Separate C# Calls, No Explicit Transaction

```csharp
await db.Database.ExecuteSqlRawAsync("""
    UPDATE checkingAccount
    SET balance = balance - 100
    WHERE account_no = 12345678;
    """);

await db.Database.ExecuteSqlRawAsync("""
    INSERT INTO accountAuditLog(account_no, message)
    VALUES (12345678, 'Withdraw 100');
    """);

await db.Database.ExecuteSqlRawAsync("""
    DELETE FROM pendingWithdrawals
    WHERE account_no = 12345678;
    """);
```

The database sees separate commands:

```text
Command 1:
  BEGIN
    UPDATE
  COMMIT

Command 2:
  BEGIN
    INSERT
  COMMIT

Command 3:
  BEGIN
    DELETE
  COMMIT
```

If `UPDATE` succeeds but `INSERT` fails, the `UPDATE` already stays committed. Partial success is possible.

### Case 2: One Batch Without Explicit BEGIN/COMMIT

You can send multiple SQL statements in one C# call:

```csharp
await db.Database.ExecuteSqlRawAsync("""
    UPDATE checkingAccount
    SET balance = balance - 100
    WHERE account_no = 12345678;

    INSERT INTO accountAuditLog(account_no, message)
    VALUES (12345678, 'Withdraw 100');

    DELETE FROM pendingWithdrawals
    WHERE account_no = 12345678;
    """);
```

Now C# sends one big SQL string to the database.

For PostgreSQL specifically, a multi-statement string sent as one simple query can be treated as one implicit transaction when no explicit transaction commands are included:

```text
One command arrives:
  BEGIN implicitly
    UPDATE
    INSERT
    DELETE
  COMMIT implicitly if all succeed
  ROLLBACK implicitly if one fails
```

But do not rely on "one batch" as your general transaction boundary. Database/provider behavior can vary, and a batch is mainly about how SQL is sent to the server.

### Case 3: One Batch With Explicit BEGIN/COMMIT

If the statements are one business operation, make the transaction explicit:

```sql
BEGIN;
  UPDATE checkingAccount SET balance = balance - 100 WHERE account_no = 12345678;
  INSERT INTO accountAuditLog(account_no, message) VALUES (12345678, 'Withdraw 100');
  DELETE FROM pendingWithdrawals WHERE account_no = 12345678;
COMMIT;
```

Now the intent is clear:

```text
one network round trip
one explicit transaction
all succeed -> COMMIT
error before COMMIT -> transaction rolls back/fails
```

Mental model:

```text
Separate C# calls, no transaction = each call commits separately
One batch without BEGIN/COMMIT = behavior can depend on DB/provider
One batch with BEGIN/COMMIT = explicitly one transaction
One network round trip != one transaction
One SQL batch != automatically atomic
BEGIN/COMMIT defines the atomic boundary
```

---

## 8. ROLLBACK

For an auto-commit single statement, the database effectively does:

```text
BEGIN
  run one statement
if success: COMMIT
if error: ROLLBACK
```

So for this:

```sql
UPDATE checkingAccount
SET balance = balance - 100
WHERE account_no = 12345678;
```

if the statement fails, the database rolls back that failed statement automatically.

For an explicit transaction, your app should rollback on error:

```csharp
await using var transaction = await db.Database.BeginTransactionAsync();

try
{
    await db.Database.ExecuteSqlRawAsync("""
        UPDATE checkingAccount
        SET balance = balance - 100
        WHERE account_no = 12345678;
        """);

    await db.Database.ExecuteSqlRawAsync("""
        INSERT INTO accountAuditLog(account_no, message)
        VALUES (12345678, 'Withdraw 100');
        """);

    await transaction.CommitAsync();
}
catch
{
    await transaction.RollbackAsync();
    throw;
}
```

If a transaction object is disposed without `CommitAsync()`, most providers roll it back. Calling `RollbackAsync()` explicitly in `catch` still makes the intent clear.

---

## Key Takeaways

1. Use one relative `UPDATE` when the operation can be fully expressed in SQL.
2. Use `SELECT ... FOR UPDATE` when C# must read, decide, then update while protecting the row.
3. `BEGIN ... COMMIT` defines correctness and atomicity.
4. Round trips affect performance and latency.
5. One transaction can require many round trips.
6. One SQL batch can be one round trip, but C# cannot run logic in the middle.
7. One batch is not a substitute for explicit transaction boundaries.
8. Auto-commit failures rollback automatically; explicit transactions should rollback on error.
