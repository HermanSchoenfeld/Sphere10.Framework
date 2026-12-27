// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Data;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Sphere10.Framework.Data.Tests;

/// <summary>
/// Tests InsertMany, BulkInsert and DropTable against a SQL Server database that the fixture creates and drops. The server is SPHERE10_TEST_MSSQL_SERVER, or
/// localhost, and the fixture signs in with SPHERE10_TEST_MSSQL_USER and SPHERE10_TEST_MSSQL_PASSWORD, or with Windows authentication when no user is set.
/// SPHERE10_TEST_MSSQL_DATA_PATH, when set, names a folder on the server for the database's files instead of the instance's default folders.
/// </summary>
[TestFixture]
[Explicit("Needs a SQL Server instance that the configured login can create databases on")]
[Category("SQLServer")]
public class MSSQLInsertTests {
	private const string ServerVariable = "SPHERE10_TEST_MSSQL_SERVER";
	private const string UserVariable = "SPHERE10_TEST_MSSQL_USER";
	private const string PasswordVariable = "SPHERE10_TEST_MSSQL_PASSWORD";
	private const string DataPathVariable = "SPHERE10_TEST_MSSQL_DATA_PATH";
	private const string DefaultServer = "localhost";
	private string _server;
	private string _user;
	private string _password;
	private string _databaseName;
	private IDAC _dac;

	/// <summary>Whether the fixture signs in with Windows authentication, which it does when no user is set.</summary>
	private bool UseIntegratedSecurity => string.IsNullOrEmpty(_user);

	/// <summary>Creates the database that the tests share, and opens it.</summary>
	[OneTimeSetUp]
	public void CreateDatabase() {
		// Read the server and login, falling back to the local default instance and Windows authentication
		var server = Environment.GetEnvironmentVariable(ServerVariable);
		_server = string.IsNullOrWhiteSpace(server) ? DefaultServer : server;
		_user = Environment.GetEnvironmentVariable(UserVariable);
		_password = Environment.GetEnvironmentVariable(PasswordVariable);

		// Create a database of a new name in the instance's default folders, or in the configured folder
		var databaseName = "Sphere10Test" + Guid.NewGuid().ToStrictAlphaString();
		var dataPath = Environment.GetEnvironmentVariable(DataPathVariable);
		if (string.IsNullOrWhiteSpace(dataPath))
			Tools.MSSQL.CreateDatabase(_server, databaseName, _user, _password, UseIntegratedSecurity);
		else {
			// The test process creates the folder, so the server runs on this machine, and its service account must be able to write to the folder
			Directory.CreateDirectory(dataPath);
			var master = Tools.MSSQL.Open(_server, "master", _user, _password, UseIntegratedSecurity);
			var builder = master.CreateSQLBuilder();
			builder
				.Emit("CREATE DATABASE ").ObjectName(databaseName)
				.Emit(" ON (NAME = ").ObjectName(databaseName).Emit(", FILENAME = ").Literal(Path.Combine(dataPath, databaseName + ".mdf"))
				.Emit(") LOG ON (NAME = ").ObjectName(databaseName + "_log").Emit(", FILENAME = ").Literal(Path.Combine(dataPath, databaseName + "_log.ldf"))
				.Emit(")");
			master.ExecuteNonQuery(builder.ToString());
		}

		// Record the name, so that the fixture drops the database, and open it
		_databaseName = databaseName;
		_dac = Tools.MSSQL.Open(_server, _databaseName, _user, _password, UseIntegratedSecurity);
	}

	/// <summary>Drops the database, if the fixture created it.</summary>
	[OneTimeTearDown]
	public void DropDatabase() {
		// The name is recorded only once the database exists
		if (_databaseName != null)
			Tools.MSSQL.DropDatabase(_server, _databaseName, _user, _password, UseIntegratedSecurity, throwIfNotExists: false);
	}

	/// <summary>InsertMany splits 2500 rows into statements of at most 1000 rows, the most a VALUES clause takes, and a batch inserts them all.</summary>
	[Test]
	public void InsertMany_MoreThan1000Rows_InsertsEveryRow() {
		// Build and run an insert of 2500 rows
		const string tableName = "InsertManyRows";
		CreateRowsTable(tableName);
		var builder = _dac.CreateSQLBuilder();
		builder.InsertMany(tableName, new[] { "Name", "Amount" }, Enumerable.Range(1, 2500).Select(index => new object[] { $"Row {index}", index }));
		_dac.ExecuteBatch(builder);

		// Every row arrived with its amount
		Assert.That(_dac.Count(tableName), Is.EqualTo(2500));
		Assert.That(
			_dac.ExecuteScalar<long>($"SELECT SUM(CAST([Amount] AS BIGINT)) FROM [{tableName}]"),
			Is.EqualTo(Enumerable.Range(1, 2500).Sum(index => (long)index))
		);
	}

	/// <summary>BulkInsert writes every row, and the server numbers the identity column.</summary>
	[Test]
	public void BulkInsert_ColumnsInTableOrder_InsertsEveryRow() {
		// Fill a table whose columns are in the database table's order, which the SQL Server bulk insert needs because it maps columns by position
		const string tableName = "BulkRows";
		CreateRowsTable(tableName);
		var table = new DataTable(tableName);
		table.Columns.Add(new DataColumn("ID", typeof(int)) { AutoIncrement = true, AutoIncrementSeed = 100 });
		table.Columns.Add("Name", typeof(string));
		table.Columns.Add("Amount", typeof(int));
		table.Rows.Add(null, "Ann", 1);
		table.Rows.Add(null, "Bob", DBNull.Value);

		// Insert it and read the rows back, with the IDs that the server gave them
		_dac.BulkInsert(table, BulkInsertOptions.Default, TimeSpan.FromSeconds(30));
		var rows = _dac
			.Select(tableName, new[] { "ID", "Name", "Amount" }, orderByClause: "ID")
			.Rows
			.Cast<DataRow>()
			.Select(row => (row.Get<int>("ID"), row.Get<string>("Name"), row.Get<int?>("Amount")));
		Assert.That(rows, Is.EqualTo(new[] { (1, "Ann", (int?)1), (2, "Bob", (int?)null) }));
	}

	/// <summary>The longest timeout, and one under a second, are passed to SqlBulkCopy as whole seconds it accepts, and every row is written.</summary>
	[TestCase(long.MaxValue)]
	[TestCase(4000000L)]
	public void BulkInsert_LongestOrSubSecondTimeout_InsertsEveryRow(long timeoutTicks) {
		// Fill a table of two rows in the database table's column order, with a database table of its own for each case, since the cases share a database
		var tableName = $"TimeoutRows{timeoutTicks}";
		CreateRowsTable(tableName);
		var table = new DataTable(tableName);
		table.Columns.Add(new DataColumn("ID", typeof(int)) { AutoIncrement = true });
		table.Columns.Add("Name", typeof(string));
		table.Columns.Add("Amount", typeof(int));
		table.Rows.Add(null, "Ann", 1);
		table.Rows.Add(null, "Bob", 2);

		// Insert it with the timeout, which rounds up to at least one second and at most int.MaxValue seconds
		_dac.BulkInsert(table, BulkInsertOptions.Default, TimeSpan.FromTicks(timeoutTicks));
		Assert.That(_dac.Count(tableName), Is.EqualTo(2));
	}

	/// <summary>Dropping a temporary table drops it and leaves the persistent table of the same name.</summary>
	[Test]
	public void DropTable_Temporary_LeavesThePersistentTableOfTheSameName() {
		// Create a persistent table, then a temporary table of the same name, which lasts as long as the scope's connection. The builder's scripts
		// separate DDL with GO, so ExecuteBatch runs them
		const string temporaryTableExists = "SELECT CASE WHEN OBJECT_ID('tempdb..#Users') IS NULL THEN 0 ELSE 1 END";
		CreateRowsTable("Users");
		using var scope = _dac.EnterScope();
		_dac.ExecuteBatch(_dac.CreateSQLBuilder().CreateTable(TestTables.Users(TableType.Temporary)));
		Assert.That(_dac.ExecuteScalar<int>(temporaryTableExists), Is.EqualTo(1));

		// Drop the temporary table, after which the persistent one remains
		_dac.ExecuteBatch(_dac.CreateSQLBuilder().DropTable("Users", TableType.Temporary));
		Assert.That(_dac.ExecuteScalar<int>(temporaryTableExists), Is.EqualTo(0));
		Assert.That(_dac.ExecuteScalar<int>("SELECT COUNT(*) FROM sys.tables WHERE [name] = 'Users'"), Is.EqualTo(1));
	}

	/// <summary>Creates a table with an identity ID, a required name and an optional amount.</summary>
	private void CreateRowsTable(string tableName)
		=> _dac.ExecuteNonQuery($"CREATE TABLE [{tableName}] ([ID] INT IDENTITY(1,1) PRIMARY KEY, [Name] NVARCHAR(50) NOT NULL, [Amount] INT NULL)");
}
