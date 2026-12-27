// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;

namespace Sphere10.Framework.Data;

/// <summary>
/// Builds PostgreSQL scripts, with end-of-query limits, sequences, temporary tables, many-row VALUES inserts and the type names that Npgsql reads.
/// Plain SQL has no variables, so the variable methods throw.
/// </summary>
public class PostgreSQLBuilder : SQLBuilderBase {
	private const int MaxVarcharLength = 10485760;
	private const int RowsPerInsertStatement = 1000;

	protected override SQLQueryResultLimitPosition QueryResultLimitPosition => SQLQueryResultLimitPosition.EndOfQuery;

	public override ISQLBuilder BeginTransaction() => Emit("BEGIN").EndOfStatement(SQLStatementType.TCL);

	public override ISQLBuilder CommitTransaction() => Emit("COMMIT").EndOfStatement(SQLStatementType.TCL);

	public override ISQLBuilder RollbackTransaction() => Emit("ROLLBACK").EndOfStatement(SQLStatementType.TCL);

	public override ISQLBuilder ObjectName(string objectName) {
		if (objectName.StartsWith("\""))
			return Emit(objectName);
		return Emit("\"").Emit(objectName).Emit("\"");
	}

	public override ISQLBuilder DisableAutoIncrementID(string table) {
		// PostgreSQL serial/identity columns accept explicit values without needing to disable
		return this;
	}

	public override ISQLBuilder EnableAutoIncrementID(string table) {
		// PostgreSQL serial/identity columns accept explicit values without needing to enable
		return this;
	}

	/// <summary>
	/// Drops a table. A temporary table is dropped from <c>pg_temp</c>, the session's temporary schema, so a permanent table of the same name is never dropped.
	/// </summary>
	public override ISQLBuilder DropTable(string tableName, TableType tableType) {
		// Qualify a temporary table with the session's temporary schema
		switch (tableType) {
			case TableType.InMemory:
				throw new NotSupportedException("In memory tables are not supported in PostgreSQL");
			case TableType.Temporary:
				Emit("DROP TABLE pg_temp.");
				break;
			default:
				Emit("DROP TABLE ");
				break;
		}
		return TableName(tableName, tableType).EndOfStatement(SQLStatementType.DDL);
	}

	/// <summary>
	/// Inserts the rows with multi-row INSERT ... VALUES statements of at most 1000 rows each.
	/// </summary>
	public override ISQLBuilder InsertMany(string table, IEnumerable<string> columns, IEnumerable<IEnumerable<object>> values)
		=> InsertManyAsRowValues(table, columns, values, RowsPerInsertStatement);

	public override ISQLBuilder NextSequenceValue(string sequenceName) => Emit("nextval('").Emit(sequenceName).Emit("')");

	public override ISQLBuilder GetLastIdentity(string hint = null) => Emit("lastval()");

	public override ISQLBuilder VariableName(string variableName) => throw new NotSupportedException("PostgreSQL does not support variables in plain SQL");

	public override ISQLBuilder DeclareVariable(string variableName, Type type)
		=> throw new NotSupportedException("PostgreSQL does not support variable declarations in plain SQL");

	public override ISQLBuilder AssignVariable(string variableName, object value)
		=> throw new NotSupportedException("PostgreSQL does not support variable assignment in plain SQL");

	public override ISQLBuilder EmitQueryResultLimit(int limit, int? offset = null) {
		Emit("LIMIT ").Emit(limit.ToString());
		if (offset != null)
			Emit(" OFFSET ").Emit(offset.Value.ToString());
		return this;
	}

	public override ISQLBuilder EndOfStatement(SQLStatementType statementType = SQLStatementType.DML) {
		Emit(";").NewLine();
		return base.EndOfStatement(statementType);
	}

	/// <summary>
	/// Emits a literal value. Booleans are TRUE or FALSE, binary values are hexadecimal bytea literals, and <see cref="DateTimeOffset"/> values keep their offset.
	/// </summary>
	public override ISQLBuilder Literal(object value) {
		// A missing value is NULL
		if (value == null || value == DBNull.Value)
			return Emit("NULL");

		// Booleans, binary values and times with an offset have PostgreSQL literals, and other values the ANSI ones
		TypeSwitch.For(
			value,
			TypeSwitch.Case<bool>(flag => Emit(flag ? "TRUE" : "FALSE")),
			TypeSwitch.Case<byte[]>(bytes => Emit("'\\x").Emit(bytes.ToHexString(true)).Emit("'::bytea")),
			TypeSwitch.Case<DateTimeOffset>(timestamp => Emit("'")
				.Emit(timestamp.ToString("yyyy-MM-dd HH:mm:ss.fffzzz", CultureInfo.InvariantCulture))
				.Emit("'::timestamptz")),
			TypeSwitch.Default(() => base.Literal(value))
		);
		return this;
	}

	/// <summary>
	/// Converts a .NET type to a PostgreSQL column type. Text is VARCHAR(<paramref name="maxLen"/>), or TEXT for "MAX". PostgreSQL stores all text in the
	/// database encoding, so <paramref name="preferUnicode"/> has no effect.
	/// </summary>
	/// <param name="type">The .NET type.</param>
	/// <param name="preferUnicode">Has no effect, because the database encoding applies to all text.</param>
	/// <param name="maxLen">The maximum length of text values, or "MAX".</param>
	public override string ConvertTypeToSQLType(Type type, bool preferUnicode = true, string maxLen = "4000") {
		// Lengths beyond VARCHAR's limit, and MAX, are TEXT
		var length = ParseTypeLength(maxLen);
		var textType = length <= MaxVarcharLength ? $"VARCHAR({length})" : "TEXT";

		// Map the type to its PostgreSQL column type
		string retval = null;
		TypeSwitch.ForType(type,
			TypeSwitch.Case<char>(() => retval = "CHAR(1)"),
			TypeSwitch.Case<string>(() => retval = textType),
			TypeSwitch.Case<byte>(() => retval = "SMALLINT"),
			TypeSwitch.Case<bool>(() => retval = "BOOLEAN"),
			TypeSwitch.Case<Guid>(() => retval = "UUID"),
			TypeSwitch.Case<short>(() => retval = "SMALLINT"),
			TypeSwitch.Case<int>(() => retval = "INTEGER"),
			TypeSwitch.Case<long>(() => retval = "BIGINT"),
			TypeSwitch.Case<decimal>(() => retval = "NUMERIC(19,4)"),
			TypeSwitch.Case<float>(() => retval = "REAL"),
			TypeSwitch.Case<double>(() => retval = "DOUBLE PRECISION"),
			TypeSwitch.Case<DateTime>(() => retval = "TIMESTAMP(3)"),
			TypeSwitch.Case<DateTimeOffset>(() => retval = "TIMESTAMPTZ(3)"),
			TypeSwitch.Case<byte[]>(() => retval = "BYTEA")
		);
		if (retval == null)
			throw new SoftwareException("Unable to convert type '{0}' to sql type.", type);
		return retval;
	}

	/// <summary>
	/// Converts a PostgreSQL type name, as information_schema or a column definition gives it, to the .NET type that Npgsql reads.
	/// Arrays are <see cref="Array"/>, and user-defined types such as enums are <see cref="object"/>.
	/// </summary>
	/// <param name="sqlType">The type name.</param>
	/// <param name="length">The character length, used when <paramref name="sqlType"/> gives none.</param>
	public override Type ConvertSQLTypeToType(string sqlType, int? length) {
		// Array types are named ARRAY in information_schema and end with [] elsewhere
		var (name, arguments) = SplitSQLType(sqlType);
		var typeLength = arguments.Length > 0 ? arguments[0] : length > 0 ? length : null;
		if (name == "ARRAY" || name.EndsWith("[]"))
			return typeof(Array);

		// Intervals name their fields after the word INTERVAL
		if (name.StartsWith("INTERVAL"))
			return typeof(TimeSpan);

		// Other types are recognised by their words, with the length telling a character from text and a bit from a bit string
		switch (name) {
			case "CHARACTER VARYING":
			case "VARCHAR":
			case "TEXT":
			case "CITEXT":
			case "NAME":
			case "JSON":
			case "JSONB":
			case "XML":
				return typeof(string);
			case "CHARACTER":
			case "CHAR":
			case "BPCHAR":
				return typeLength == 1 ? typeof(char) : typeof(string);
			case "\"CHAR\"":
				return typeof(char);
			case "SMALLINT":
			case "INT2":
			case "SMALLSERIAL":
				return typeof(short);
			case "INTEGER":
			case "INT":
			case "INT4":
			case "SERIAL":
				return typeof(int);
			case "BIGINT":
			case "INT8":
			case "BIGSERIAL":
				return typeof(long);
			case "BOOLEAN":
			case "BOOL":
				return typeof(bool);
			case "UUID":
				return typeof(Guid);
			case "NUMERIC":
			case "DECIMAL":
			case "MONEY":
				return typeof(decimal);
			case "REAL":
			case "FLOAT4":
				return typeof(float);
			case "DOUBLE PRECISION":
			case "FLOAT8":
				return typeof(double);
			case "FLOAT":
				// FLOAT(p) is REAL up to 24 bits of precision and DOUBLE PRECISION beyond, which is also the default
				return typeLength is > 0 and <= 24 ? typeof(float) : typeof(double);
			case "TIMESTAMP":
			case "TIMESTAMP WITHOUT TIME ZONE":
			case "DATE":
				return typeof(DateTime);
			case "TIMESTAMP WITH TIME ZONE":
			case "TIMESTAMPTZ":
				// Npgsql 6 and later read an instant as a UTC DateTime, and only a time of day with a time zone as a DateTimeOffset
				return typeof(DateTime);
			case "TIME WITH TIME ZONE":
			case "TIMETZ":
				return typeof(DateTimeOffset);
			case "TIME":
			case "TIME WITHOUT TIME ZONE":
				return typeof(TimeSpan);
			case "BYTEA":
				return typeof(byte[]);
			case "BIT":
				return typeLength is null or 1 ? typeof(bool) : typeof(BitArray);
			case "BIT VARYING":
			case "VARBIT":
				return typeof(BitArray);
			case "USER-DEFINED":
				return typeof(object);
		}
		throw new SoftwareException("Unable to convert '{0}{1}' to .NET type", sqlType, length.HasValue ? " - " + length.Value : string.Empty);
	}

	/// <summary>
	/// Creates temporary tables with CREATE TEMPORARY TABLE. PostgreSQL has no in-memory tables.
	/// </summary>
	public override string FormatCreateTable(TableType tableType) {
		// A temporary table lasts as long as the session
		switch (tableType) {
			case TableType.InMemory:
				throw new NotSupportedException("In memory tables are not supported in PostgreSQL");
			case TableType.Temporary:
				return "CREATE TEMPORARY TABLE";
		}
		return "CREATE TABLE";
	}

	public override ISQLBuilder CreateBuilder() => new PostgreSQLBuilder();
}
