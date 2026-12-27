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
/// The SQL text that <see cref="OracleSQLBuilder"/> emits, and its type mapping in both directions, checked without a database.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class OracleSQLBuilderTests {
	/// <summary>InsertMany selects each row from DUAL and joins the rows with UNION ALL in one statement.</summary>
	[Test]
	public void InsertMany_SelectsEachRowFromDualWithUnionAll() {
		// Insert two rows
		var builder = new OracleSQLBuilder();
		builder.InsertMany("USERS", new[] { "ID", "NAME" }, new[] { new object[] { 1, "Ann" }, new object[] { 2, "Bob" } });
		Assert.That(Normalize(builder), Is.EqualTo("INSERT INTO \"USERS\"(\"ID\", \"NAME\")\nSELECT 1, 'Ann' FROM DUAL\nUNION ALL\nSELECT 2, 'Bob' FROM DUAL\n"));
	}

	/// <summary>InsertMany starts a new statement after every 500 rows.</summary>
	[Test]
	public void InsertMany_MoreThan500Rows_EmitsAStatementPer500Rows() {
		// Insert one row more than a statement holds
		var builder = new OracleSQLBuilder();
		builder.InsertMany("USERS", new[] { "ID" }, Enumerable.Range(1, 501).Select(id => new object[] { id }));
		Assert.That(Regex.Matches(builder.ToString(), "INSERT INTO").Count, Is.EqualTo(2));
	}

	/// <summary>A SELECT of values names DUAL before its WHERE clause.</summary>
	[Test]
	public void SelectValues_SelectsFromDualBeforeTheWhereClause() {
		// Select two values under a condition
		var builder = new OracleSQLBuilder();
		builder.SelectValues(new object[] { 1, "A" }, "1 = 1");
		Assert.That(builder.ToString(), Is.EqualTo("SELECT 1, 'A' FROM DUAL WHERE 1 = 1"));
	}

	/// <summary>Dates and times are TIMESTAMP literals, which do not depend on the session's date format.</summary>
	[Test]
	public void Literal_DateTime_EmitsTimestampLiteral() {
		// Write a time with milliseconds
		var builder = new OracleSQLBuilder();
		builder.Literal(new DateTime(2024, 1, 2, 3, 4, 5, 678));
		Assert.That(builder.ToString(), Is.EqualTo("TIMESTAMP '2024-01-02 03:04:05.678'"));
	}

	/// <summary>A time with an offset keeps its offset in a TIMESTAMP literal.</summary>
	[Test]
	public void Literal_DateTimeOffset_EmitsTimestampWithTimeZone() {
		// Write a time two hours ahead of UTC
		var builder = new OracleSQLBuilder();
		builder.Literal(new DateTimeOffset(2024, 1, 2, 3, 4, 5, 678, TimeSpan.FromHours(2)));
		Assert.That(builder.ToString(), Is.EqualTo("TIMESTAMP '2024-01-02 03:04:05.678 +02:00'"));
	}

	/// <summary>A Guid is a HEXTORAW literal of its bytes in <see cref="Guid.ToByteArray"/> order.</summary>
	[Test]
	public void Literal_Guid_EmitsRawInByteArrayOrder() {
		// Write a Guid whose bytes show their order
		var builder = new OracleSQLBuilder();
		builder.Literal(new Guid("00112233-4455-6677-8899-aabbccddeeff"));
		Assert.That(builder.ToString(), Is.EqualTo("HEXTORAW('33221100554477668899AABBCCDDEEFF')").IgnoreCase);
	}

	/// <summary>Binary values are HEXTORAW literals.</summary>
	[Test]
	public void Literal_ByteArray_EmitsHexToRaw() {
		// Write two bytes
		var builder = new OracleSQLBuilder();
		builder.Literal(new byte[] { 0x0A, 0xFF });
		Assert.That(builder.ToString(), Is.EqualTo("HEXTORAW('0AFF')").IgnoreCase);
	}

	/// <summary>Oracle has no DEFAULT VALUES clause, so an insert without values throws.</summary>
	[Test]
	public void Insert_WithoutValues_Throws()
		=> Assert.That(() => new OracleSQLBuilder().Insert("USERS", Array.Empty<ColumnValue>()), Throws.TypeOf<NotSupportedException>());

	/// <summary>The last identity is the current value of the sequence that the hint names.</summary>
	[Test]
	public void GetLastIdentity_EmitsTheSequencesCurrentValue() {
		// Read the sequence's current value
		var builder = new OracleSQLBuilder();
		builder.GetLastIdentity("USERS_SEQ");
		Assert.That(builder.ToString(), Is.EqualTo("USERS_SEQ.CURRVAL"));
	}

	/// <summary>Without a sequence name there is no last identity to read.</summary>
	[Test]
	public void GetLastIdentity_WithoutSequence_Throws()
		=> Assert.That(() => new OracleSQLBuilder().GetLastIdentity(), Throws.TypeOf<ArgumentException>());

	/// <summary>A temporary table is a global temporary table that keeps its rows until the session ends.</summary>
	[Test]
	public void CreateTable_Temporary_EmitsGlobalTemporaryTableThatKeepsItsRows() {
		// Create the table
		var builder = new OracleSQLBuilder();
		builder.CreateTable(TestTables.Users(TableType.Temporary));
		Assert.That(Normalize(builder), Does.StartWith("CREATE GLOBAL TEMPORARY TABLE \"USERS\"(").IgnoreCase);
		Assert.That(Normalize(builder), Does.EndWith(") ON COMMIT PRESERVE ROWS\n"));
	}

	/// <summary>Oracle has no in-memory tables.</summary>
	[Test]
	public void CreateTable_InMemory_Throws()
		=> Assert.That(() => new OracleSQLBuilder().CreateTable(TestTables.Users(TableType.InMemory)), Throws.TypeOf<NotSupportedException>());

	/// <summary>A temporary table is truncated before it is dropped, because Oracle refuses to drop one that holds the session's rows.</summary>
	[Test]
	public void DropTable_Temporary_TruncatesBeforeDropping() {
		// Drop the table
		var builder = new OracleSQLBuilder();
		builder.DropTable("USERS", TableType.Temporary);
		Assert.That(Normalize(builder), Is.EqualTo("TRUNCATE TABLE \"USERS\"\nDROP TABLE \"USERS\"\n"));
	}

	/// <summary>Each .NET type maps to its Oracle column type, with text and binary types sized to the maximum length.</summary>
	[TestCase(typeof(string), "100", true, "NVARCHAR2(100)")]
	[TestCase(typeof(string), "4000", true, "NCLOB")]
	[TestCase(typeof(string), "4000", false, "VARCHAR2(4000)")]
	[TestCase(typeof(string), "5000", false, "CLOB")]
	[TestCase(typeof(string), "MAX", true, "NCLOB")]
	[TestCase(typeof(char), "4000", true, "NCHAR(1)")]
	[TestCase(typeof(char), "4000", false, "CHAR(1)")]
	[TestCase(typeof(bool), "4000", true, "NUMBER(1)")]
	[TestCase(typeof(byte), "4000", true, "NUMBER(3)")]
	[TestCase(typeof(int), "4000", true, "NUMBER(10)")]
	[TestCase(typeof(long), "4000", true, "NUMBER(19)")]
	[TestCase(typeof(Guid), "4000", true, "RAW(16)")]
	[TestCase(typeof(DateTimeOffset), "4000", true, "TIMESTAMP(3) WITH TIME ZONE")]
	[TestCase(typeof(byte[]), "16", true, "RAW(16)")]
	[TestCase(typeof(byte[]), "4000", true, "BLOB")]
	public void ConvertTypeToSQLType_MapsToOracleType(Type type, string maxLen, bool preferUnicode, string expected)
		=> Assert.That(new OracleSQLBuilder().ConvertTypeToSQLType(type, preferUnicode, maxLen), Is.EqualTo(expected));

	/// <summary>
	/// Each Oracle column type maps to a .NET type. Integer precisions map as ODP.NET reads them, to the smallest integer type that holds every value
	/// of that many digits, apart from NUMBER(1), the builder's Boolean type.
	/// </summary>
	[TestCase("NUMBER(1,0)", typeof(bool))]
	[TestCase("NUMBER(2,0)", typeof(short))]
	[TestCase("NUMBER(4,0)", typeof(short))]
	[TestCase("NUMBER(5,0)", typeof(int))]
	[TestCase("NUMBER(9,0)", typeof(int))]
	[TestCase("NUMBER(10,0)", typeof(long))]
	[TestCase("NUMBER(18,0)", typeof(long))]
	[TestCase("NUMBER(19,0)", typeof(decimal))]
	[TestCase("NUMBER(19,4)", typeof(decimal))]
	[TestCase("NUMBER", typeof(decimal))]
	[TestCase("BINARY_DOUBLE", typeof(double))]
	[TestCase("RAW(16)", typeof(Guid))]
	[TestCase("RAW(32)", typeof(byte[]))]
	[TestCase("BLOB", typeof(byte[]))]
	[TestCase("NCHAR(1)", typeof(char))]
	[TestCase("NVARCHAR2(50)", typeof(string))]
	[TestCase("CLOB", typeof(string))]
	[TestCase("DATE", typeof(DateTime))]
	[TestCase("TIMESTAMP(6)", typeof(DateTime))]
	[TestCase("TIMESTAMP(6) WITH LOCAL TIME ZONE", typeof(DateTime))]
	[TestCase("TIMESTAMP(3) WITH TIME ZONE", typeof(DateTimeOffset))]
	[TestCase("INTERVAL DAY(2) TO SECOND(6)", typeof(TimeSpan))]
	public void ConvertSQLTypeToType_MapsColumnType(string sqlType, Type expected)
		=> Assert.That(new OracleSQLBuilder().ConvertSQLTypeToType(sqlType, null), Is.EqualTo(expected));

	/// <summary>
	/// The column type of each .NET type maps back to a type that holds all its values. Integers read back one size wider, because a NUMBER(p) that
	/// holds every value of the type also holds values beyond it, such as NUMBER(10), which holds both int.MaxValue and 9,999,999,999.
	/// </summary>
	[TestCase(typeof(char), typeof(char))]
	[TestCase(typeof(string), typeof(string))]
	[TestCase(typeof(byte), typeof(short))]
	[TestCase(typeof(bool), typeof(bool))]
	[TestCase(typeof(Guid), typeof(Guid))]
	[TestCase(typeof(short), typeof(int))]
	[TestCase(typeof(int), typeof(long))]
	[TestCase(typeof(long), typeof(decimal))]
	[TestCase(typeof(decimal), typeof(decimal))]
	[TestCase(typeof(float), typeof(float))]
	[TestCase(typeof(double), typeof(double))]
	[TestCase(typeof(DateTime), typeof(DateTime))]
	[TestCase(typeof(DateTimeOffset), typeof(DateTimeOffset))]
	[TestCase(typeof(byte[]), typeof(byte[]))]
	public void ConvertTypeToSQLType_ReadsBackAsATypeThatHoldsItsValues(Type type, Type expected) {
		// Map the type to a column type and back
		var builder = new OracleSQLBuilder();
		var sqlType = builder.ConvertTypeToSQLType(type);
		Assert.That(builder.ConvertSQLTypeToType(sqlType, null), Is.EqualTo(expected));
	}

	/// <summary>The builder's text with line feeds as line breaks.</summary>
	private static string Normalize(ISQLBuilder builder) => builder.ToString().Replace(Environment.NewLine, "\n");
}
