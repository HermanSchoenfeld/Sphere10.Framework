// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Data;
using System.Linq;
using NUnit.Framework;
using Sphere10.Framework.NUnit;

namespace Sphere10.Framework.Data.Tests;

/// <summary>
/// Tests the SQLite provider's bulk insert, which runs one prepared INSERT per row, and its multi-statement InsertMany against a new database file per test.
/// </summary>
[TestFixture]
public class SqliteBulkInsertTests : DACTestFixture {
	private const string TableName = "BulkRows";
	private const string TableDDL = "CREATE TABLE BulkRows (ID INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, Amount INTEGER NULL)";

	/// <summary>Every row is inserted, and a DBNull value becomes a NULL.</summary>
	[Test]
	public void BulkInsert_InsertsEveryRow() {
		// Fill a table whose second row has no amount
		using var dac = EnterCreateBulkRowsDatabaseScope();
		var table = CreateRowsTable("Name", "Amount");
		table.Rows.Add("Ann", 1L);
		table.Rows.Add("Bob", DBNull.Value);

		// Insert it and read the rows back
		dac.BulkInsert(table, BulkInsertOptions.Default, TimeSpan.Zero);
		Assert.That(ReadRows(dac), Is.EqualTo(new[] { (1L, "Ann", (long?)1), (2L, "Bob", (long?)null) }));
	}

	/// <summary>Columns are matched to the database table's columns by name, not by position.</summary>
	[Test]
	public void BulkInsert_ColumnsInAnotherOrder_MapsThemByName() {
		// Fill a table whose columns are in the reverse order of the database table's
		using var dac = EnterCreateBulkRowsDatabaseScope();
		var table = CreateRowsTable("Amount", "Name");
		table.Rows.Add(7L, "Ann");

		// Insert it and read the row back
		dac.BulkInsert(table, BulkInsertOptions.Default, TimeSpan.Zero);
		Assert.That(ReadRows(dac), Is.EqualTo(new[] { (1L, "Ann", (long?)7) }));
	}

	/// <summary>The database numbers an auto-increment column, unless <see cref="BulkInsertOptions.KeepIdentity"/> writes the table's own values.</summary>
	[TestCase(BulkInsertOptions.Default, 1L, 2L)]
	[TestCase(BulkInsertOptions.KeepIdentity, 100L, 101L)]
	public void BulkInsert_AutoIncrementColumn_IsGeneratedUnlessIdentityIsKept(BulkInsertOptions options, long firstID, long secondID) {
		// Fill a table whose ID column numbers its rows from 100
		using var dac = EnterCreateBulkRowsDatabaseScope();
		var table = CreateRowsTable("ID", "Name", "Amount");
		table.Rows.Add(null, "Ann", 1L);
		table.Rows.Add(null, "Bob", 2L);

		// Insert it and read the IDs back
		dac.BulkInsert(table, options, TimeSpan.Zero);
		Assert.That(ReadRows(dac).Select(row => row.ID), Is.EqualTo(new[] { firstID, secondID }));
	}

	/// <summary>A deleted row is not inserted.</summary>
	[Test]
	public void BulkInsert_DeletedRow_IsSkipped() {
		// Fill a table and delete its second row
		using var dac = EnterCreateBulkRowsDatabaseScope();
		var table = CreateRowsTable("Name", "Amount");
		table.Rows.Add("Ann", 1L);
		table.Rows.Add("Bob", 2L);
		table.Rows.Add("Cid", 3L);
		table.AcceptChanges();
		table.Rows[1].Delete();

		// Insert it and read the names back
		dac.BulkInsert(table, BulkInsertOptions.Default, TimeSpan.Zero);
		Assert.That(ReadRows(dac).Select(row => row.Name), Is.EqualTo(new[] { "Ann", "Cid" }));
	}

	/// <summary>Within a scope's transaction, the insert joins it and rolls back with it.</summary>
	[Test]
	public void BulkInsert_WithinCallersTransaction_RollsBackWithIt() {
		// Fill a table of one row
		using var dac = EnterCreateBulkRowsDatabaseScope();
		var table = CreateRowsTable("Name", "Amount");
		table.Rows.Add("Ann", 1L);

		// The insert joins the scope's transaction, so its row is visible within it and gone once it rolls back
		using (var scope = dac.EnterScope()) {
			scope.BeginTransaction();
			dac.BulkInsert(table, BulkInsertOptions.Default, TimeSpan.Zero);
			Assert.That(dac.Count(TableName), Is.EqualTo(1));
			scope.Rollback();
		}
		Assert.That(dac.Count(TableName), Is.EqualTo(0));
	}

	/// <summary>When one row fails, no row is inserted.</summary>
	[Test]
	public void BulkInsert_RowFails_InsertsNoRows() {
		// Fill a table whose second row has no name, which the database table requires
		using var dac = EnterCreateBulkRowsDatabaseScope();
		var table = CreateRowsTable("Name", "Amount");
		table.Rows.Add("Ann", 1L);
		table.Rows.Add(DBNull.Value, 2L);

		// The insert throws and leaves the database table empty
		Assert.That(() => dac.BulkInsert(table, BulkInsertOptions.Default, TimeSpan.Zero), Throws.Exception);
		Assert.That(dac.Count(TableName), Is.EqualTo(0));
	}

	/// <summary>A table without rows inserts nothing, and does not throw.</summary>
	[Test]
	public void BulkInsert_NoRows_InsertsNothing() {
		// Insert an empty table
		using var dac = EnterCreateBulkRowsDatabaseScope();
		dac.BulkInsert(CreateRowsTable("Name", "Amount"), BulkInsertOptions.Default, TimeSpan.Zero);
		Assert.That(dac.Count(TableName), Is.EqualTo(0));
	}

	/// <summary>A table whose only columns are auto-increment ones has nothing to write, so the insert throws.</summary>
	[Test]
	public void BulkInsert_OnlyAutoIncrementColumns_Throws() {
		// Insert a table whose only column is the auto-increment ID
		using var dac = EnterCreateBulkRowsDatabaseScope();
		var table = CreateRowsTable("ID");
		table.Rows.Add(new object[] { null });
		Assert.That(() => dac.BulkInsert(table, BulkInsertOptions.Default, TimeSpan.Zero), Throws.ArgumentException);
	}

	/// <summary>When the timeout elapses, the insert throws a <see cref="TimeoutException"/> and leaves no rows.</summary>
	[Test]
	public void BulkInsert_TimeoutElapses_ThrowsAndInsertsNoRows() {
		// Fill a table of 1000 rows
		using var dac = EnterCreateBulkRowsDatabaseScope();
		var table = CreateRowsTable("Name", "Amount");
		foreach (var index in Enumerable.Range(1, 1000))
			table.Rows.Add($"Row {index}", (long)index);

		// Insert it with a timeout of one tick, which elapses before the insert ends
		Assert.That(() => dac.BulkInsert(table, BulkInsertOptions.Default, TimeSpan.FromTicks(1)), Throws.TypeOf<TimeoutException>());
		Assert.That(dac.Count(TableName), Is.EqualTo(0));
	}

	/// <summary>
	/// A <see cref="DateTime"/> is stored as the builder's literal writes it, with three fractional digits, so a select by that literal finds the row.
	/// </summary>
	[TestCase(0)]
	[TestCase(250)]
	public void BulkInsert_DateTime_IsStoredAsTheBuildersLiteral(int milliseconds) {
		// Insert a time whose milliseconds end in zeros, which the driver's own format leaves out
		using var dac = EnterCreateEmptyDatabaseScope(DBMSType.Sqlite);
		dac.ExecuteNonQuery("CREATE TABLE Events (ID INTEGER PRIMARY KEY AUTOINCREMENT, At DATETIME NOT NULL)");
		var at = new DateTime(2026, 12, 22, 10, 30, 15, milliseconds);
		var table = new DataTable("Events");
		table.Columns.Add("At", typeof(DateTime));
		table.Rows.Add(at);
		dac.BulkInsert(table, BulkInsertOptions.Default, TimeSpan.Zero);

		// Select the row by the builder's literal of the same time, and read the time back unchanged
		var literal = dac.CreateSQLBuilder().Literal(at).ToString();
		Assert.That(dac.ExecuteScalar<long>($"SELECT COUNT(*) FROM Events WHERE At = {literal}"), Is.EqualTo(1));
		Assert.That(dac.ExecuteScalar<DateTime>("SELECT At FROM Events"), Is.EqualTo(at));
	}

	/// <summary>InsertMany splits more rows than one statement holds into several statements, and a batch runs them all.</summary>
	[Test]
	public void InsertMany_MoreRowsThanOneStatementHolds_InsertsEveryRow() {
		// Build and run an insert of 1201 rows
		using var dac = EnterCreateBulkRowsDatabaseScope();
		var builder = dac.CreateSQLBuilder();
		builder.InsertMany(TableName, new[] { "Name", "Amount" }, Enumerable.Range(1, 1201).Select(index => new object[] { $"Row {index}", index }));
		dac.ExecuteBatch(builder);
		Assert.That(dac.Count(TableName), Is.EqualTo(1201));
	}

	/// <summary>Creates an empty SQLite database with the BulkRows table, which disposing the returned DAC deletes.</summary>
	private UnitTestDAC EnterCreateBulkRowsDatabaseScope() {
		// Drop the new database if its table cannot be created
		var dac = EnterCreateEmptyDatabaseScope(DBMSType.Sqlite);
		try {
			dac.ExecuteNonQuery(TableDDL);
			return dac;
		} catch {
			dac.Dispose();
			throw;
		}
	}

	/// <summary>A table of the given columns under the database table's name, with no rows.</summary>
	private static DataTable CreateRowsTable(params string[] columnNames) {
		// Each column has the type of the database column of the same name, and the ID column numbers new rows from 100
		var table = new DataTable(TableName);
		foreach (var columnName in columnNames)
			table.Columns.Add(
				columnName switch {
					"ID" => new DataColumn(columnName, typeof(long)) { AutoIncrement = true, AutoIncrementSeed = 100 },
					"Name" => new DataColumn(columnName, typeof(string)),
					_ => new DataColumn(columnName, typeof(long))
				}
			);
		return table;
	}

	/// <summary>The database table's rows in ID order.</summary>
	private static (long ID, string Name, long? Amount)[] ReadRows(IDAC dac)
		=> dac.Select(TableName, new[] { "ID", "Name", "Amount" }, orderByClause: "ID")
			.Rows
			.Cast<DataRow>()
			.Select(row => (row.Get<long>("ID"), row.Get<string>("Name"), row.Get<long?>("Amount")))
			.ToArray();
}
