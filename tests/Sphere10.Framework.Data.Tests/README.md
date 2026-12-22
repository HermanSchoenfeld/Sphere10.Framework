# Sphere10.Framework.Data.Tests

NUnit tests for the data-access library: `IDAC` scopes and transactions, the SQLite and SQL Server providers, SQL builder dialects and bulk inserts, the CSV, `DataSet`, object-text and XML helpers, and the NHibernate integration. The project references [Sphere10.Framework.Data](../../src/Sphere10.Framework.Data/README.md), [Sphere10.Framework.Data.NHibernate](../../src/Sphere10.Framework.Data.NHibernate/README.md) and [Sphere10.Framework.NUnit.DB](../../src/Sphere10.Framework.NUnit.DB/README.md), whose `DACTestFixture` creates a temporary database for each database-backed case.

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
| [DACScopeTests](DACScopeTests.cs) | Connection reuse across nested and asynchronous scopes, commit, rollback and nested or consecutive transactions. |
| [DACTests](DACTests.cs) | Basic row insertion through a temporary database. |
| [DataAccessScopeDisposalTests](DataAccessScopeDisposalTests.cs) | NHibernate `DataAccessScope` asynchronous disposal and close or flush failures. |
| [DecimalColumnTypeTests](DecimalColumnTypeTests.cs) | NHibernate's `DecimalColumnConvention` leaves existing decimal column definitions unchanged, and `DecimalColumnType` reads SQLite `NUMERIC` values back exactly. |
| [ExtractedDataSetTests](ExtractedDataSetTests.cs) | Binary and XML `DataSet` stream formats, legacy namespace reading, subset schemas, truncation errors and `BoundDataView` editing. |
| [MSSQLInsertTests](MSSQLInsertTests.cs) | `InsertMany` beyond 1,000 rows, `BulkInsert`, and a temporary `DropTable` that leaves the persistent table of the same name, against a live SQL Server (explicit). |
| [MSSQLProviderCompatibilityTests](MSSQLProviderCompatibilityTests.cs) | SQL Server connection strings, Entra authentication providers, encryption defaults, application intent and network library prefixes, without opening a connection. |
| [MSSQLToolTest](MSSQLToolTest.cs) | `Tools.MSSQL` database existence, creation and drop against a live server (ignored by default). |
| [MySQLBuilderTests](MySQLBuilderTests.cs) | MySQL builder output for many-row inserts, literals, default values, variables, `FROM DUAL`, temporary tables and type mapping in both directions. |
| [ObjectTextFormatterScopeTests](ObjectTextFormatterScopeTests.cs) | A scope makes its formatter current for the static `ObjectTextFormatter` methods and restores the replaced one when it ends. |
| [ObjectTextFormatterTests](ObjectTextFormatterTests.cs) | One object-graph description written as Markdown, plain text, CSV, XML, JSON and a flat single line, with escaping, missing values, cycles and token filling. |
| [OracleSQLBuilderTests](OracleSQLBuilderTests.cs) | Oracle builder output for `UNION ALL` inserts, `FROM DUAL` selects, literals, `CURRVAL`, temporary tables and type mapping in both directions. |
| [PostgreSQLBuilderTests](PostgreSQLBuilderTests.cs) | PostgreSQL builder output for many-row inserts, literals, temporary tables and type mapping in both directions. |
| [SQLBuilderDialectTests](SQLBuilderDialectTests.cs) | Paging, `DISTINCT`, binary literals and statement terminators in the Firebird, SQL Server, MySQL, PostgreSQL and Oracle builders, with Firebird `RDB$DATABASE` selects, variable declarations and type names, and SQL Server many-row inserts and `DropTable` names by table type. |
| [SqliteBulkInsertTests](SqliteBulkInsertTests.cs) | SQLite `BulkInsert` column matching, identity values, transactions, failed rows and timeouts, and `InsertMany` beyond one 500-row statement. |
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

### Xml

XML serialization tests.

| Fixture | Purpose |
| --- | --- |
| [XmlSerializerTests](Xml/XmlSerializerTests.cs) | Plain and deep round trips through `XmlSerializer` as text and as files, and `Tools.Xml` forwarding to it. |

[SchedulerXmlSerializerTest.cs](Xml/SchedulerXmlSerializerTest.cs) contains a commented-out scheduler serialization fixture. It compiles to no test.
