// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Sphere10.Framework.Data;

/// <summary>
/// Builds Oracle scripts of one statement per line, as ODP.NET runs them, with FETCH FIRST limits, sequences, global temporary tables,
/// UNION ALL inserts and the column types that ODP.NET reads. Variables need PL/SQL blocks, so declaring or assigning one throws.
/// </summary>
public class OracleSQLBuilder : SQLBuilderBase {
	private const int MaxNationalTextLength = 2000;
	private const int MaxTextLength = 4000;
	private const int MaxRawLength = 2000;
	private const int RowsPerInsertStatement = 500;

	protected override SQLQueryResultLimitPosition QueryResultLimitPosition => SQLQueryResultLimitPosition.EndOfQuery;

	public override ISQLBuilder BeginTransaction() {
		// Oracle implicitly begins transactions; no explicit BEGIN needed
		return this;
	}

	public override ISQLBuilder CommitTransaction() => Emit("COMMIT").EndOfStatement(SQLStatementType.TCL);

	public override ISQLBuilder RollbackTransaction() => Emit("ROLLBACK").EndOfStatement(SQLStatementType.TCL);

	public override ISQLBuilder ObjectName(string objectName) {
		if (objectName.StartsWith("\""))
			return Emit(objectName);
		return Emit("\"").Emit(objectName).Emit("\"");
	}

	public override ISQLBuilder DisableAutoIncrementID(string table) {
		// Oracle identity columns accept explicit values without needing to disable
		return this;
	}

	public override ISQLBuilder EnableAutoIncrementID(string table) {
		// Oracle identity columns accept explicit values without needing to enable
		return this;
	}

	/// <summary>
	/// Drops a table. A global temporary table is truncated first, because Oracle refuses to drop one that holds the session's preserved rows.
	/// </summary>
	public override ISQLBuilder DropTable(string tableName, TableType tableType) {
		// Empty a temporary table before dropping it
		switch (tableType) {
			case TableType.InMemory:
				throw new NotSupportedException("In memory tables are not supported in Oracle");
			case TableType.Temporary:
				Emit("TRUNCATE TABLE ").TableName(tableName, tableType).EndOfStatement(SQLStatementType.DDL);
				break;
		}
		return Emit("DROP TABLE ").TableName(tableName, tableType).EndOfStatement(SQLStatementType.DDL);
	}

	/// <summary>
	/// Inserts the rows with one INSERT ... SELECT ... FROM DUAL UNION ALL statement per 500 rows, a form that every Oracle version accepts.
	/// </summary>
	public override ISQLBuilder InsertMany(string table, IEnumerable<string> columns, IEnumerable<IEnumerable<object>> values) {
		// Read the columns once, since every statement names them
		var columnNames = columns.ToArray();
		values.Partition(RowsPerInsertStatement).ForEach(rows => base.InsertMany(table, columnNames, rows));
		return this;
	}

	public override ISQLBuilder NextSequenceValue(string sequenceName) => Emit(sequenceName).Emit(".NEXTVAL");

	/// <summary>
	/// Emits <c>CURRVAL</c> of the sequence that <paramref name="hint"/> names, since Oracle has no session-wide last identity function.
	/// </summary>
	/// <param name="hint">The sequence name, written as <see cref="NextSequenceValue"/> writes it.</param>
	public override ISQLBuilder GetLastIdentity(string hint = null) {
		// Only the sequence knows the value
		if (string.IsNullOrEmpty(hint))
			throw new ArgumentException("Oracle SQL Builder requires the hint to be the sequence name", nameof(hint));
		return Emit(hint).Emit(".CURRVAL");
	}

	/// <summary>
	/// Throws, because Oracle has no DEFAULT VALUES clause, so an insert must name at least one column.
	/// </summary>
	public override ISQLBuilder DefaultValues() => throw new NotSupportedException("Oracle has no DEFAULT VALUES clause, so insert at least one column value");

	public override ISQLBuilder VariableName(string variableName) => Emit(":").Emit(variableName);

	public override ISQLBuilder DeclareVariable(string variableName, Type type) => throw new NotSupportedException("Oracle variable declarations require PL/SQL blocks");

	public override ISQLBuilder AssignVariable(string variableName, object value) => throw new NotSupportedException("Oracle variable assignment requires PL/SQL blocks");

	public override ISQLBuilder EmitQueryResultLimit(int limit, int? offset = null) {
		// Oracle 12c+ supports FETCH FIRST / OFFSET syntax
		if (offset != null)
			Emit("OFFSET ").Emit(offset.Value.ToString()).Emit(" ROWS ");
		Emit("FETCH FIRST ").Emit(limit.ToString()).Emit(" ROWS ONLY");
		return this;
	}

	public override ISQLBuilder EndOfStatement(SQLStatementType statementType = SQLStatementType.DML) {
		// ODP.NET executes one statement per command and rejects a trailing ';', so statements are only separated by line breaks.
		NewLine();
		return base.EndOfStatement(statementType);
	}

	/// <summary>
	/// Emits a literal value. Dates and times are TIMESTAMP literals, which do not depend on the session's date format, and Guids and binary values
	/// are HEXTORAW literals, with Guids in <see cref="Guid.ToByteArray"/> order.
	/// </summary>
	public override ISQLBuilder Literal(object value) {
		// A missing value is NULL
		if (value == null || value == DBNull.Value)
			return Emit("NULL");

		// Times, Guids and binary values have Oracle literals, and other values the ANSI ones
		TypeSwitch.For(
			value,
			TypeSwitch.Case<DateTime>(timestamp => Emit("TIMESTAMP '")
				.Emit(timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture))
				.Emit("'")),
			TypeSwitch.Case<DateTimeOffset>(timestamp => Emit("TIMESTAMP '")
				.Emit(timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff zzz", CultureInfo.InvariantCulture))
				.Emit("'")),
			TypeSwitch.Case<Guid>(guid => Emit("HEXTORAW('").Emit(guid.ToByteArray().ToHexString(true)).Emit("')")),
			TypeSwitch.Case<byte[]>(bytes => Emit("HEXTORAW('").Emit(bytes.ToHexString(true)).Emit("')")),
			TypeSwitch.Default(() => base.Literal(value))
		);
		return this;
	}

	/// <summary>
	/// Converts a .NET type to an Oracle column type. Unicode text is NVARCHAR2 up to 2000 characters and NCLOB beyond, other text is VARCHAR2 up to
	/// 4000 and CLOB beyond, binary values are RAW up to 2000 bytes and BLOB beyond, and Guids are RAW(16). NCLOB and CLOB columns cannot be keys or
	/// be compared with =, so give searchable text a shorter <paramref name="maxLen"/>.
	/// </summary>
	/// <param name="type">The .NET type.</param>
	/// <param name="preferUnicode">Whether text columns use the national character types.</param>
	/// <param name="maxLen">The maximum length of text and binary values, or "MAX".</param>
	public override string ConvertTypeToSQLType(Type type, bool preferUnicode = true, string maxLen = "4000") {
		// Map the type to its Oracle column type, sizing text and binary types to maxLen
		string retval = null;
		TypeSwitch.ForType(type,
			TypeSwitch.Case<char>(() => retval = preferUnicode ? "NCHAR(1)" : "CHAR(1)"),
			TypeSwitch.Case<string>(() => retval = preferUnicode
				? FormatBoundedType(maxLen, MaxNationalTextLength, "NVARCHAR2", "NCLOB")
				: FormatBoundedType(maxLen, MaxTextLength, "VARCHAR2", "CLOB")),
			TypeSwitch.Case<byte>(() => retval = "NUMBER(3)"),
			TypeSwitch.Case<bool>(() => retval = "NUMBER(1)"),
			TypeSwitch.Case<Guid>(() => retval = "RAW(16)"),
			TypeSwitch.Case<short>(() => retval = "NUMBER(5)"),
			TypeSwitch.Case<int>(() => retval = "NUMBER(10)"),
			TypeSwitch.Case<long>(() => retval = "NUMBER(19)"),
			TypeSwitch.Case<decimal>(() => retval = "NUMBER(19,4)"),
			TypeSwitch.Case<float>(() => retval = "BINARY_FLOAT"),
			TypeSwitch.Case<double>(() => retval = "BINARY_DOUBLE"),
			TypeSwitch.Case<DateTime>(() => retval = "TIMESTAMP(3)"),
			TypeSwitch.Case<DateTimeOffset>(() => retval = "TIMESTAMP(3) WITH TIME ZONE"),
			TypeSwitch.Case<byte[]>(() => retval = FormatBoundedType(maxLen, MaxRawLength, "RAW", "BLOB"))
		);
		if (retval == null)
			throw new SoftwareException("Unable to convert type '{0}' to sql type.", type);
		return retval;
	}

	/// <summary>
	/// Converts an Oracle column type to a .NET type. NUMBER(p) without a scale maps as ODP.NET reads it, to <see cref="short"/> up to 4 digits,
	/// <see cref="int"/> up to 9 and <see cref="long"/> up to 18, and to <see cref="decimal"/> beyond. NUMBER(1) is a Boolean, as
	/// <see cref="ConvertTypeToSQLType"/> writes them. The integer types that <see cref="ConvertTypeToSQLType"/> writes therefore read back one size wider,
	/// because a NUMBER(p) that holds every value of a type also holds values beyond it. RAW(16) is a <see cref="Guid"/>.
	/// </summary>
	/// <param name="sqlType">The column type, such as <c>NUMBER(10,0)</c>, <c>NVARCHAR2(50)</c> or <c>TIMESTAMP(3) WITH TIME ZONE</c>.</param>
	/// <param name="length">The character or byte length, used when <paramref name="sqlType"/> gives none.</param>
	public override Type ConvertSQLTypeToType(string sqlType, int? length) {
		// Intervals with day to second fields are time spans
		var (name, arguments) = SplitSQLType(sqlType);
		var typeLength = arguments.Length > 0 ? arguments[0] : length > 0 ? length : null;
		if (name.StartsWith("INTERVAL DAY"))
			return typeof(TimeSpan);

		// Other types are recognised by their words, with the length or precision telling related .NET types apart
		switch (name) {
			case "NUMBER":
			case "NUMERIC":
			case "DECIMAL":
				// NUMBER without a precision, and any number with a scale, are decimals. Integer precisions map as ODP.NET reads them, to the smallest
				// type that holds every value of that many digits, apart from NUMBER(1), which ConvertTypeToSQLType writes for Booleans
				if (arguments.Length == 0 || (arguments.Length > 1 && arguments[1] != 0))
					return typeof(decimal);
				return arguments[0] switch {
					1 => typeof(bool),
					<= 4 => typeof(short),
					<= 9 => typeof(int),
					<= 18 => typeof(long),
					_ => typeof(decimal)
				};
			case "INTEGER":
			case "INT":
			case "SMALLINT":
				// Oracle declares these as NUMBER(38)
				return typeof(decimal);
			case "BINARY_FLOAT":
				return typeof(float);
			case "BINARY_DOUBLE":
			case "FLOAT":
			case "DOUBLE PRECISION":
			case "REAL":
				return typeof(double);
			case "VARCHAR2":
			case "NVARCHAR2":
			case "VARCHAR":
			case "CLOB":
			case "NCLOB":
			case "LONG":
			case "ROWID":
			case "UROWID":
				return typeof(string);
			case "CHAR":
			case "NCHAR":
			case "CHARACTER":
				return typeLength == 1 ? typeof(char) : typeof(string);
			case "RAW":
				return typeLength == 16 ? typeof(Guid) : typeof(byte[]);
			case "LONG RAW":
			case "BLOB":
				return typeof(byte[]);
			case "DATE":
			case "TIMESTAMP":
			case "TIMESTAMP WITH LOCAL TIME ZONE":
				return typeof(DateTime);
			case "TIMESTAMP WITH TIME ZONE":
				return typeof(DateTimeOffset);
			case "BOOLEAN":
				return typeof(bool);
		}
		throw new SoftwareException("Unable to convert '{0}{1}' to .NET type", sqlType, length.HasValue ? " - " + length.Value : string.Empty);
	}

	/// <summary>
	/// Creates temporary tables as global temporary tables. Oracle has no in-memory tables.
	/// </summary>
	public override string FormatCreateTable(TableType tableType) {
		// A global temporary table keeps each session's rows apart
		switch (tableType) {
			case TableType.InMemory:
				throw new NotSupportedException("In memory tables are not supported in Oracle");
			case TableType.Temporary:
				return "CREATE GLOBAL TEMPORARY TABLE";
		}
		return "CREATE TABLE";
	}

	/// <summary>
	/// Keeps a temporary table's rows until the session ends, as temporary tables in the other dialects do.
	/// </summary>
	public override string FormatCreateTableEnd(TableType type) => type == TableType.Temporary ? " ON COMMIT PRESERVE ROWS" : string.Empty;

	public override ISQLBuilder CreateBuilder() => new OracleSQLBuilder();

	/// <summary>
	/// Selects from DUAL, which Oracle requires in a SELECT without a table.
	/// </summary>
	protected override ISQLBuilder EmitFromDummyTable() => Emit(" FROM DUAL");

	/// <summary>
	/// Names the bounded type with <paramref name="maxLen"/> as its length when that fits within <paramref name="maxBoundedLength"/>, and the unbounded
	/// type otherwise.
	/// </summary>
	private static string FormatBoundedType(string maxLen, int maxBoundedLength, string boundedType, string unboundedType) {
		// Lengths beyond the bounded type's limit, and MAX, need the unbounded type
		var length = ParseTypeLength(maxLen);
		return length <= maxBoundedLength ? $"{boundedType}({length})" : unboundedType;
	}
}
