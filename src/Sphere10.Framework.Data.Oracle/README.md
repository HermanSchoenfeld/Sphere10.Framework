<!-- Copyright (c) 2018-Present Herman Schoenfeld. All rights reserved. Author: Herman Schoenfeld (sphere10.com) -->

# 💾 Sphere10.Framework.Data.Oracle

`Sphere10.Framework.Data.Oracle` connects the shared `IDAC` data-access abstraction of [Sphere10.Framework.Data](../Sphere10.Framework.Data/README.md) to Oracle Database through Oracle.ManagedDataAccess.Core. Use it when an application built on the shared DAC, scope and SQL-builder APIs works with an existing Oracle service and schema.

The package supplies `OracleDAC`, the `Tools.Oracle` connection helpers and `OracleDatabaseManager`, and SQL text comes from `OracleSQLBuilder` in the shared package.

## 📦 Installation

```bash
dotnet add package Sphere10.Framework.Data.Oracle
```

The package depends on `Oracle.ManagedDataAccess.Core`, `Sphere10.Framework.Data` and `Sphere10.Framework`. The project targets `net8.0`, `net9.0` and `net10.0`, and a build with a .NET 11 SDK also targets `net11.0`. To build against source instead, reference `src/Sphere10.Framework.Data.Oracle/Sphere10.Framework.Data.Oracle.csproj` with a `ProjectReference`.

The examples need an existing service, user and credentials, and server features depend on the server and driver versions in use.

## ⚡ Open a scope and query

Set `ORACLE_CONNECTION_STRING` to your application's connection string. The remaining examples reuse `dac` and these imports.

```csharp
using System;
using System.Data;
using Sphere10.Framework;
using Sphere10.Framework.Data;

var connectionString = Environment.GetEnvironmentVariable("ORACLE_CONNECTION_STRING");
Guard.ArgumentNotNullOrEmpty(connectionString, nameof(connectionString));
var dac = new OracleDAC(connectionString);

using (dac.EnterScope()) {
	var currentSchema = dac.ExecuteScalar<string>("SELECT SYS_CONTEXT('USERENV', 'CURRENT_SCHEMA') FROM DUAL");
	Console.WriteLine(currentSchema);
}
```

Constructing a DAC, directly or through `Tools.Oracle.Open(...)`, only stores its configuration. `EnterScope()` opens the connection by default, and the outermost scope owns that connection until it is disposed. The DAC itself is not disposable.

<!-- domains:begin -->
## Domains

Every folder of `Sphere10.Framework.Data.Oracle` is a domain with its own README, which lists all of its public types.

| Domain | What it provides | Source |
|---|---|---|

### Project root

Types declared in the project folder itself:

| Type | Kind | Purpose |
|---|---|---|
| [`OracleDAC`](OracleDAC.cs) | class | `DACBase` for Oracle over the ODP.NET managed driver that uses `OracleSQLBuilder`, sends each non-transaction statement as its own command, and bulk-inserts through array binding. |
| [`OracleDatabaseManager`](OracleDatabaseManager.cs) | class | `DatabaseManagerBase` whose existence check tests the connection, and whose create and drop operations throw `NotSupportedException`. |
| [`Tools.Oracle`](OracleTool.cs) | tools | Opens an `OracleDAC`, builds connection strings from a data source and service name, and tests a connection string. |
<!-- domains:end -->

## 🧩 Public API

`Tools.Oracle` is in the global `Tools` namespace, and the other types are in `Sphere10.Framework.Data`.

| API | Purpose |
|---|---|
| `OracleDAC(connectionString, logger)` | The provider's `DACBase` implementation of `IDAC`. |
| `Tools.Oracle.Open(dataSource, ...)` | Builds a connection string from separate settings and returns an `OracleDAC`. |
| `Tools.Oracle.CreateConnectionString(...)` | Returns a provider connection string without opening a connection. |
| `EnterScope()` | Returns a `DACScope`. The outermost scope owns the connection, and nested scopes share it. Call `BeginTransaction` on the scope for a local transaction. |
| `ExecuteScalar<T>(sql)`, `ExecuteQuery(sql)` | Return a converted scalar value or a materialized `DataTable`. |
| `ExecuteNonQuery(sql)`, `ExecuteReader(sql)` | Execute a statement, or return a reader to consume inside an outer scope. |
| `ExecuteBatch(builder)` | Sends the builder's statements one command at a time, skipping its `COMMIT` and `ROLLBACK` statements, and returns their result sets as `DataTable` objects. |
| `Insert`, `Update`, `Delete` | Build SQL with `OracleSQLBuilder` and return the affected-row count. |
| `BulkInsert(table, options, timeout)` | Inserts a `DataTable` into the table of the same name with one array-bound `INSERT`, as described below. |
| `CreateConnection()`, `CreateOpenConnection()` | Create a caller-owned `OracleConnection`, closed or opened. |
| `CreateSQLBuilder()` | Returns a new `OracleSQLBuilder` as `ISQLBuilder`. |
| `GetSchema()` | Reads table, column, key and trigger metadata, as described below. |
| `OracleDatabaseManager` | Adapts the shared `DatabaseManagerBase` contract to an existing Oracle service. |
| `DACFactory.CreateDAC(DBMSType.Oracle, connectionString)` | Creates an `OracleDAC` by type name, so that an application can choose the provider at run time. |

## 🔧 Connection configuration

For separate configuration fields, use the helper:

```csharp
var configuredDac = Tools.Oracle.Open(
	dataSource: "localhost", serviceName: "FREEPDB1", userId: "appuser",
	password: Environment.GetEnvironmentVariable("ORACLE_PASSWORD"),
	port: 1521, pooling: true, maxPoolSize: 50,
	connectionTimeout: TimeSpan.FromSeconds(15)
);
```

`CreateConnectionString` takes the same settings except `logger`. Omitted settings keep the provider defaults.

| Option | Mapping |
|---|---|
| `dataSource` with `serviceName` | Builds a TCP connect descriptor with `dataSource` as `HOST` and `serviceName` as `SERVICE_NAME`. |
| `dataSource` without `serviceName` | Passed to the provider unchanged, for example as a configured alias or a complete connect descriptor. |
| `port` | The descriptor's `PORT`, which defaults to `1521`. It has no effect without `serviceName`. |
| `userId`, `password` | Provider credentials. |
| `pooling`, `minPoolSize`, `maxPoolSize` | Connection-pool settings. |
| `connectionTimeout` | `ConnectionTimeout`, rounded to whole seconds. |
| `logger` | An optional framework `ILogger` for the DAC. Only `Open` accepts it. |

The helper has no command-timeout or TLS option. For another transport descriptor or other provider settings, build the connection string with `OracleConnectionStringBuilder` and pass it to `new OracleDAC(connectionString)`.

The shared DAC sets `CommandTimeout = 0` for `ExecuteNonQuery`, `ExecuteReader` and `ExecuteBatch`. `ExecuteScalar` keeps the provider's command default. To enforce a per-command timeout, create a command explicitly as below.

## 🔎 Bound parameters

The DAC's string-based methods execute SQL text. `ExecuteQuery(sql, params object[] args)` formats its arguments into the SQL through the builder, so it does not bind ADO.NET parameters. Create a command for bound values:

```csharp
using (var scope = dac.EnterScope()) {
	using var command = scope.Connection.CreateCommand();
	command.CommandText = "SELECT :value FROM DUAL";
	command.CommandTimeout = 30;
	if (scope.Transaction is RestrictedTransaction transaction)
		command.Transaction = transaction.DangerousInternalTransaction;

	var parameter = command.CreateParameter();
	parameter.ParameterName = "value";
	parameter.DbType = DbType.Int32;
	parameter.Value = 42;
	command.Parameters.Add(parameter);

	var echoedValue = Tools.Object.ChangeType<int>(command.ExecuteScalar());
	Console.WriteLine(echoedValue); // 42
}
```

The `Transaction` assignment attaches the command to any local transaction that the scope inherited, as the DAC's own methods do. Dispose commands and readers before their scope ends. `scope.Connection` belongs to the scope, so its `Close` and `Dispose` methods throw. A reader from `ExecuteReader` needs an outer scope that stays open while the reader is consumed, whereas `ExecuteQuery` returns a materialized `DataTable`.

## 🔄 Transactions and lifecycle

The following example assumes an existing `app_counters` table with numeric `id` and `counter_value` columns and rows `1` and `2`:

```csharp
using (var scope = dac.EnterScope()) {
	scope.BeginTransaction(IsolationLevel.ReadCommitted);
	dac.ExecuteNonQuery("UPDATE app_counters SET counter_value = counter_value + 1 WHERE id = 1");
	dac.ExecuteNonQuery("UPDATE app_counters SET counter_value = counter_value + 1 WHERE id = 2");
	scope.Commit();
}
```

- `DefaultIsolationLevel` is `ReadCommitted`, which `scope.BeginTransaction()` uses when no level is given.
- Commit explicitly. Disposing the scope that began a transaction releases the transaction without committing it, and `scope.Rollback()` abandons it explicitly. The outermost scope closes the connection when it is disposed.
- With the default `UseScopeOsmosis = true`, nested scopes with the same connection string share one connection and transaction. A nested `Commit` does not commit on its own, and a nested `Rollback` turns the owning scope's `Commit` into a rollback. These are shared transactions, not savepoints.
- Setting `UseScopeOsmosis = false` keeps different DAC instances apart, while scopes on the same instance still nest.
- A scope that opens its connection inside an ambient `System.Transactions.TransactionScope` enlists the connection through the provider. Let the ambient scope complete the work, because `DACScope.BeginTransaction`, `Commit` and `Rollback` throw inside it. Ambient and distributed transaction support depends on the provider and platform.

## 📥 Bulk insert

`BulkInsert` inserts a `DataTable` into the table of the same name with one `INSERT` whose parameters ODP.NET binds as arrays, so each round trip carries up to 10,000 rows. Because it is an ordinary `INSERT`, the database applies constraints, triggers, defaults and identity columns as usual. It first reads the table's column types from `USER_TAB_COLUMNS` on the same connection, which also lists the session's global temporary tables, and binds each column as its type.

```csharp
var events = new DataTable("APP_EVENTS");
events.Columns.Add("NAME", typeof(string));
events.Columns.Add("CREATED_AT", typeof(DateTime));
events.Rows.Add("started", DateTime.UtcNow);
events.Rows.Add("stopped", DateTime.UtcNow);

dac.BulkInsert(events, BulkInsertOptions.Default, TimeSpan.FromMinutes(1));
```

- The table and column names must match the stored names exactly, because the builder quotes them. Columns are matched by name, in any order.
- Columns marked `DataColumn.AutoIncrement` are left for the database to fill, unless the options include `BulkInsertOptions.KeepIdentity`. An identity column declared `GENERATED ALWAYS` refuses kept values, and kept values do not advance the identity. Deleted rows are skipped.
- `Guid` values are written as their `Guid.ToByteArray()` bytes and `bool` values as `1` or `0` in number columns, as the builder's literals write them. `DateTimeOffset` values keep their offset in `TIMESTAMP WITH TIME ZONE` columns and their clock time in other time columns.
- The rows join the scope's transaction, or are inserted within a transaction of their own that commits only after every batch is written.
- The timeout limits the whole insert, rounded up to whole seconds, and zero means no limit. `MaintainForeignKeys` has no effect, because foreign keys are always checked.

## 🗂️ Schema and SQL dialect

`GetSchema()` reads the tables in `USER_TABLES`, with their columns, keys and triggers from `USER_TAB_COLUMNS`, `USER_CONS_COLUMNS`, `USER_CONSTRAINTS`, `ALL_CONS_COLUMNS` and `USER_TRIGGERS`. It describes the tables that the connected user owns, not views, other schemas or objects reached through grants, and it skips recycle-bin tables whose names begin with `BIN$`.

The result uses the shared `DBSchema` model of tables, columns, keys and trigger names. Column types carry their precision and scale or their length, such as `NUMBER(10,0)` or `RAW(16)`, so integer, Boolean and `Guid` columns read as those .NET types, with integer precisions mapped as the dialect table below describes, and the lengths of character columns count characters. Identity columns are detected from `IDENTITY_COLUMN`, sequence fields are not populated and cascading updates are always reported as false. A column in more than one unique or foreign key reports the first by name, and a foreign key may reference a table in another schema.

```csharp
var schema = dac.GetSchema();
foreach (var table in schema.Tables)
	Console.WriteLine(table.Name);
```

`OracleSQLBuilder` is implemented in the shared data project:

| Builder behavior | Implementation |
|---|---|
| Identifier quoting | Double quotes, unless the name already starts with one. Quoted names are case-sensitive. |
| Paging fragment | `OFFSET m ROWS FETCH FIRST n ROWS ONLY`, emitted after `ORDER BY`. It needs Oracle Database 12c or later. |
| Sequence expression | `sequence.NEXTVAL`. |
| Scalar value selection | `SelectValues` adds `FROM DUAL`. |
| Transaction SQL | `BeginTransaction` emits nothing, while `CommitTransaction` and `RollbackTransaction` emit `COMMIT` and `ROLLBACK`. Use `DACScope.BeginTransaction()` to start an ADO.NET transaction. |
| Generated identity expression | `GetLastIdentity(sequenceName)` emits `sequenceName.CURRVAL`, the session's last value of that sequence, and throws `ArgumentException` without a sequence name. For identity columns, use a provider command with `RETURNING ... INTO`. |
| Variables | `VariableName` emits `:name`. `DeclareVariable` and `AssignVariable` throw `NotSupportedException`. |
| Many-row inserts | `InsertMany` emits `INSERT ... SELECT ... FROM DUAL UNION ALL` statements of up to 500 rows each. |
| Insert of default values | `DefaultValues`, and therefore an `Insert` without values, throws `NotSupportedException`, because Oracle has no `DEFAULT VALUES` clause. |
| Temporary tables | `CreateTable` emits `CREATE GLOBAL TEMPORARY TABLE ... ON COMMIT PRESERVE ROWS`, so that rows last until the session ends, and `DropTable` truncates such a table before dropping it, because Oracle refuses to drop one that holds the session's rows. In-memory tables throw `NotSupportedException`. |
| Literals | `DateTime` values are `TIMESTAMP '...'` literals, and `DateTimeOffset` values add their offset, so neither depends on the session's date format. `Guid` and `byte[]` values are `HEXTORAW('...')` literals, with Guids in `Guid.ToByteArray()` byte order. |
| Column types | `ConvertTypeToSQLType` writes integers as `NUMBER(p)` of the width each type needs, such as `NUMBER(1)` for `bool` and `NUMBER(10)` for `int`, `decimal` as `NUMBER(19,4)`, `Guid` as `RAW(16)`, `DateTime` as `TIMESTAMP(3)` and `DateTimeOffset` as `TIMESTAMP(3) WITH TIME ZONE`. Unicode text is `NVARCHAR2` up to 2,000 characters and `NCLOB` beyond, other text is `VARCHAR2` up to 4,000 characters and `CLOB` beyond, and binary values are `RAW` up to 2,000 bytes and `BLOB` beyond. `ConvertSQLTypeToType` maps `NUMBER(p)` as ODP.NET reads it, to `short` up to 4 digits, `int` up to 9 and `long` up to 18, and to `decimal` beyond, apart from `NUMBER(1)`, which is `bool`. The integer types therefore read back one size wider, such as `int`'s `NUMBER(10)` as `long`, because a column that holds every value of a type also holds values beyond it. The other types read back as the same .NET type. The default length of 4,000 makes Unicode text `NCLOB`, which cannot be a key or be compared with `=`, so give searchable text a shorter length. |
| Auto-increment toggles | `EnableAutoIncrementID` and `DisableAutoIncrementID` emit nothing. |
| Statement terminator | None. Statements end with a line break, because ODP.NET runs one statement per command and rejects a trailing `;`. |

The builder quotes every name, and Oracle stores unquoted names in upper case. Pass builder table and column names in upper case for objects created without quotes.

A multi-statement `ToString()` script is therefore not one runnable command, so pass it to `ExecuteBatch`, which sends each statement separately. SQL that you pass to `ExecuteNonQuery`, `ExecuteScalar` and `ExecuteQuery` is sent as written, so leave out a trailing `;` there too, except at the end of a PL/SQL block.

`Insert`, `Update` and `Delete` render `ColumnValue` values as SQL literals rather than parameters, and `Insert` returns the affected-row count rather than a generated key.

## 🛠️ Database administration

`OracleDatabaseManager` adapts the shared manager contract to an existing Oracle service:

| Member | Behavior |
|---|---|
| `GenerateConnectionString(server, database, username, password, port)` | Maps `server` to `dataSource`, `database` to `serviceName` and `username` to `userId`. |
| `DatabaseExists(connectionString)` | Calls `Tools.Oracle.TestConnectionString`, which tests whether a connection opens rather than whether an application schema exists. |
| `CreateEmptyDatabase(connectionString)` | Throws `NotSupportedException`. |
| `DropDatabase(connectionString)` | Throws `NotSupportedException`. |
| `CreateApplicationDatabase(...)` | Throws `NotSupportedException`. |

`Tools.Oracle.TestConnectionString` returns `false` when the connection fails to open, and it gives no diagnostic detail. Provision the service, database users and application schema with Oracle's administration or migration tools. `Tools.Oracle` has no `CreateDatabase`, `DropDatabase` or `Exists` helpers.

## 🚧 Implementation boundaries

- `BulkInsert` binds the column types that `USER_TAB_COLUMNS` reports for character, number, Boolean, binary, date, time and interval columns, and throws `NotSupportedException` for other types, such as `XMLTYPE` or `JSON`.
- The DAC methods are synchronous and do not use the driver's asynchronous I/O. A caller that needs one off its own thread schedules it with `Task.Run`.
- The package supplies no ORM, schema generator or migration system.

## 🔗 Related projects and source

- [Sphere10.Framework.Data](../Sphere10.Framework.Data/README.md) — shared DAC contracts, scopes, SQL builders and schema types.
- [Sphere10.Framework](../Sphere10.Framework/README.md) — guards, logging and the transactional scope base classes.
- [Sphere10.Framework.Windows.Forms.Oracle](../Sphere10.Framework.Windows.Forms.Oracle/README.md) — Windows Forms connection editors for Oracle.
- [Sphere10.Framework.Data.NHibernate](../Sphere10.Framework.Data.NHibernate/README.md) — NHibernate integration for the shared data layer.
- [OracleDAC](OracleDAC.cs), [Tools.Oracle](OracleTool.cs), [OracleDatabaseManager](OracleDatabaseManager.cs) and the shared [OracleSQLBuilder](../Sphere10.Framework.Data/SQLBuilder/OracleSQLBuilder.cs) — provider and dialect implementation.

From the repository root:

```bash
dotnet build src/Sphere10.Framework.Data.Oracle/Sphere10.Framework.Data.Oracle.csproj -c Release
```

## 📄 License

Distributed under the [MIT license](https://opensource.org/license/mit). See the repository [LICENSE](../../LICENSE).
