// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Sphere10.Framework.Data.Tests;

/// <summary>
/// The SQL text that <see cref="PostgreSQLBuilder"/> emits, and its type mapping in both directions, checked without a database.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class PostgreSQLBuilderTests {
	/// <summary>InsertMany puts the rows in one multi-row INSERT ... VALUES statement.</summary>
	[Test]
	public void InsertMany_EmitsOneMultiRowValuesStatement() {
		// Insert two rows
		var builder = new PostgreSQLBuilder();
		builder.InsertMany("Users", new[] { "ID", "Name" }, new[] { new object[] { 1, "Ann" }, new object[] { 2, "Bob" } });
		Assert.That(Normalize(builder), Is.EqualTo("INSERT INTO \"Users\"(\"ID\", \"Name\") VALUES\n(1, 'Ann'), \n(2, 'Bob');\n"));
	}

	/// <summary>InsertMany starts a new statement after every 1000 rows.</summary>
	[Test]
	public void InsertMany_MoreThan1000Rows_EmitsAStatementPer1000Rows() {
		// Insert one row more than a statement holds
		var builder = new PostgreSQLBuilder();
		builder.InsertMany("Users", new[] { "ID" }, Enumerable.Range(1, 1001).Select(id => new object[] { id }));
		Assert.That(Regex.Matches(builder.ToString(), "INSERT INTO").Count, Is.EqualTo(2));
	}

	/// <summary>Booleans are TRUE or FALSE.</summary>
	[TestCase(true, "TRUE")]
	[TestCase(false, "FALSE")]
	public void Literal_Boolean_EmitsBooleanKeyword(bool value, string expected) {
		// Write the Boolean
		var builder = new PostgreSQLBuilder();
		builder.Literal(value);
		Assert.That(builder.ToString(), Is.EqualTo(expected));
	}

	/// <summary>Binary values are hexadecimal bytea literals.</summary>
	[Test]
	public void Literal_ByteArray_EmitsHexadecimalByteaLiteral() {
		// Write two bytes
		var builder = new PostgreSQLBuilder();
		builder.Literal(new byte[] { 0x0A, 0xFF });
		Assert.That(builder.ToString(), Is.EqualTo(@"'\x0AFF'::bytea").IgnoreCase);
	}

	/// <summary>A time with an offset keeps its offset in a timestamptz literal.</summary>
	[Test]
	public void Literal_DateTimeOffset_KeepsTheOffset() {
		// Write a time two hours ahead of UTC
		var builder = new PostgreSQLBuilder();
		builder.Literal(new DateTimeOffset(2024, 1, 2, 3, 4, 5, 678, TimeSpan.FromHours(2)));
		Assert.That(builder.ToString(), Is.EqualTo("'2024-01-02 03:04:05.678+02:00'::timestamptz"));
	}

	/// <summary>A SELECT of values needs no table before its WHERE clause.</summary>
	[Test]
	public void SelectValues_SelectsWithoutATable() {
		// Select a value under a condition
		var builder = new PostgreSQLBuilder();
		builder.SelectValues(new object[] { 1 }, "1 = 1");
		Assert.That(builder.ToString(), Is.EqualTo("SELECT 1 WHERE 1 = 1"));
	}

	/// <summary>A temporary table is created with CREATE TEMPORARY TABLE.</summary>
	[Test]
	public void CreateTable_Temporary_EmitsTemporaryTable() {
		// Create the table
		var builder = new PostgreSQLBuilder();
		builder.CreateTable(TestTables.Users(TableType.Temporary));
		Assert.That(Normalize(builder), Does.StartWith("CREATE TEMPORARY TABLE \"Users\"("));
	}

	/// <summary>PostgreSQL has no in-memory tables.</summary>
	[Test]
	public void CreateTable_InMemory_Throws()
		=> Assert.That(() => new PostgreSQLBuilder().CreateTable(TestTables.Users(TableType.InMemory)), Throws.TypeOf<NotSupportedException>());

	/// <summary>A temporary table is dropped from the session's temporary schema, which leaves a permanent table of the same name alone.</summary>
	[Test]
	public void DropTable_Temporary_DropsFromTheSessionsTemporarySchema() {
		// Drop the table
		var builder = new PostgreSQLBuilder();
		builder.DropTable("Users", TableType.Temporary);
		Assert.That(Normalize(builder), Is.EqualTo("DROP TABLE pg_temp.\"Users\";\n"));
	}

	/// <summary>Each .NET type maps to its PostgreSQL column type, with text sized to the maximum length.</summary>
	[TestCase(typeof(string), "100", "VARCHAR(100)")]
	[TestCase(typeof(string), "4000", "VARCHAR(4000)")]
	[TestCase(typeof(string), "20000000", "TEXT")]
	[TestCase(typeof(string), "MAX", "TEXT")]
	[TestCase(typeof(char), "4000", "CHAR(1)")]
	[TestCase(typeof(bool), "4000", "BOOLEAN")]
	[TestCase(typeof(Guid), "4000", "UUID")]
	[TestCase(typeof(decimal), "4000", "NUMERIC(19,4)")]
	[TestCase(typeof(double), "4000", "DOUBLE PRECISION")]
	[TestCase(typeof(DateTime), "4000", "TIMESTAMP(3)")]
	[TestCase(typeof(DateTimeOffset), "4000", "TIMESTAMPTZ(3)")]
	[TestCase(typeof(byte[]), "4000", "BYTEA")]
	public void ConvertTypeToSQLType_MapsToPostgreSQLType(Type type, string maxLen, string expected)
		=> Assert.That(new PostgreSQLBuilder().ConvertTypeToSQLType(type, maxLen: maxLen), Is.EqualTo(expected));

	/// <summary>Each PostgreSQL type name maps to the .NET type that Npgsql reads.</summary>
	[TestCase("character varying", typeof(string))]
	[TestCase("text", typeof(string))]
	[TestCase("jsonb", typeof(string))]
	[TestCase("smallint", typeof(short))]
	[TestCase("int4", typeof(int))]
	[TestCase("bigint", typeof(long))]
	[TestCase("boolean", typeof(bool))]
	[TestCase("uuid", typeof(Guid))]
	[TestCase("numeric", typeof(decimal))]
	[TestCase("real", typeof(float))]
	[TestCase("double precision", typeof(double))]
	[TestCase("date", typeof(DateTime))]
	[TestCase("timestamp without time zone", typeof(DateTime))]
	[TestCase("timestamp with time zone", typeof(DateTime))]
	[TestCase("timestamptz", typeof(DateTime))]
	[TestCase("time with time zone", typeof(DateTimeOffset))]
	[TestCase("time without time zone", typeof(TimeSpan))]
	[TestCase("interval", typeof(TimeSpan))]
	[TestCase("bytea", typeof(byte[]))]
	[TestCase("bit", typeof(bool))]
	[TestCase("bit varying", typeof(BitArray))]
	[TestCase("ARRAY", typeof(Array))]
	[TestCase("integer[]", typeof(Array))]
	[TestCase("USER-DEFINED", typeof(object))]
	public void ConvertSQLTypeToType_MapsColumnType(string sqlType, Type expected)
		=> Assert.That(new PostgreSQLBuilder().ConvertSQLTypeToType(sqlType, null), Is.EqualTo(expected));

	/// <summary>A character column one long is a character, and a longer one is text.</summary>
	[TestCase(1, typeof(char))]
	[TestCase(10, typeof(string))]
	public void ConvertSQLTypeToType_Character_MapsByLength(int length, Type expected)
		=> Assert.That(new PostgreSQLBuilder().ConvertSQLTypeToType("character", length), Is.EqualTo(expected));

	/// <summary>The column type of each .NET type maps back to that type.</summary>
	[TestCase(typeof(char))]
	[TestCase(typeof(string))]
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
		var builder = new PostgreSQLBuilder();
		var sqlType = builder.ConvertTypeToSQLType(type);
		Assert.That(builder.ConvertSQLTypeToType(sqlType, null), Is.EqualTo(type));
	}

	/// <summary>A <see cref="DateTimeOffset"/> is written to a timestamptz column, which Npgsql reads back as a UTC <see cref="DateTime"/>.</summary>
	[Test]
	public void ConvertTypeToSQLType_DateTimeOffset_ReadsBackAsDateTime() {
		// Map the type to a column type and back
		var builder = new PostgreSQLBuilder();
		var sqlType = builder.ConvertTypeToSQLType(typeof(DateTimeOffset));
		Assert.That(builder.ConvertSQLTypeToType(sqlType, null), Is.EqualTo(typeof(DateTime)));
	}

	/// <summary>The builder's text with line feeds as line breaks.</summary>
	private static string Normalize(ISQLBuilder builder) => builder.ToString().Replace(Environment.NewLine, "\n");
}
