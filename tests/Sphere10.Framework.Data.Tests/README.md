# Sphere10.Framework.Data.Tests

NUnit tests for the data-access library: `IDAC` scopes and transactions, the SQLite and SQL Server providers, SQL builder dialects and bulk inserts, the CSV, `DataSet`, object-text and XML helpers, the NHibernate integration, the durable workflows and the forms. The project references [Sphere10.Framework.Data](../../src/Sphere10.Framework.Data/README.md), [Sphere10.Framework.Data.NHibernate](../../src/Sphere10.Framework.Data.NHibernate/README.md) and [Sphere10.Framework.NUnit.DB](../../src/Sphere10.Framework.NUnit.DB/README.md), whose `DACTestFixture` creates a temporary database for each database-backed case.

## Run the tests

Run these commands from the repository root with the .NET 10 SDK and the .NET 8 and 9 runtimes. The project targets `net8.0`, `net9.0` and `net10.0`, and a machine with a .NET 11 SDK also builds and runs `net11.0`. Add `-f net10.0` to run one target.

```powershell
dotnet test tests/Sphere10.Framework.Data.Tests/Sphere10.Framework.Data.Tests.csproj -c Release -p:BuildRevision=0
```

Run the connection-scope and transaction fixtures:

```powershell
dotnet test tests/Sphere10.Framework.Data.Tests/Sphere10.Framework.Data.Tests.csproj -c Release -p:BuildRevision=0 --filter "FullyQualifiedName~DACScopeTests|FullyQualifiedName~TransactionScopeCompatibilityTests"
```

Run the SQLite fixtures only:

```powershell
dotnet test tests/Sphere10.Framework.Data.Tests/Sphere10.Framework.Data.Tests.csproj -c Release -p:BuildRevision=0 --filter "FullyQualifiedName~Sqlite"
```

Run the SQL Server insert fixture, which needs a server as described below:

```powershell
dotnet test tests/Sphere10.Framework.Data.Tests/Sphere10.Framework.Data.Tests.csproj -c Release -p:BuildRevision=0 --filter "FullyQualifiedName~MSSQLInsertTests"
```

Run the forms fixtures:

```powershell
dotnet test tests/Sphere10.Framework.Data.Tests/Sphere10.Framework.Data.Tests.csproj -c Release -p:BuildRevision=0 --filter "FullyQualifiedName~Sphere10.Framework.Data.Tests.Forms"
```

## Requirements

The default run needs no database server. `DACTestFixture.DBMS` currently supplies only `DBMSType.Sqlite`, so database-backed cases create and drop temporary SQLite files. `MSSQLToolTest` is ignored by default. When it is enabled, it needs a SQL Server instance on `localhost` that accepts the `sa` login.

`MSSQLInsertTests` is `[Explicit]` and in the `SQLServer` category, so it runs only when a filter selects it. It creates and drops a database on the server that `SPHERE10_TEST_MSSQL_SERVER` names, or on `localhost`, and signs in with `SPHERE10_TEST_MSSQL_USER` and `SPHERE10_TEST_MSSQL_PASSWORD`, or with Windows authentication when no user is set. The login must be allowed to create databases. To keep the database files out of the instance's default folders, set `SPHERE10_TEST_MSSQL_DATA_PATH` to a folder on the server that the SQL Server service can write to.

## Contents

### Project root

Fixtures for the core data-access library and its providers.

| Fixture | Purpose |
| --- | --- |
| [BoundDataViewEventTests](BoundDataViewEventTests.cs) | Typed `DataRow` deletion notifications, binding subscribers, row replacement and detachment on disposal of `BoundDataView`. |
| [CsvExportTests](CsvExportTests.cs) | CSV export framing, escaping of structural characters, multi-character delimiters, culture formatting and zero-column tables. |
| [CsvReaderDisposalTests](CsvReaderDisposalTests.cs) | A closed CSV data reader rejects reads, navigation and field access. |
| [DACDecoratorEventTests](DACDecoratorEventTests.cs) | `IDAC` decorators forward execution events with the original sender and SQL, and unsubscribe correctly. |
| [DACBaseTests](DACBaseTests.cs) | `GetSchema` reading the text 0 and 1 flags that the Firebird, MySQL, PostgreSQL and Oracle providers return, through a SQLite DAC that reports them that way, and the bulk-insert timeout's rounding and clamping. |
| [DACScopeTests](DACScopeTests.cs) | Connection reuse across nested and asynchronous scopes, commit, rollback and nested or consecutive transactions. |
| [DACTests](DACTests.cs) | Basic row insertion through a temporary database. |
| [DataAccessScopeDisposalTests](DataAccessScopeDisposalTests.cs) | NHibernate `DataAccessScope` asynchronous disposal and close or flush failures. |
| [DecimalColumnTypeTests](DecimalColumnTypeTests.cs) | NHibernate's `DecimalColumnConvention` leaves existing decimal column definitions unchanged, and `DecimalColumnType` reads SQLite `NUMERIC` values back exactly. |
| [ExtractedDataSetTests](ExtractedDataSetTests.cs) | Binary and XML `DataSet` stream formats, legacy namespace reading, subset schemas, truncation errors and `BoundDataView` editing. |
| [MSSQLInsertTests](MSSQLInsertTests.cs) | `InsertMany` beyond 1,000 rows, `BulkInsert` with ordinary, sub-second and maximum timeouts, and a temporary `DropTable` that leaves the persistent table of the same name, against a live SQL Server (explicit). |
| [MSSQLProviderCompatibilityTests](MSSQLProviderCompatibilityTests.cs) | SQL Server connection strings, Entra authentication providers, encryption defaults, application intent and network library prefixes, without opening a connection. |
| [MSSQLToolTest](MSSQLToolTest.cs) | `Tools.MSSQL` database existence, creation and drop against a live server (ignored by default). |
| [MySQLBuilderTests](MySQLBuilderTests.cs) | MySQL builder output for many-row inserts, literals, default values, variables, `FROM DUAL`, temporary tables and type mapping in both directions. |
| [ObjectTextFormatterScopeTests](ObjectTextFormatterScopeTests.cs) | A scope makes its formatter current for the static `ObjectTextFormatter` methods and restores the replaced one when it ends. |
| [ObjectTextFormatterTests](ObjectTextFormatterTests.cs) | One object-graph description written as Markdown, plain text, CSV, XML, JSON and a flat single line, with escaping, missing values, cycles and token filling. |
| [OracleSQLBuilderTests](OracleSQLBuilderTests.cs) | Oracle builder output for `UNION ALL` inserts, `FROM DUAL` selects, literals, `CURRVAL`, temporary tables and type mapping in both directions. |
| [PostgreSQLBuilderTests](PostgreSQLBuilderTests.cs) | PostgreSQL builder output for many-row inserts, literals, temporary tables and type mapping in both directions. |
| [SQLBuilderDialectTests](SQLBuilderDialectTests.cs) | Paging, `DISTINCT`, binary literals and statement terminators in the Firebird, SQL Server, MySQL, PostgreSQL and Oracle builders, with Firebird `RDB$DATABASE` selects, variable declarations and type names, and SQL Server many-row inserts and `DropTable` names by table type. |
| [SQLLiteralTests](SQLLiteralTests.cs) | SQL literals of numbers, dates, times and enums, and values in a builder's placeholders, written the same in every dialect under cultures with a decimal comma, another minus sign or another calendar, and `DataRow` values read as another type converted the same way. |
| [SqliteBulkInsertTests](SqliteBulkInsertTests.cs) | SQLite `BulkInsert` column matching, identity values, `DateTime` values that match the builder's literals, transactions, failed rows and timeouts, and `InsertMany` beyond one 500-row statement. |
| [SqliteDACTests](SqliteDACTests.cs) | SQLite connections, `Guid` round trips and schema text lengths against an embedded test database. |
| [SqliteSQLBuilderTests](SqliteSQLBuilderTests.cs) | `CAST` emission through the `ISQLBuilder` interface. |
| [SqliteToolTest](SqliteToolTest.cs) | `Tools.Sqlite` existence, creation options, passwords, page sizes, drop and connection-string creation. |
| [TestTables](Tables.cs) | Shared `TableSpecification` definitions used by the database and builder fixtures (helper, not a fixture). |
| [TransactionScopeCompatibilityTests](TransactionScopeCompatibilityTests.cs) | `System.Transactions.TransactionScope` with automatic and manual enlistment, mixed scopes and enlistment errors. |
| [VeryLargeSQLBuilderTests](VeryLargeSQLBuilderTests.cs) | `VeryLargeSQLBuilder` statements beyond one script page swap out and read back in order. |

### Json

JSON serializer tests.

| Fixture | Purpose |
| --- | --- |
| [Sphere10FrameworkJsonSerializerTests](Json/Sphere10JsonSerializerTests.cs) | `Sphere10FrameworkJsonSerializer` serializes `null` as the JSON literal. |

### Resources

[TestDatabase.db3](Resources/TestDatabase.db3) is the SQLite database embedded through `Properties/Resource.resx` and copied out by `SqliteDACTests`. The folder contains no fixtures.

### Workflow

The workflow fixtures, moved from the former Sphere10.Framework.Workflow.Tests. `FixtureState` keeps the namespace
`Sphere10.Framework.Workflow.Tests`, because the stored files of `Workflow/Fixtures/workflows-build1` name it. Run them with
`--filter "FullyQualifiedName~Sphere10.Framework.Data.Tests.Workflow"`.

| Fixture | Purpose |
| --- | --- |
| [WorkflowBuilderTests](Workflow/WorkflowBuilderTests.cs) | What the workflow builder records and what `Build` rejects. |
| [WorkflowEngineTests](Workflow/WorkflowEngineTests.cs) | The units of work of a start and of a step of Main, one verb and one step result at a time. |
| [WorkflowTriggerTests](Workflow/WorkflowTriggerTests.cs) | The unit of work of a trigger: its block, the While rule and a step's own handling of a trigger. |
| [SubscriptionDemoTests](Workflow/SubscriptionDemoTests.cs) | The subscription workflow of the design demo from start to end, left alone and cancelled by each of its two triggers. |
| [WorkflowOrchestratorTests](Workflow/WorkflowOrchestratorTests.cs) | Workflows on an orchestrator over a folder: starts, steps, triggers, failures with their rollback, the schedule, and what the folder holds afterwards. |
| [WorkflowConcurrencyTests](Workflow/WorkflowConcurrencyTests.cs) | Several instances side by side, calls while a step runs, starts while the orchestrator starts or stops, and what a blocking step or trigger leaves running. |
| [WorkflowStoreTests](Workflow/WorkflowStoreTests.cs) | The instance files: their names, what a start makes of files an interrupted process, another build or damage left, and what decides whether a unit of work happened. |
| [WorkflowScheduleTests](Workflow/WorkflowScheduleTests.cs) | The scheduler's Object Space: a job for exactly the sleeping instances, a start that trusts it, and its rebuilding when lost, damaged or behind. |
| [FixtureStoreTests](Workflow/FixtureStoreTests.cs) | Opens and continues `Workflow/Fixtures/workflows-build1`, a folder written by the Sphere10.Framework.Workflow package, so a build that can no longer read it fails. |
| [StatelessBehaviourTests](Workflow/StatelessBehaviourTests.cs) | Pins the Stateless behaviours the engine leans on, so a package upgrade that changes one fails here. |

### Xml

XML serialization tests.

| Fixture | Purpose |
| --- | --- |
| [XmlSerializerTests](Xml/XmlSerializerTests.cs) | Plain and deep round trips through `XmlSerializer` as text and as files, and `Tools.Xml` forwarding to it. |

[SchedulerXmlSerializerTest.cs](Xml/SchedulerXmlSerializerTest.cs) contains a commented-out scheduler serialization fixture. It compiles to no test.
