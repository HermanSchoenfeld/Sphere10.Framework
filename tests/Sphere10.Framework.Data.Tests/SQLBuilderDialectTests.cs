// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Sphere10.Framework.Data.Tests;

/// <summary>
/// The SQL text that each dialect emits for paging, literals, statement ends, identity inserts and multi-row inserts, and the Firebird type mapping,
/// checked without a database.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class SQLBuilderDialectTests {

	/// <summary>A Firebird SELECT of values names RDB$DATABASE before its WHERE clause.</summary>
	[Test]
	public void Firebird_SelectValues_SelectsFromRdbDatabase() {
		// Select a value under a condition
		var builder = new FirebirdSQLBuilder();
		builder.SelectValues(new object[] { 1 }, "1 = 1");
		Assert.That(builder.ToString(), Is.EqualTo("SELECT 1 FROM RDB$DATABASE WHERE 1 = 1"));
	}

	/// <summary>A Firebird variable declaration is counted, as every dialect counts its declarations.</summary>
	[Test]
	public void Firebird_DeclareVariable_CountsTheDeclaration() {
		// Declare one variable
		var builder = new FirebirdSQLBuilder();
		builder.DeclareVariable("Total", typeof(int));
		Assert.That(builder.VariableDeclarationCount, Is.EqualTo(1));
	}

	/// <summary>The schema's INT64 and the column definition's BIGINT both map to <see cref="long"/>, and BOOLEAN maps to <see cref="bool"/>.</summary>
	[TestCase("INT64", typeof(long))]
	[TestCase("BIGINT", typeof(long))]
	[TestCase("BOOLEAN", typeof(bool))]
	public void Firebird_ConvertSQLTypeToType_MapsSchemaAndDefinitionNames(string sqlType, Type expected)
		=> Assert.That(new FirebirdSQLBuilder().ConvertSQLTypeToType(sqlType, null), Is.EqualTo(expected));

	/// <summary>The Firebird column type of each .NET type maps back to that type.</summary>
	[TestCase(typeof(string))]
	[TestCase(typeof(Guid))]
	[TestCase(typeof(short))]
	[TestCase(typeof(int))]
	[TestCase(typeof(long))]
	[TestCase(typeof(decimal))]
	[TestCase(typeof(float))]
	[TestCase(typeof(double))]
	[TestCase(typeof(DateTime))]
	[TestCase(typeof(byte[]))]
	public void Firebird_ConvertTypeToSQLType_ReadsBackAsTheSameType(Type type) {
		// Map the type to a column type and back
		var builder = new FirebirdSQLBuilder();
		var sqlType = builder.ConvertTypeToSQLType(type);
		Assert.That(builder.ConvertSQLTypeToType(sqlType, null), Is.EqualTo(type));
	}

	/// <summary>SQL Server's InsertMany puts the rows in one multi-row INSERT ... VALUES statement.</summary>
	[Test]
	public void MSSQL_InsertMany_EmitsOneMultiRowValuesStatement() {
		// Insert two rows
		var builder = new MSSQLBuilder();
		builder.InsertMany("Users", new[] { "ID", "Name" }, new[] { new object[] { 1, "Ann" }, new object[] { 2, "Bob" } });
		Assert.That(builder.ToString().Replace(Environment.NewLine, "\n"), Is.EqualTo("INSERT INTO [Users]([ID], [Name]) VALUES\n(1, 'Ann'), \n(2, 'Bob');\n"));
	}

	/// <summary>SQL Server's DropTable names the table as CreateTable does for its type, so a temporary drop never reaches the persistent table.</summary>
	[TestCase(TableType.Persistent, "[Users]")]
	[TestCase(TableType.Temporary, "[#Users]")]
	[TestCase(TableType.InMemory, "[@Users]")]
	public void MSSQL_DropTable_NamesTheTableOfItsType(TableType tableType, string expectedName) {
		// Drop the table
		var builder = new MSSQLBuilder();
		builder.DropTable("Users", tableType);
		Assert.That(builder.ToString().Trim(), Is.EqualTo($"DROP TABLE {expectedName};"));
	}

	/// <summary>SQL Server's InsertMany starts a new statement after every 1000 rows, the most a VALUES clause takes.</summary>
	[Test]
	public void MSSQL_InsertMany_MoreThan1000Rows_EmitsAStatementPer1000Rows() {
		// Insert one row more than a statement holds
		var builder = new MSSQLBuilder();
		builder.InsertMany("Users", new[] { "ID" }, Enumerable.Range(1, 1001).Select(id => new object[] { id }));
		Assert.That(Regex.Matches(builder.ToString(), "INSERT INTO").Count, Is.EqualTo(2));
	}

	[Test]
	public void Firebird_SelectWithLimitAndOffset_EmitsFirstAndSkipBeforeDistinct() {
		var builder = new FirebirdSQLBuilder();

		builder.Select("USERS", columns: new object[] { "NAME" }, distinct: true, limit: 10, offset: 20);

		Assert.That(builder.ToString(), Is.EqualTo("SELECT FIRST 10 SKIP 20 DISTINCT \"NAME\" FROM \"USERS\""));
	}

	[Test]
	public void Firebird_ByteArrayLiteral_EmitsBinaryStringLiteral() {
		var builder = new FirebirdSQLBuilder();

		builder.Literal(new byte[] { 0x0A, 0xFF });

		Assert.That(builder.ToString(), Is.EqualTo("X'0AFF'").IgnoreCase);
	}

	[Test]
	public void MSSQL_SelectWithDistinctAndLimit_EmitsTopAfterDistinct() {
		var builder = new MSSQLBuilder();

		builder.Select("Users", columns: new object[] { "Name" }, distinct: true, limit: 10, orderByClause: "Name");

		Assert.That(builder.ToString(), Is.EqualTo("SELECT DISTINCT TOP 10 [Name] FROM [Users] ORDER BY Name"));
	}

	[TestCase(true, "ON")]
	[TestCase(false, "OFF")]
	public void MSSQL_AutoIncrementToggle_ChecksTheGivenTable(bool disable, string setting) {
		var builder = new MSSQLBuilder();

		if (disable)
			builder.DisableAutoIncrementID("Users");
		else
			builder.EnableAutoIncrementID("Users");

		Assert.That(builder.ToString().Trim(), Is.EqualTo($"IF EXISTS (SELECT 1 FROM sys.columns WHERE [object_id] = object_id('[Users]') AND is_identity = 1) SET IDENTITY_INSERT [Users] {setting};"));
	}

	[Test]
	public void MySQL_SelectWithLimitAndOffset_EmitsPagingAfterOrderBy() {
		var builder = new MySQLBuilder();

		builder.Select("Users", columns: new object[] { "Name" }, distinct: true, limit: 10, offset: 20, orderByClause: "Name");

		Assert.That(builder.ToString(), Is.EqualTo("SELECT DISTINCT `Name` FROM `Users` ORDER BY Name LIMIT 10 OFFSET 20"));
	}

	[Test]
	public void PostgreSQL_SelectWithLimitAndOffset_EmitsPagingAfterOrderBy() {
		var builder = new PostgreSQLBuilder();

		builder.Select("Users", columns: new object[] { "Name" }, limit: 10, offset: 20, orderByClause: "Name");

		Assert.That(builder.ToString(), Is.EqualTo("SELECT \"Name\" FROM \"Users\" ORDER BY Name LIMIT 10 OFFSET 20"));
	}

	[Test]
	public void Oracle_SelectWithLimitAndOffset_EmitsOffsetFetchAfterOrderBy() {
		var builder = new OracleSQLBuilder();

		builder.Select("USERS", columns: new object[] { "NAME" }, limit: 10, offset: 20, orderByClause: "NAME");

		Assert.That(builder.ToString(), Is.EqualTo("SELECT \"NAME\" FROM \"USERS\" ORDER BY NAME OFFSET 20 ROWS FETCH FIRST 10 ROWS ONLY"));
	}

	[Test]
	public void Oracle_EndOfStatement_OmitsSemicolon() {
		var builder = new OracleSQLBuilder();

		builder.Delete("USERS", new[] { new ColumnValue("ID", 1) });

		Assert.That(builder.ToString().Trim(), Is.EqualTo("DELETE FROM \"USERS\" WHERE \"ID\" = 1"));
	}
}
