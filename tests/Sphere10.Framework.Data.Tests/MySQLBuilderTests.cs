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
/// The SQL text that <see cref="MySQLBuilder"/> emits, and its type mapping in both directions, checked without a database.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class MySQLBuilderTests {
	/// <summary>InsertMany puts the rows in one multi-row INSERT ... VALUES statement.</summary>
	[Test]
	public void InsertMany_EmitsOneMultiRowValuesStatement() {
		// Insert two rows
		var builder = new MySQLBuilder();
		builder.InsertMany("Users", new[] { "ID", "Name" }, new[] { new object[] { 1, "Ann" }, new object[] { 2, "Bob" } });
		Assert.That(Normalize(builder), Is.EqualTo("INSERT INTO `Users`(`ID`, `Name`) VALUES\n(1, 'Ann'), \n(2, 'Bob');\n"));
	}

	/// <summary>InsertMany starts a new statement after every 1000 rows.</summary>
	[Test]
	public void InsertMany_MoreThan1000Rows_EmitsAStatementPer1000Rows() {
		// Insert one row more than a statement holds
		var builder = new MySQLBuilder();
		builder.InsertMany("Users", new[] { "ID" }, Enumerable.Range(1, 1001).Select(id => new object[] { id }));
		Assert.That(Regex.Matches(builder.ToString(), "INSERT INTO").Count, Is.EqualTo(2));
	}

	/// <summary>Text literals double single quotes, which MySQL reads the same way whether or not NO_BACKSLASH_ESCAPES is set.</summary>
	[Test]
	public void Literal_Text_DoublesQuotes() {
		// Write text with a quote
		var builder = new MySQLBuilder();
		builder.Literal("O'Brien");
		Assert.That(builder.ToString(), Is.EqualTo("'O''Brien'"));
	}

	/// <summary>
	/// Text with a backslash is a hexadecimal literal of its UTF-8 bytes, because a backslash in a quoted literal is an escape character unless
	/// NO_BACKSLASH_ESCAPES is set, and the builder cannot know the server's mode.
	/// </summary>
	[Test]
	public void Literal_TextWithBackslash_EmitsHexadecimalUtf8Literal() {
		// Write text with an accented letter, a quote and a backslash
		var builder = new MySQLBuilder();
		builder.Literal(@"Café's\Docs");
		Assert.That(builder.ToString(), Is.EqualTo("_utf8mb4 X'436166C3A927735C446F6373'").IgnoreCase);
	}

	/// <summary>A backslash character is a hexadecimal literal, as it is in text.</summary>
	[Test]
	public void Literal_BackslashCharacter_EmitsHexadecimalUtf8Literal() {
		// Write a backslash character
		var builder = new MySQLBuilder();
		builder.Literal('\\');
		Assert.That(builder.ToString(), Is.EqualTo("_utf8mb4 X'5C'").IgnoreCase);
	}

	/// <summary>Binary values are hexadecimal literals.</summary>
	[Test]
	public void Literal_ByteArray_EmitsHexadecimalLiteral() {
		// Write two bytes
		var builder = new MySQLBuilder();
		builder.Literal(new byte[] { 0x0A, 0xFF });
		Assert.That(builder.ToString(), Is.EqualTo("X'0AFF'").IgnoreCase);
	}

	/// <summary>An insert without values gives every column its default with <c>() VALUES ()</c>.</summary>
	[Test]
	public void Insert_WithoutValues_EmitsEmptyRowOfValues() {
		// Insert no values
		var builder = new MySQLBuilder();
		builder.Insert("Users", Array.Empty<ColumnValue>());
		Assert.That(Normalize(builder), Is.EqualTo("INSERT INTO `Users` () VALUES ();\n"));
	}

	/// <summary>A declared variable is counted and set to NULL, and an assignment sets it with SET.</summary>
	[Test]
	public void DeclareAndAssignVariable_EmitsUserVariableStatements() {
		// Declare and assign one variable
		var builder = new MySQLBuilder();
		builder.DeclareVariable("Total", typeof(int));
		builder.AssignVariable("Total", 5);
		Assert.That(Normalize(builder), Is.EqualTo("SET @Total = NULL;\nSET @Total = 5;\n"));
		Assert.That(builder.VariableDeclarationCount, Is.EqualTo(1));
	}

	/// <summary>A SELECT of values names DUAL before its WHERE clause.</summary>
	[Test]
	public void SelectValues_SelectsFromDual() {
		// Select a value under a condition
		var builder = new MySQLBuilder();
		builder.SelectValues(new object[] { 1 }, "1 = 1");
		Assert.That(builder.ToString(), Is.EqualTo("SELECT 1 FROM DUAL WHERE 1 = 1"));
	}

	/// <summary>Temporary and in-memory tables are temporary tables, and an in-memory one uses the MEMORY engine.</summary>
	[TestCase(TableType.Temporary, ");\n")]
	[TestCase(TableType.InMemory, ") ENGINE=MEMORY;\n")]
	public void CreateTable_NonPersistent_EmitsTemporaryTable(TableType tableType, string expectedEnd) {
		// Create the table
		var builder = new MySQLBuilder();
		builder.CreateTable(TestTables.Users(tableType));
		Assert.That(Normalize(builder), Does.StartWith("CREATE TEMPORARY TABLE `Users`("));
		Assert.That(Normalize(builder), Does.EndWith(expectedEnd));
	}

	/// <summary>Temporary and in-memory tables are dropped with DROP TEMPORARY TABLE, which leaves a permanent table of the same name alone.</summary>
	[TestCase(TableType.Temporary)]
	[TestCase(TableType.InMemory)]
	public void DropTable_NonPersistent_DropsOnlyATemporaryTable(TableType tableType) {
		// Drop the table
		var builder = new MySQLBuilder();
		builder.DropTable("Users", tableType);
		Assert.That(Normalize(builder), Is.EqualTo("DROP TEMPORARY TABLE `Users`;\n"));
	}

	/// <summary>Each .NET type maps to its MySQL column type, with text and binary types sized to the maximum length.</summary>
	[TestCase(typeof(string), "100", true, "VARCHAR(100) CHARACTER SET utf8mb4")]
	[TestCase(typeof(string), "4000", true, "TEXT CHARACTER SET utf8mb4")]
	[TestCase(typeof(string), "70000", false, "MEDIUMTEXT CHARACTER SET latin1")]
	[TestCase(typeof(string), "MAX", true, "LONGTEXT CHARACTER SET utf8mb4")]
	[TestCase(typeof(char), "4000", true, "CHAR(1) CHARACTER SET utf8mb4")]
	[TestCase(typeof(bool), "4000", true, "TINYINT(1)")]
	[TestCase(typeof(byte), "4000", true, "TINYINT UNSIGNED")]
	[TestCase(typeof(Guid), "4000", true, "CHAR(36) CHARACTER SET ascii")]
	[TestCase(typeof(DateTime), "4000", true, "DATETIME(3)")]
	[TestCase(typeof(byte[]), "16", true, "VARBINARY(16)")]
	[TestCase(typeof(byte[]), "4000", true, "BLOB")]
	[TestCase(typeof(byte[]), "MAX", true, "LONGBLOB")]
	public void ConvertTypeToSQLType_MapsToMySQLType(Type type, string maxLen, bool preferUnicode, string expected)
		=> Assert.That(new MySQLBuilder().ConvertTypeToSQLType(type, preferUnicode, maxLen), Is.EqualTo(expected));

	/// <summary>A type that has no MySQL column type throws.</summary>
	[Test]
	public void ConvertTypeToSQLType_UnmappedType_Throws()
		=> Assert.That(() => new MySQLBuilder().ConvertTypeToSQLType(typeof(DateTimeOffset)), Throws.Exception);

	/// <summary>Each MySQL column type maps to the .NET type that MySqlConnector reads.</summary>
	[TestCase("TINYINT(1)", typeof(bool))]
	[TestCase("TINYINT UNSIGNED", typeof(byte))]
	[TestCase("TINYINT", typeof(sbyte))]
	[TestCase("SMALLINT UNSIGNED", typeof(ushort))]
	[TestCase("INT(11)", typeof(int))]
	[TestCase("INT UNSIGNED", typeof(uint))]
	[TestCase("BIGINT UNSIGNED", typeof(ulong))]
	[TestCase("BIT(1)", typeof(bool))]
	[TestCase("BIT(8)", typeof(ulong))]
	[TestCase("DECIMAL(19,4)", typeof(decimal))]
	[TestCase("DOUBLE", typeof(double))]
	[TestCase("CHAR(36) CHARACTER SET ASCII", typeof(Guid))]
	[TestCase("CHAR(1)", typeof(char))]
	[TestCase("CHAR(10)", typeof(string))]
	[TestCase("ENUM('A','B')", typeof(string))]
	[TestCase("LONGTEXT", typeof(string))]
	[TestCase("VARBINARY(16)", typeof(byte[]))]
	[TestCase("DATETIME(3)", typeof(DateTime))]
	[TestCase("TIME", typeof(TimeSpan))]
	[TestCase("YEAR", typeof(int))]
	public void ConvertSQLTypeToType_MapsColumnType(string sqlType, Type expected)
		=> Assert.That(new MySQLBuilder().ConvertSQLTypeToType(sqlType, null), Is.EqualTo(expected));

	/// <summary>The column type of each .NET type maps back to that type.</summary>
	[TestCase(typeof(char))]
	[TestCase(typeof(string))]
	[TestCase(typeof(byte))]
	[TestCase(typeof(bool))]
	[TestCase(typeof(Guid))]
	[TestCase(typeof(short))]
	[TestCase(typeof(int))]
	[TestCase(typeof(long))]
	[TestCase(typeof(decimal))]
	[TestCase(typeof(float))]
	[TestCase(typeof(double))]
	[TestCase(typeof(DateTime))]
	[TestCase(typeof(byte[]))]
	public void ConvertTypeToSQLType_ReadsBackAsTheSameType(Type type) {
		// Map the type to a column type and back
		var builder = new MySQLBuilder();
		var sqlType = builder.ConvertTypeToSQLType(type);
		Assert.That(builder.ConvertSQLTypeToType(sqlType, null), Is.EqualTo(type));
	}

	/// <summary>The builder's text with line feeds as line breaks.</summary>
	private static string Normalize(ISQLBuilder builder) => builder.ToString().Replace(Environment.NewLine, "\n");
}
