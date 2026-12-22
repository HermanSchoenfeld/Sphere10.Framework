// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Transactions;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;

namespace Sphere10.Framework.Data;

/// <summary>
/// Runs SQL against Oracle through ODP.NET (Oracle.ManagedDataAccess), with <see cref="OracleSQLBuilder"/> statements sent one per command, and a bulk
/// insert that binds its rows as arrays.
/// </summary>
public class OracleDAC : DACBase {
	private const int ArrayBindBatchSize = 10000;

	public OracleDAC(string connectionString, ILogger logger = null)
		: base(connectionString, logger) {
	}

	public override DBMSType DBMSType => DBMSType.Oracle;

	public override IDbConnection CreateConnection() => new OracleConnection(ConnectionString);

	public override ISQLBuilder CreateSQLBuilder() => new OracleSQLBuilder();

	public override void EnlistInSystemTransaction(IDbConnection connection, Transaction transaction) {
		var oracleConnection = connection as OracleConnection;
		if (oracleConnection == null)
			throw new ArgumentException("Not an OracleConnection", nameof(connection));
		oracleConnection.EnlistTransaction(transaction);
	}

	/// <summary>
	/// Inserts the rows with one INSERT whose parameters ODP.NET binds as arrays, sending up to 10,000 rows per round trip, within the scope's transaction
	/// or a transaction of its own. Being an ordinary INSERT, it applies constraints, triggers, defaults and identity columns. Columns are matched by name,
	/// and auto-increment columns are left to the database unless <see cref="BulkInsertOptions.KeepIdentity"/> is set, which a GENERATED ALWAYS identity
	/// column refuses. Each array is bound as its column's type, so Guids are written as their <see cref="Guid.ToByteArray"/> bytes and Booleans as 1 or 0
	/// in number columns, as the builder's literals write them.
	/// </summary>
	public override void BulkInsert(DataTable table, BulkInsertOptions bulkInsertOptions, TimeSpan timeout) {
		// Write the columns that the database does not generate, from the rows that are not deleted
		var columns = GetBulkInsertColumns(table, bulkInsertOptions);
		var rows = GetBulkInsertRows(table);
		Guard.Argument(columns.Length > 0, nameof(table), "The table has no columns to insert");
		if (rows.Length == 0)
			return;

		// Join the caller's transaction, or insert every row within one transaction of its own
		using var scope = this.EnterScope();
		var ownsTransaction = !scope.ParticipatesWithinTransaction;
		if (ownsTransaction)
			scope.BeginTransaction();

		// Each array is bound as its column's type, which the data dictionary gives on this connection, where the session's temporary tables are listed too.
		// The builder quotes names, so they match the dictionary's exactly
		var typeQueryBuilder = CreateSQLBuilder();
		typeQueryBuilder
			.Emit(@"SELECT COLUMN_NAME AS ""ColumnName"", DATA_TYPE AS ""DataType"" FROM USER_TAB_COLUMNS WHERE TABLE_NAME = ")
			.Literal(table.TableName.Trim('"'));
		var tableColumnTypes = this.ExecuteQuery(typeQueryBuilder.ToString())
			.Rows
			.Cast<DataRow>()
			.ToDictionary(row => row.Get<string>("ColumnName"), row => row.Get<string>("DataType"), StringComparer.Ordinal);
		var columnTypes = columns
			.Select(column => tableColumnTypes.TryGetValue(column.ColumnName, out var dataType)
				? dataType switch {
					"NUMBER" or "FLOAT" => OracleDbType.Decimal,
					"BINARY_FLOAT" => OracleDbType.BinaryFloat,
					"BINARY_DOUBLE" => OracleDbType.BinaryDouble,
					"BOOLEAN" => OracleDbType.Boolean,
					"CHAR" => OracleDbType.Char,
					"NCHAR" => OracleDbType.NChar,
					"VARCHAR2" => OracleDbType.Varchar2,
					"NVARCHAR2" => OracleDbType.NVarchar2,
					"CLOB" => OracleDbType.Clob,
					"NCLOB" => OracleDbType.NClob,
					"RAW" => OracleDbType.Raw,
					"BLOB" => OracleDbType.Blob,
					"DATE" => OracleDbType.Date,
					_ when dataType.EndsWith("WITH LOCAL TIME ZONE") => OracleDbType.TimeStampLTZ,
					_ when dataType.EndsWith("WITH TIME ZONE") => OracleDbType.TimeStampTZ,
					_ when dataType.StartsWith("TIMESTAMP") => OracleDbType.TimeStamp,
					_ when dataType.StartsWith("INTERVAL DAY") => OracleDbType.IntervalDS,
					_ => throw new NotSupportedException($"The bulk insert cannot bind column '{column.ColumnName}' of type {dataType}")
				}
				: throw new SoftwareException("Table '{0}' has no column '{1}'", table.TableName, column.ColumnName))
			.ToArray();

		// Name the written columns, with a positional parameter for each
		var insertBuilder = CreateSQLBuilder();
		insertBuilder.Emit("INSERT INTO ").TableName(table.TableName).Emit(" (");
		foreach (var column in columns.WithDescriptions()) {
			if (column.Index > 0)
				insertBuilder.Emit(", ");
			insertBuilder.ColumnName(column.Item.ColumnName);
		}
		insertBuilder.Emit(") VALUES (");
		for (var index = 0; index < columns.Length; index++)
			insertBuilder.Emit(index > 0 ? ", :p{0}" : ":p{0}", index);
		insertBuilder.Emit(")");
		Log.Debug(Environment.NewLine + insertBuilder);

		// Prepare one command within the transaction, with a parameter of the column's type for each column
		var connection = (OracleConnection)((RestrictedConnection)scope.Connection).DangerousInternalConnection;
		using (var command = connection.CreateCommand()) {
			command.CommandText = insertBuilder.ToString();
			if (scope.Transaction != null)
				((IDbCommand)command).Transaction = ((RestrictedTransaction)scope.Transaction).DangerousInternalTransaction;
			var parameters = new OracleParameter[columns.Length];
			for (var index = 0; index < columns.Length; index++)
				parameters[index] = command.Parameters.Add(new OracleParameter { OracleDbType = columnTypes[index] });

			// Send the rows in batches, binding one array per column, and give each batch the time that is left of the timeout
			var stopwatch = Stopwatch.StartNew();
			foreach (var batch in rows.Chunk(ArrayBindBatchSize)) {
				command.CommandTimeout = GetRemainingBulkInsertSeconds(timeout, stopwatch.Elapsed);
				command.ArrayBindCount = batch.Length;
				for (var index = 0; index < columns.Length; index++)
					parameters[index].Value = batch
						.Select(row => (columnTypes[index], row[columns[index]]) switch {
							(_, DBNull) => DBNull.Value,
							// Guids are stored as their ToByteArray bytes, as the builder's HEXTORAW literals write them, and Booleans as 1 or 0 in numbers
							(OracleDbType.Raw or OracleDbType.Blob, Guid guid) => guid.ToByteArray(),
							(OracleDbType.Decimal, bool flag) => flag ? 1m : 0m,
							(OracleDbType.Decimal, var number) => Convert.ToDecimal(number, CultureInfo.InvariantCulture),
							(OracleDbType.BinaryFloat, var number) => Convert.ToSingle(number, CultureInfo.InvariantCulture),
							(OracleDbType.BinaryDouble, var number) => Convert.ToDouble(number, CultureInfo.InvariantCulture),
							(OracleDbType.Char or OracleDbType.NChar or OracleDbType.Varchar2 or OracleDbType.NVarchar2 or OracleDbType.Clob or OracleDbType.NClob,
								char character) => character.ToString(),
							// A time with a time zone keeps its offset, and UTC times are marked as UTC
							(OracleDbType.TimeStampTZ, DateTimeOffset offsetTime)
								=> new OracleTimeStampTZ(offsetTime.DateTime, (offsetTime.Offset < TimeSpan.Zero ? "-" : "+") + offsetTime.Offset.ToString(@"hh\:mm")),
							(OracleDbType.TimeStampTZ, DateTime { Kind: DateTimeKind.Utc } utcTime) => new OracleTimeStampTZ(utcTime, "+00:00"),
							// A local time zone column takes the instant in the session's time zone, which ODP.NET sets to this machine's unless configured
							(OracleDbType.TimeStampLTZ, DateTimeOffset offsetTime) => offsetTime.LocalDateTime,
							// Times without a time zone keep their clock time
							(OracleDbType.Date or OracleDbType.TimeStamp, DateTimeOffset offsetTime) => offsetTime.DateTime,
							(_, var value) => value
						})
						.ToArray();
				command.ExecuteNonQuery();
			}
		}
		if (ownsTransaction)
			scope.Commit();
	}

	protected override IEnumerable<string> GetBatches(ISQLBuilder sqlBuilder) {
		// ODP.NET runs one statement per command, and transactions belong to the DAC scope.
		return
			sqlBuilder
				.Statements
				.Where(s => s.Type != SQLStatementType.TCL && !string.IsNullOrWhiteSpace(s.SQL))
				.Select(s => s.SQL.Trim());
	}

	/// <summary>
	/// Describes each column of the user's tables in one row. The type carries its precision and scale or length, such as <c>NUMBER(10,0)</c> or
	/// <c>RAW(16)</c>, so that <see cref="OracleSQLBuilder.ConvertSQLTypeToType"/> can tell integers, Booleans and Guids apart, and lengths of
	/// character columns count characters rather than bytes. A column in several unique or foreign keys reports the first by name, and foreign keys
	/// may reference tables of other schemas. Oracle has no cascading updates.
	/// </summary>
	protected override DataTable GetDenormalizedTableDescriptions()
		=> this.ExecuteQuery(
			@"SELECT
	tc.TABLE_NAME AS ""TableName"",
	tc.COLUMN_NAME AS ""ColumnName"",
	tc.COLUMN_ID AS ""Position"",
	CASE
		WHEN tc.DATA_TYPE = 'NUMBER' AND tc.DATA_PRECISION IS NOT NULL THEN 'NUMBER(' || tc.DATA_PRECISION || ',' || NVL(tc.DATA_SCALE, 0) || ')'
		WHEN tc.DATA_TYPE IN ('RAW', 'CHAR', 'NCHAR', 'VARCHAR2', 'NVARCHAR2')
			THEN tc.DATA_TYPE || '(' || CASE WHEN tc.CHAR_LENGTH > 0 THEN tc.CHAR_LENGTH ELSE tc.DATA_LENGTH END || ')'
		ELSE tc.DATA_TYPE
	END AS ""Type"",
	CASE WHEN tc.CHAR_LENGTH > 0 THEN tc.CHAR_LENGTH ELSE NVL(tc.DATA_LENGTH, 0) END AS ""Length"",
	NVL(tc.DATA_PRECISION, 0) AS ""Precision"",
	NVL(tc.DATA_SCALE, 0) AS ""Scale"",
	CASE WHEN tc.NULLABLE = 'Y' THEN '1' ELSE '0' END AS ""IsNullable"",
	(SELECT MIN(uc.CONSTRAINT_NAME)
		FROM USER_CONS_COLUMNS ucc
			JOIN USER_CONSTRAINTS uc ON uc.OWNER = ucc.OWNER AND uc.CONSTRAINT_NAME = ucc.CONSTRAINT_NAME
		WHERE ucc.TABLE_NAME = tc.TABLE_NAME AND ucc.COLUMN_NAME = tc.COLUMN_NAME AND uc.CONSTRAINT_TYPE = 'U') AS ""UniqueName"",
	(SELECT MIN(uc.CONSTRAINT_NAME)
		FROM USER_CONS_COLUMNS ucc
			JOIN USER_CONSTRAINTS uc ON uc.OWNER = ucc.OWNER AND uc.CONSTRAINT_NAME = ucc.CONSTRAINT_NAME
		WHERE ucc.TABLE_NAME = tc.TABLE_NAME AND ucc.COLUMN_NAME = tc.COLUMN_NAME AND uc.CONSTRAINT_TYPE = 'P') AS ""PrimaryKeyName"",
	CASE WHEN tc.IDENTITY_COLUMN = 'YES' THEN '1' ELSE '0' END AS ""IsAutoIncrement"",
	NULL AS ""Sequence"",
	fk.CONSTRAINT_NAME AS ""ForeignKeyName"",
	fk.REFERENCE_TABLE AS ""ReferenceTableName"",
	fk.REFERENCE_COLUMN AS ""ReferenceColumnName"",
	'0' AS ""CascadeUpdate"",
	CASE WHEN fk.DELETE_RULE = 'CASCADE' THEN '1' ELSE '0' END AS ""CascadeDelete""
FROM
	USER_TAB_COLUMNS tc
	JOIN USER_TABLES t ON t.TABLE_NAME = tc.TABLE_NAME AND t.DROPPED = 'NO'
	LEFT JOIN (
		SELECT
			ucc.TABLE_NAME,
			ucc.COLUMN_NAME,
			uc.CONSTRAINT_NAME,
			uc.DELETE_RULE,
			rcc.TABLE_NAME AS REFERENCE_TABLE,
			rcc.COLUMN_NAME AS REFERENCE_COLUMN,
			ROW_NUMBER() OVER (PARTITION BY ucc.TABLE_NAME, ucc.COLUMN_NAME ORDER BY uc.CONSTRAINT_NAME) AS CONSTRAINT_RANK
		FROM USER_CONSTRAINTS uc
			JOIN USER_CONS_COLUMNS ucc ON ucc.OWNER = uc.OWNER AND ucc.CONSTRAINT_NAME = uc.CONSTRAINT_NAME
			JOIN ALL_CONS_COLUMNS rcc ON rcc.OWNER = uc.R_OWNER AND rcc.CONSTRAINT_NAME = uc.R_CONSTRAINT_NAME AND rcc.POSITION = ucc.POSITION
		WHERE uc.CONSTRAINT_TYPE = 'R'
	) fk ON fk.TABLE_NAME = tc.TABLE_NAME AND fk.COLUMN_NAME = tc.COLUMN_NAME AND fk.CONSTRAINT_RANK = 1
WHERE
	tc.TABLE_NAME NOT LIKE 'BIN$%'
ORDER BY tc.TABLE_NAME, tc.COLUMN_ID"
		);

	protected override DataTable GetDenormalizedTriggerDescriptions() => this.ExecuteQuery(@"SELECT TRIGGER_NAME AS ""Name"" FROM USER_TRIGGERS");
}
