// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using Microsoft.Data.SqlClient;
using System.Linq;
using System.Transactions;

namespace Sphere10.Framework.Data;

/// <summary>
/// Runs SQL against SQL Server through Microsoft.Data.SqlClient, with <see cref="MSSQLBuilder"/> statements, batches that run in one transaction and a
/// bulk insert through <see cref="SqlBulkCopy"/>.
/// </summary>
public class MSSQLDAC : DACBase {
	public MSSQLDAC(string connectionString, ILogger logger = null)
		: base(connectionString, logger) {
	}

	public override DBMSType DBMSType => DBMSType.SQLServer;

	public override IDbConnection CreateConnection() {
		var builder = new SqlConnectionStringBuilder(ConnectionString);
		// An omitted Encrypt setting previously used optional encryption; keep explicit settings unchanged.
		if (!builder.ShouldSerialize("Encrypt"))
			builder.Encrypt = SqlConnectionEncryptOption.Optional;
		return new SqlConnection(builder.ConnectionString);
	}

	public override ISQLBuilder CreateSQLBuilder() => new MSSQLBuilder();

	public override void EnlistInSystemTransaction(IDbConnection connection, Transaction transaction) {
		// DbConnection supports both the current provider and connections supplied by legacy consumers.
		var sqlConnection = Guard.ArgumentCast<DbConnection>(connection, nameof(connection));
		sqlConnection.EnlistTransaction(transaction);
	}

	public bool IsAzure() => this.ExecuteScalar<bool>("SELECT CASE WHEN SERVERPROPERTY('EngineEdition') = 5 THEN 1 ELSE 0 END");

	// This needs to be done properly!
	protected override IEnumerable<string> GetBatches(ISQLBuilder sqlBuilder) {
		yield return "SET XACT_ABORT ON;";
		yield return "BEGIN TRANSACTION;";
		// TODO: issue batches in smaller chunks
		var currentBatch = new FastStringBuilder();
		foreach (var statement in sqlBuilder.Statements.Where(x => x.Type != SQLStatementType.TCL)) {
			if (statement.Type == SQLStatementType.DDL) {
				if (currentBatch.Length > 0) {
					yield return currentBatch.ToString();
					currentBatch.Clear();
				}
				yield return statement.SQL;
			} else {
				currentBatch.Append(statement.SQL);
			}
		}
		if (currentBatch.Length > 0)
			yield return currentBatch.ToString();
		yield return "COMMIT TRANSACTION;";
	}

	/// <summary>
	/// Copies the rows with <see cref="SqlBulkCopy"/> on the scope's connection, within its transaction when it has one. No column mappings are set, so
	/// the table's columns must match the database table's by position. The timeout becomes <see cref="SqlBulkCopy.BulkCopyTimeout"/>, rounded up to
	/// whole seconds and at most <see cref="int.MaxValue"/>, and zero means no limit.
	/// </summary>
	public override void BulkInsert(DataTable table, BulkInsertOptions bulkInsertOptions, TimeSpan timeout) {
		// Copy within the scope's transaction, if it has one
		using (var scope = this.EnterScope()) {
			using (var copy = new SqlBulkCopy(
				       (SqlConnection)((RestrictedConnection)scope.Connection).DangerousInternalConnection,
				       ConvertOptions(bulkInsertOptions),
				       (SqlTransaction)(scope.Transaction as RestrictedTransaction)?.DangerousInternalTransaction
			       )) {
				// Round the timeout up to whole seconds, so that a timeout under a second does not become zero, which means no limit
				copy.BulkCopyTimeout = GetRemainingBulkInsertSeconds(timeout, TimeSpan.Zero);
				copy.DestinationTableName = table.TableName;
				copy.WriteToServer(table);
			}
		}
	}

	private static SqlBulkCopyOptions ConvertOptions(BulkInsertOptions bulkInsertOptions) {
		var options = (SqlBulkCopyOptions)0;
		if (bulkInsertOptions.HasFlag(BulkInsertOptions.Default))
			options |= SqlBulkCopyOptions.Default;

		if (bulkInsertOptions.HasFlag(BulkInsertOptions.KeepIdentity))
			options |= SqlBulkCopyOptions.KeepIdentity;

		if (bulkInsertOptions.HasFlag(BulkInsertOptions.MaintainForeignKeys))
			options |= SqlBulkCopyOptions.CheckConstraints;

		return options;
	}


	protected override DataTable GetDenormalizedTableDescriptions() {
		return this.ExecuteQuery(
			@"SELECT 
	DISTINCT
	T.name AS TableName,
	C.name AS ColumnName,
	C.column_id AS Position,
	UPPER(TY.name) AS Type,
	C.max_length AS Length,
	C.precision as Precision,
	C.scale as Scale,
	C.is_nullable AS IsNullable,
	CASE WHEN A.is_primary_key = 0 THEN A.name ELSE NULL END AS UniqueName,
	CASE WHEN A.is_primary_key = 1 THEN A.name ELSE NULL END AS PrimaryKeyName,
	C.is_identity AS IsAutoIncrement,
	NULL AS Sequence,
	B.ForeignKeyName AS ForeignKeyName,
	B.ReferenceTableName AS ReferenceTableName,
	B.ReferenceColumnName AS ReferenceColumnName,
	CASE WHEN B.update_referential_action > 0 THEN 1 ELSE 0 END AS CascadeUpdate,
	CASE WHEN B.delete_referential_action > 0 THEN 1 ELSE 0 END AS CascadeDelete
FROM 
	sys.tables T INNER JOIN
	sys.columns C ON T.object_id = C.object_id INNER JOIN
	sys.types TY ON C.user_type_id = TY.user_type_id LEFT JOIN (
		SELECT 
			IC.object_id,
			IC.column_id,
			I.name,
			I.is_primary_key
		FROM  sys.index_columns IC INNER JOIN
			  sys.indexes I on IC.object_id = I.object_id AND IC.index_id = I.index_id
		WHERE
			I.is_unique = 1
	) A ON T.object_id = A.object_id AND C.column_id = A.column_id LEFT JOIN (
		SELECT 
			F.parent_object_id as object_id,
			FC.parent_column_id as column_id,
			F.name AS ForeignKeyName,
			F.delete_referential_action,
			F.update_referential_action,
			OBJECT_NAME (F.referenced_object_id) AS ReferenceTableName,
			COL_NAME(FC.referenced_object_id,FC.referenced_column_id) AS ReferenceColumnName
		FROM
			sys.foreign_keys F INNER JOIN
			sys.foreign_key_columns FC  on FC.constraint_object_id = F.object_id
	) B ON T.object_id = B.object_id AND C.column_id = B.column_id"
		);
	}

	protected override DataTable GetDenormalizedTriggerDescriptions() {
		return this.ExecuteQuery(@"SELECT Name FROM sys.triggers");

	}
}

