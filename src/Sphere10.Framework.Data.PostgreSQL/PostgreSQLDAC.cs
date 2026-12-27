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
using System.Linq;
using System.Transactions;
using Npgsql;

namespace Sphere10.Framework.Data;

/// <summary>
/// Runs SQL against PostgreSQL through Npgsql, with <see cref="PostgreSQLBuilder"/> statements and a bulk insert through binary COPY.
/// </summary>
public class PostgreSQLDAC : DACBase {
	private static readonly TimeSpan MaxImporterTimeout = TimeSpan.FromMilliseconds(int.MaxValue);

	public PostgreSQLDAC(string connectionString, ILogger logger = null)
		: base(connectionString, logger) {
	}

	public override DBMSType DBMSType => DBMSType.PostgreSQL;

	public override IDbConnection CreateConnection() => new NpgsqlConnection(ConnectionString);

	public override ISQLBuilder CreateSQLBuilder() => new PostgreSQLBuilder();

	public override void EnlistInSystemTransaction(IDbConnection connection, Transaction transaction) {
		var npgsqlConnection = connection as NpgsqlConnection;
		if (npgsqlConnection == null)
			throw new ArgumentException("Not an NpgsqlConnection", nameof(connection));
		npgsqlConnection.EnlistTransaction(transaction);
	}

	/// <summary>
	/// Inserts the rows with a binary COPY ... FROM STDIN, within the scope's transaction or a transaction of its own. Columns are matched by name, and
	/// auto-increment columns are left to the database unless <see cref="BulkInsertOptions.KeepIdentity"/> is set. COPY writes kept identity values, even to
	/// columns declared GENERATED ALWAYS, without advancing their sequences. Each value is written as its column's type. Times without a time zone keep
	/// their clock time, times with a time zone are written in UTC, taking unspecified times as UTC, and numbers, Booleans and characters are converted to
	/// the column's type where they differ.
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

		// Binary COPY sends each value in its column's exact type, so the types are read on this connection, which also sees its temporary tables. pg_type
		// names each type, and outside pg_catalog the name is qualified by its schema, which is how Npgsql names data types
		var typeQueryBuilder = CreateSQLBuilder();
		typeQueryBuilder
			.Emit(@"SELECT a.attname AS ""ColumnName"", t.typname AS ""TypeName"",
	CASE WHEN n.nspname = 'pg_catalog' THEN t.typname ELSE n.nspname || '.' || t.typname END AS ""DataTypeName""
FROM pg_attribute a
	JOIN pg_type t ON t.oid = a.atttypid
	JOIN pg_namespace n ON n.oid = t.typnamespace
WHERE a.attrelid = ")
			.Literal(CreateSQLBuilder().TableName(table.TableName).ToString())
			.Emit("::regclass AND a.attnum > 0 AND NOT a.attisdropped");
		var tableColumnTypes = this.ExecuteQuery(typeQueryBuilder.ToString())
			.Rows
			.Cast<DataRow>()
			.ToDictionary(row => row.Get<string>("ColumnName"), row => (TypeName: row.Get<string>("TypeName"), DataTypeName: row.Get<string>("DataTypeName")));
		var columnTypes = columns
			.Select(column => tableColumnTypes.TryGetValue(column.ColumnName, out var columnType)
				? columnType
				: throw new SoftwareException("Table '{0}' has no column '{1}'", table.TableName, column.ColumnName))
			.ToArray();

		// Name the written columns in the COPY command
		var copyBuilder = CreateSQLBuilder();
		copyBuilder.Emit("COPY ").TableName(table.TableName).Emit(" (");
		foreach (var column in columns.WithDescriptions()) {
			if (column.Index > 0)
				copyBuilder.Emit(", ");
			copyBuilder.ColumnName(column.Item.ColumnName);
		}
		copyBuilder.Emit(") FROM STDIN (FORMAT BINARY)");
		Log.Debug(Environment.NewLine + copyBuilder);

		// Write every row through the connection's binary importer
		var connection = (NpgsqlConnection)((RestrictedConnection)scope.Connection).DangerousInternalConnection;
		var stopwatch = Stopwatch.StartNew();
		using (var importer = connection.BeginBinaryImport(copyBuilder.ToString())) {
			// The timeout limits each read and write as well as the whole insert. Zero leaves the connection's command timeout for each read and write, and
			// a longer timeout than the socket's whole milliseconds hold is clamped to the longest it takes
			if (timeout > TimeSpan.Zero)
				importer.Timeout = timeout < MaxImporterTimeout ? timeout : MaxImporterTimeout;
			foreach (var row in rows) {
				GetRemainingBulkInsertSeconds(timeout, stopwatch.Elapsed);
				importer.StartRow();
				for (var index = 0; index < columns.Length; index++) {
					var value = row[columns[index]];
					if (value == DBNull.Value)
						importer.WriteNull();
					else
						importer.Write(
							(columnTypes[index].TypeName, value) switch {
								// Npgsql refuses UTC times for a time without a time zone, so their clock time is written, as a literal would write it
								("timestamp", DateTime { Kind: DateTimeKind.Utc } utcTime) => DateTime.SpecifyKind(utcTime, DateTimeKind.Unspecified),
								("timestamp", DateTimeOffset offsetTime) => offsetTime.DateTime,
								// Npgsql writes only UTC times to a time with a time zone, so local times are converted and unspecified ones are taken as UTC
								("timestamptz", DateTime { Kind: DateTimeKind.Local } localTime) => localTime.ToUniversalTime(),
								("timestamptz", DateTime { Kind: DateTimeKind.Unspecified } unspecifiedTime) => DateTime.SpecifyKind(unspecifiedTime, DateTimeKind.Utc),
								("timestamptz", DateTimeOffset offsetTime) => offsetTime.ToUniversalTime(),
								// Numbers and Booleans are written as the column's type, and text columns from strings
								("int2", not short) => Tools.Object.ChangeType(value, typeof(short)),
								("int4", not int) => Tools.Object.ChangeType(value, typeof(int)),
								("int8", not long) => Tools.Object.ChangeType(value, typeof(long)),
								("float4", not float) => Tools.Object.ChangeType(value, typeof(float)),
								("float8", not double) => Tools.Object.ChangeType(value, typeof(double)),
								("numeric", not decimal) => Tools.Object.ChangeType(value, typeof(decimal)),
								("bool", not bool) => Tools.Object.ChangeType(value, typeof(bool)),
								("bpchar" or "varchar" or "text", char character) => character.ToString(),
								_ => value
							},
							columnTypes[index].DataTypeName
						);
				}
			}

			// Disposing the importer without completing it cancels the COPY
			importer.Complete();
		}
		if (ownsTransaction)
			scope.Commit();
	}

	/// <summary>
	/// Describes each column of the current schema's base tables in one row. A column in several unique or foreign keys reports the first by name, and
	/// identity columns and columns that default to a sequence are auto-increment.
	/// </summary>
	protected override DataTable GetDenormalizedTableDescriptions()
		=> this.ExecuteQuery(
			@"SELECT
	c.table_name AS ""TableName"",
	c.column_name AS ""ColumnName"",
	c.ordinal_position AS ""Position"",
	UPPER(c.data_type) AS ""Type"",
	COALESCE(c.character_maximum_length, 0) AS ""Length"",
	COALESCE(c.numeric_precision, 0)::int AS ""Precision"",
	COALESCE(c.numeric_scale, 0)::int AS ""Scale"",
	CASE WHEN c.is_nullable = 'YES' THEN '1' ELSE '0' END AS ""IsNullable"",
	(SELECT MIN(kcu.constraint_name)
		FROM information_schema.key_column_usage kcu
			JOIN information_schema.table_constraints tc ON tc.constraint_schema = kcu.constraint_schema AND tc.constraint_name = kcu.constraint_name
				AND tc.table_name = kcu.table_name
		WHERE kcu.table_schema = c.table_schema AND kcu.table_name = c.table_name AND kcu.column_name = c.column_name
			AND tc.constraint_type = 'UNIQUE') AS ""UniqueName"",
	(SELECT MIN(kcu.constraint_name)
		FROM information_schema.key_column_usage kcu
			JOIN information_schema.table_constraints tc ON tc.constraint_schema = kcu.constraint_schema AND tc.constraint_name = kcu.constraint_name
				AND tc.table_name = kcu.table_name
		WHERE kcu.table_schema = c.table_schema AND kcu.table_name = c.table_name AND kcu.column_name = c.column_name
			AND tc.constraint_type = 'PRIMARY KEY') AS ""PrimaryKeyName"",
	CASE WHEN c.is_identity = 'YES' OR c.column_default LIKE 'nextval(%' THEN '1' ELSE '0' END AS ""IsAutoIncrement"",
	NULL AS ""Sequence"",
	fk.constraint_name AS ""ForeignKeyName"",
	fk.reference_table AS ""ReferenceTableName"",
	fk.reference_column AS ""ReferenceColumnName"",
	CASE WHEN fk.update_action = 'c' THEN '1' ELSE '0' END AS ""CascadeUpdate"",
	CASE WHEN fk.delete_action = 'c' THEN '1' ELSE '0' END AS ""CascadeDelete""
FROM
	information_schema.columns c
	JOIN information_schema.tables t ON t.table_schema = c.table_schema AND t.table_name = c.table_name AND t.table_type = 'BASE TABLE'
	LEFT JOIN LATERAL (
		SELECT
			con.conname AS constraint_name,
			rt.relname AS reference_table,
			ra.attname AS reference_column,
			con.confupdtype AS update_action,
			con.confdeltype AS delete_action
		FROM pg_constraint con
			JOIN pg_class ct ON ct.oid = con.conrelid
			JOIN pg_namespace ns ON ns.oid = ct.relnamespace
			CROSS JOIN LATERAL unnest(con.conkey, con.confkey) AS k(column_number, reference_column_number)
			JOIN pg_attribute ca ON ca.attrelid = con.conrelid AND ca.attnum = k.column_number
			JOIN pg_class rt ON rt.oid = con.confrelid
			JOIN pg_attribute ra ON ra.attrelid = con.confrelid AND ra.attnum = k.reference_column_number
		WHERE con.contype = 'f' AND ns.nspname = c.table_schema AND ct.relname = c.table_name AND ca.attname = c.column_name
		ORDER BY con.conname
		LIMIT 1
	) fk ON TRUE
WHERE
	c.table_schema = current_schema()
ORDER BY c.table_name, c.ordinal_position"
		);

	protected override DataTable GetDenormalizedTriggerDescriptions()
		=> this.ExecuteQuery(@"SELECT trigger_name AS ""Name"" FROM information_schema.triggers WHERE trigger_schema = current_schema()");
}
