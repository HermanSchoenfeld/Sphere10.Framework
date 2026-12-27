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
using System.Linq;
using System.Transactions;
using MySqlConnector;

namespace Sphere10.Framework.Data;

/// <summary>
/// Runs SQL against MySQL through MySqlConnector, with <see cref="MySQLBuilder"/> statements and a bulk insert through <see cref="MySqlBulkCopy"/>.
/// </summary>
public class MySQLDAC : DACBase {
	private const string AllowUserVariablesOption = "AllowUserVariables";

	public MySQLDAC(string connectionString, ILogger logger = null)
		: base(connectionString, logger) {
	}

	public override DBMSType DBMSType => DBMSType.MySQL;

	/// <summary>
	/// Creates a connection that allows user variables, which <see cref="MySQLBuilder"/> scripts declare as <c>@name</c>, unless the connection string
	/// sets AllowUserVariables itself. MySqlConnector otherwise reads every <c>@name</c> as a command parameter and rejects the script.
	/// </summary>
	public override IDbConnection CreateConnection() {
		// Allow user variables unless the connection string sets the option itself
		var connectionString = new MySqlConnectionStringBuilder(ConnectionString);
		if (!connectionString.ContainsKey(AllowUserVariablesOption))
			connectionString.AllowUserVariables = true;
		return new MySqlConnection(connectionString.ConnectionString);
	}

	public override ISQLBuilder CreateSQLBuilder() {
		return new MySQLBuilder();
	}

	public override void EnlistInSystemTransaction(IDbConnection connection, Transaction transaction) {
		var mysqlConnection = connection as MySqlConnection;
		if (mysqlConnection == null)
			throw new ArgumentException("Not a MySqlConnection", nameof(connection));
		mysqlConnection.EnlistTransaction(transaction);
	}

	/// <summary>
	/// Inserts the rows with <see cref="MySqlBulkCopy"/>, which streams them through LOAD DATA LOCAL INFILE, within the scope's transaction or a transaction
	/// of its own. Columns are matched by name, and auto-increment columns are left to the database unless <see cref="BulkInsertOptions.KeepIdentity"/> is set.
	/// The connection string must set AllowLoadLocalInfile=true and the server must enable local_infile. <see cref="MySqlBulkCopy"/> throws when the server
	/// skips rows, as it does for duplicate keys, and LOAD DATA LOCAL reports truncated or converted values as warnings rather than errors, so a message at
	/// the Warning or Error level fails the insert. Notes, such as a decimal rounded to its column's scale or a time dropped from a DATE, do not.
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

		// Copy into the quoted table name, with the timeout rounded up to whole seconds, so that a timeout under a second does not become zero, which
		// means no limit
		var bulkCopy = new MySqlBulkCopy(
			(MySqlConnection)((RestrictedConnection)scope.Connection).DangerousInternalConnection,
			(MySqlTransaction)(scope.Transaction as RestrictedTransaction)?.DangerousInternalTransaction
		) {
			DestinationTableName = CreateSQLBuilder().TableName(table.TableName).ToString(),
			BulkCopyTimeout = GetRemainingBulkInsertSeconds(timeout, TimeSpan.Zero)
		};

		// Map each written column by name, which MySqlBulkCopy quotes itself
		foreach (var column in columns)
			bulkCopy.ColumnMappings.Add(new MySqlBulkCopyColumnMapping(column.Ordinal, column.ColumnName));
		var result = bulkCopy.WriteToServer(rows, table.Columns.Count);

		// MySqlBulkCopy throws when the server skips rows, but truncated or converted values only raise warnings. Notes report values the column
		// adjusted as designed, such as rounding to its scale, so they pass
		var warnings = result.Warnings
			.Where(warning => warning.Level?.ToUpperInvariant() is "WARNING" or "ERROR")
			.Select(warning => warning.Message)
			.ToArray();
		if (warnings.Length > 0)
			throw new SoftwareException("The bulk insert into '{0}' raised warnings: {1}", table.TableName, string.Join("; ", warnings));
		if (ownsTransaction)
			scope.Commit();
	}

	/// <summary>
	/// Describes each column of the database's base tables in one row. The type is the full column type, such as <c>INT UNSIGNED</c> or <c>TINYINT(1)</c>,
	/// so that <see cref="MySQLBuilder.ConvertSQLTypeToType"/> can tell Booleans and unsigned integers apart. A column in several unique or foreign keys
	/// reports the first by name.
	/// </summary>
	protected override DataTable GetDenormalizedTableDescriptions()
		=> this.ExecuteQuery(
			@"SELECT
	c.TABLE_NAME AS TableName,
	c.COLUMN_NAME AS ColumnName,
	c.ORDINAL_POSITION AS Position,
	UPPER(c.COLUMN_TYPE) AS Type,
	LEAST(COALESCE(c.CHARACTER_MAXIMUM_LENGTH, 0), 2147483647) AS Length,
	COALESCE(c.NUMERIC_PRECISION, 0) AS `Precision`,
	COALESCE(c.NUMERIC_SCALE, 0) AS `Scale`,
	CASE WHEN c.IS_NULLABLE = 'YES' THEN '1' ELSE '0' END AS IsNullable,
	(SELECT MIN(kcu.CONSTRAINT_NAME)
		FROM information_schema.KEY_COLUMN_USAGE kcu
			JOIN information_schema.TABLE_CONSTRAINTS tc ON tc.CONSTRAINT_SCHEMA = kcu.CONSTRAINT_SCHEMA AND tc.TABLE_NAME = kcu.TABLE_NAME
				AND tc.CONSTRAINT_NAME = kcu.CONSTRAINT_NAME
		WHERE kcu.TABLE_SCHEMA = c.TABLE_SCHEMA AND kcu.TABLE_NAME = c.TABLE_NAME AND kcu.COLUMN_NAME = c.COLUMN_NAME
			AND tc.CONSTRAINT_TYPE = 'UNIQUE') AS UniqueName,
	(SELECT MIN(kcu.CONSTRAINT_NAME)
		FROM information_schema.KEY_COLUMN_USAGE kcu
			JOIN information_schema.TABLE_CONSTRAINTS tc ON tc.CONSTRAINT_SCHEMA = kcu.CONSTRAINT_SCHEMA AND tc.TABLE_NAME = kcu.TABLE_NAME
				AND tc.CONSTRAINT_NAME = kcu.CONSTRAINT_NAME
		WHERE kcu.TABLE_SCHEMA = c.TABLE_SCHEMA AND kcu.TABLE_NAME = c.TABLE_NAME AND kcu.COLUMN_NAME = c.COLUMN_NAME
			AND tc.CONSTRAINT_TYPE = 'PRIMARY KEY') AS PrimaryKeyName,
	CASE WHEN c.EXTRA LIKE '%auto_increment%' THEN '1' ELSE '0' END AS IsAutoIncrement,
	NULL AS Sequence,
	fk.CONSTRAINT_NAME AS ForeignKeyName,
	fk.REFERENCED_TABLE_NAME AS ReferenceTableName,
	fk.REFERENCED_COLUMN_NAME AS ReferenceColumnName,
	CASE WHEN rc.UPDATE_RULE = 'CASCADE' THEN '1' ELSE '0' END AS CascadeUpdate,
	CASE WHEN rc.DELETE_RULE = 'CASCADE' THEN '1' ELSE '0' END AS CascadeDelete
FROM
	information_schema.COLUMNS c
	JOIN information_schema.TABLES t ON t.TABLE_SCHEMA = c.TABLE_SCHEMA AND t.TABLE_NAME = c.TABLE_NAME AND t.TABLE_TYPE = 'BASE TABLE'
	LEFT JOIN information_schema.KEY_COLUMN_USAGE fk ON fk.TABLE_SCHEMA = c.TABLE_SCHEMA AND fk.TABLE_NAME = c.TABLE_NAME AND fk.COLUMN_NAME = c.COLUMN_NAME
		AND fk.REFERENCED_TABLE_NAME IS NOT NULL
		AND fk.CONSTRAINT_NAME = (
			SELECT MIN(k.CONSTRAINT_NAME)
			FROM information_schema.KEY_COLUMN_USAGE k
			WHERE k.TABLE_SCHEMA = c.TABLE_SCHEMA AND k.TABLE_NAME = c.TABLE_NAME AND k.COLUMN_NAME = c.COLUMN_NAME AND k.REFERENCED_TABLE_NAME IS NOT NULL)
	LEFT JOIN information_schema.REFERENTIAL_CONSTRAINTS rc ON rc.CONSTRAINT_SCHEMA = fk.CONSTRAINT_SCHEMA AND rc.TABLE_NAME = fk.TABLE_NAME
		AND rc.CONSTRAINT_NAME = fk.CONSTRAINT_NAME
WHERE
	c.TABLE_SCHEMA = DATABASE()
ORDER BY c.TABLE_NAME, c.ORDINAL_POSITION"
		);

	protected override DataTable GetDenormalizedTriggerDescriptions() {
		return this.ExecuteQuery(@"SELECT TRIGGER_NAME AS Name FROM information_schema.TRIGGERS WHERE TRIGGER_SCHEMA = DATABASE()");
	}
}
