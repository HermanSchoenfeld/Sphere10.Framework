// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Sphere10.Framework.Data;

/// <summary>
/// Builds MySQL scripts, with end-of-query limits, user variables, temporary tables, many-row VALUES inserts and the column types that MySqlConnector
/// reads. Scripts that use variables need a connection that allows user variables, as <see cref="MySQLDAC"/> creates.
/// </summary>
public class MySQLBuilder : SQLBuilderBase {
	private const int MaxVariableLength = 255;
	private const long MaxTextBytes = 65535;
	private const long MaxMediumTextBytes = 16777215;
	private const int RowsPerInsertStatement = 1000;

	protected override SQLQueryResultLimitPosition QueryResultLimitPosition => SQLQueryResultLimitPosition.EndOfQuery;

	public override ISQLBuilder BeginTransaction() => Emit("START TRANSACTION").EndOfStatement(SQLStatementType.TCL);

	public override ISQLBuilder CommitTransaction() => Emit("COMMIT").EndOfStatement(SQLStatementType.TCL);

	public override ISQLBuilder RollbackTransaction() => Emit("ROLLBACK").EndOfStatement(SQLStatementType.TCL);

	public override ISQLBuilder ObjectName(string objectName) {
		if (objectName.StartsWith("`"))
			return Emit(objectName);
		return Emit("`").Emit(objectName).Emit("`");
	}

	public override ISQLBuilder DisableAutoIncrementID(string table) {
		// MySQL allows explicit values in auto_increment columns without needing to disable
		return this;
	}

	public override ISQLBuilder EnableAutoIncrementID(string table) {
		// MySQL allows explicit values in auto_increment columns without needing to enable
		return this;
	}

	/// <summary>
	/// Drops a table. Temporary and in-memory tables are dropped with DROP TEMPORARY TABLE, which never drops a permanent table of the same name.
	/// </summary>
	public override ISQLBuilder DropTable(string tableName, TableType tableType)
		=> Emit(tableType == TableType.Persistent ? "DROP TABLE " : "DROP TEMPORARY TABLE ").TableName(tableName, tableType).EndOfStatement(SQLStatementType.DDL);

	/// <summary>
	/// Inserts the rows with multi-row INSERT ... VALUES statements of at most 1000 rows each.
	/// </summary>
	public override ISQLBuilder InsertMany(string table, IEnumerable<string> columns, IEnumerable<IEnumerable<object>> values)
		=> InsertManyAsRowValues(table, columns, values, RowsPerInsertStatement);

	public override ISQLBuilder NextSequenceValue(string sequenceName)
		=> throw new NotSupportedException("MySQL does not support sequences (prior to 8.0.18 consider auto_increment)");

	public override ISQLBuilder GetLastIdentity(string hint = null) => Emit("LAST_INSERT_ID()");

	/// <summary>
	/// Emits <c>() VALUES ()</c>, MySQL's form of an insert that gives every column its default.
	/// </summary>
	public override ISQLBuilder DefaultValues() => Emit("() VALUES ()");

	public override ISQLBuilder VariableName(string variableName) => Emit("@").Emit(variableName);

	/// <summary>
	/// Declares a user variable by setting it to NULL. User variables live as long as the connection, so this clears any value an earlier script left.
	/// </summary>
	public override ISQLBuilder DeclareVariable(string variableName, Type type) {
		// Count the declaration, as every dialect does, and clear the variable
		VariableDeclarationCount++;
		return Emit("SET ").VariableName(variableName).Emit(" = NULL").EndOfStatement();
	}

	/// <summary>
	/// Assigns a value to a user variable with SET.
	/// </summary>
	public override ISQLBuilder AssignVariable(string variableName, object value) => Emit("SET ").VariableName(variableName).Emit(" = ").Literal(value).EndOfStatement();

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
	/// Emits a literal value. Text doubles its single quotes, which MySQL reads the same way in every SQL mode. Text with a backslash is a hexadecimal
	/// literal of its UTF-8 bytes with a <c>_utf8mb4</c> introducer, because MySQL reads a backslash in a quoted literal as an escape character unless
	/// the NO_BACKSLASH_ESCAPES mode is set, which the builder cannot know. Binary values are hexadecimal literals.
	/// </summary>
	public override ISQLBuilder Literal(object value) {
		// A missing value is NULL
		if (value == null || value == DBNull.Value)
			return Emit("NULL");

		// Text and binary values have MySQL literals, and other values the ANSI ones
		TypeSwitch.For(
			value,
			TypeSwitch.Case<string>(text => EmitTextLiteral(text)),
			TypeSwitch.Case<char>(character => EmitTextLiteral(character.ToString())),
			TypeSwitch.Case<byte[]>(bytes => Emit("X'").Emit(bytes.ToHexString(true)).Emit("'")),
			TypeSwitch.Default(() => base.Literal(value))
		);
		return this;
	}

	/// <summary>
	/// Converts a .NET type to a MySQL column type. Text is utf8mb4 when <paramref name="preferUnicode"/> is set and latin1 otherwise. Text and binary
	/// values of up to 255 characters or bytes are VARCHAR or VARBINARY, and longer ones take the smallest TEXT or BLOB type that holds
	/// <paramref name="maxLen"/>, which keeps rows within MySQL's row size limit.
	/// </summary>
	/// <param name="type">The .NET type.</param>
	/// <param name="preferUnicode">Whether text columns use the utf8mb4 character set.</param>
	/// <param name="maxLen">The maximum length of text and binary values, or "MAX".</param>
	public override string ConvertTypeToSQLType(Type type, bool preferUnicode = true, string maxLen = "4000") {
		// MySQL has no national character types, so the character set decides whether text is Unicode
		var characterSet = preferUnicode ? " CHARACTER SET utf8mb4" : " CHARACTER SET latin1";
		var bytesPerCharacter = preferUnicode ? 4 : 1;

		// Map the type to its MySQL column type, sizing text and binary types to maxLen
		string retval = null;
		TypeSwitch.ForType(type,
			TypeSwitch.Case<char>(() => retval = "CHAR(1)" + characterSet),
			TypeSwitch.Case<string>(() => retval = FormatVariableLengthType(maxLen, bytesPerCharacter, "VARCHAR", "TEXT", "MEDIUMTEXT", "LONGTEXT") + characterSet),
			TypeSwitch.Case<byte>(() => retval = "TINYINT UNSIGNED"),
			TypeSwitch.Case<bool>(() => retval = "TINYINT(1)"),
			TypeSwitch.Case<Guid>(() => retval = "CHAR(36) CHARACTER SET ascii"),
			TypeSwitch.Case<short>(() => retval = "SMALLINT"),
			TypeSwitch.Case<int>(() => retval = "INT"),
			TypeSwitch.Case<long>(() => retval = "BIGINT"),
			TypeSwitch.Case<decimal>(() => retval = "DECIMAL(19,4)"),
			TypeSwitch.Case<float>(() => retval = "FLOAT"),
			TypeSwitch.Case<double>(() => retval = "DOUBLE"),
			TypeSwitch.Case<DateTime>(() => retval = "DATETIME(3)"),
			TypeSwitch.Case<byte[]>(() => retval = FormatVariableLengthType(maxLen, 1, "VARBINARY", "BLOB", "MEDIUMBLOB", "LONGBLOB"))
		);
		if (retval == null)
			throw new SoftwareException("Unable to convert type '{0}' to sql type.", type);
		return retval;
	}

	/// <summary>
	/// Converts a MySQL column type to the .NET type that MySqlConnector reads. The full column type, such as <c>tinyint(1)</c> or <c>int unsigned</c>,
	/// tells Booleans and unsigned integers apart, and <c>CHAR(36)</c> is a <see cref="Guid"/>.
	/// </summary>
	/// <param name="sqlType">The column type.</param>
	/// <param name="length">The character length, used when <paramref name="sqlType"/> gives none.</param>
	public override Type ConvertSQLTypeToType(string sqlType, int? length) {
		// ENUM and SET list quoted members, which may hold parentheses, so they are recognised before the type is split
		var upperType = sqlType.Trim().ToUpperInvariant();
		if (upperType.StartsWith("ENUM(") || upperType.StartsWith("SET(") || upperType.IsIn("ENUM", "SET"))
			return typeof(string);

		// The first word names the type, UNSIGNED widens integers, and the first argument is the length or display width
		var (name, arguments) = SplitSQLType(sqlType);
		var typeLength = arguments.Length > 0 ? arguments[0] : length > 0 ? length : null;
		var words = name.Split(' ');
		var unsigned = words.Contains("UNSIGNED");
		switch (words[0]) {
			case "BOOL":
			case "BOOLEAN":
				return typeof(bool);
			case "TINYINT":
				// MySQL stores BOOLEAN as TINYINT(1), which MySqlConnector reads as a Boolean
				if (typeLength == 1)
					return typeof(bool);
				return unsigned ? typeof(byte) : typeof(sbyte);
			case "SMALLINT":
				return unsigned ? typeof(ushort) : typeof(short);
			case "MEDIUMINT":
			case "INT":
			case "INTEGER":
				return unsigned ? typeof(uint) : typeof(int);
			case "BIGINT":
				return unsigned ? typeof(ulong) : typeof(long);
			case "BIT":
				return typeLength is null or 1 ? typeof(bool) : typeof(ulong);
			case "DECIMAL":
			case "DEC":
			case "NUMERIC":
			case "FIXED":
				return typeof(decimal);
			case "FLOAT":
				return typeof(float);
			case "DOUBLE":
			case "REAL":
				return typeof(double);
			case "CHAR":
				// MySqlConnector reads CHAR(36) as a Guid
				if (typeLength == 36)
					return typeof(Guid);
				return typeLength == 1 ? typeof(char) : typeof(string);
			case "VARCHAR":
			case "TINYTEXT":
			case "TEXT":
			case "MEDIUMTEXT":
			case "LONGTEXT":
			case "JSON":
				return typeof(string);
			case "BINARY":
			case "VARBINARY":
			case "TINYBLOB":
			case "BLOB":
			case "MEDIUMBLOB":
			case "LONGBLOB":
				return typeof(byte[]);
			case "DATE":
			case "DATETIME":
			case "TIMESTAMP":
				return typeof(DateTime);
			case "TIME":
				return typeof(TimeSpan);
			case "YEAR":
				return typeof(int);
		}
		throw new SoftwareException("Unable to convert '{0}{1}' to .NET type", sqlType, length.HasValue ? " - " + length.Value : string.Empty);
	}

	/// <summary>
	/// Creates temporary tables with CREATE TEMPORARY TABLE. An in-memory table is a temporary table that <see cref="FormatCreateTableEnd"/> puts in the MEMORY engine.
	/// </summary>
	public override string FormatCreateTable(TableType tableType) => tableType == TableType.Persistent ? "CREATE TABLE" : "CREATE TEMPORARY TABLE";

	/// <summary>
	/// Puts in-memory tables in the MEMORY engine, which cannot hold TEXT or BLOB columns.
	/// </summary>
	public override string FormatCreateTableEnd(TableType type) => type == TableType.InMemory ? " ENGINE=MEMORY" : string.Empty;

	public override ISQLBuilder CreateBuilder() => new MySQLBuilder();

	/// <summary>
	/// Selects from DUAL, which every MySQL version accepts before a WHERE clause.
	/// </summary>
	protected override ISQLBuilder EmitFromDummyTable() => Emit(" FROM DUAL");

	/// <summary>
	/// Names the type that holds values of <paramref name="maxLen"/> characters or bytes. Up to 255 the variable-length type keeps them in the row, and
	/// beyond that the smallest of the small, medium and large types that holds their bytes.
	/// </summary>
	private static string FormatVariableLengthType(string maxLen, int bytesPerCharacter, string variableType, string smallType, string mediumType, string largeType) {
		// MAX, or no length, asks for the largest type
		var length = ParseTypeLength(maxLen);
		if (length == null)
			return largeType;

		// Short values stay inline in the row, and longer ones take the smallest type that holds their bytes
		if (length <= MaxVariableLength)
			return $"{variableType}({length})";
		var bytes = (long)length.Value * bytesPerCharacter;
		if (bytes <= MaxTextBytes)
			return smallType;
		return bytes <= MaxMediumTextBytes ? mediumType : largeType;
	}

	/// <summary>
	/// Emits text as a literal that reads back unchanged in every SQL mode, quoted with its single quotes doubled, or as UTF-8 hexadecimal when it holds a
	/// backslash.
	/// </summary>
	private void EmitTextLiteral(string text) {
		// A backslash means one thing with NO_BACKSLASH_ESCAPES and another without it, while hexadecimal text means the same in both
		if (text.Contains('\\'))
			Emit("_utf8mb4 X'").Emit(Encoding.UTF8.GetBytes(text).ToHexString(true)).Emit("'");
		else
			Emit("'").Emit(text.Replace("'", "''")).Emit("'");
	}
}
