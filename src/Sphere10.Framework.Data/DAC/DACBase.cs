// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System;

namespace Sphere10.Framework.Data;

/// <summary>
/// Implements <see cref="IDAC"/> execution, CRUD and logging on top of a provider's connection and SQL builder, with a prepared-statement bulk insert
/// for providers that have no bulk-copy API.
/// </summary>
public abstract class DACBase : IDAC {
	private ArtificialKeys _artificialKeys;

	public event EventHandlerEx<IDAC, string> Executing;
	public event EventHandlerEx<IDAC, string> Executed;

	protected DACBase(string connectionString, ILogger logger = null) {
		ConnectionString = connectionString;
		Log = logger ?? new NoOpLogger();
		_artificialKeys = null;
		DefaultIsolationLevel = IsolationLevel.ReadCommitted;
		UseScopeOsmosis = true;
		InstanceID = Guid.NewGuid();
	}

	#region Properties

	public Guid InstanceID { get; set; }

	public bool UseScopeOsmosis { get; set; }

	public IsolationLevel DefaultIsolationLevel { get; set; }

	public abstract DBMSType DBMSType { get; }

	public string ConnectionString { get; private set; }

	public ArtificialKeys ArtificialKeys {
		get => _artificialKeys;
		set {
			_artificialKeys = value;
			SchemaCache.InvalidateSchema(ConnectionString);
		}
	}

	public ILogger Log { get; set; }

	#endregion

	#region Methods

	public abstract IDbConnection CreateConnection();

	public abstract ISQLBuilder CreateSQLBuilder();

	public abstract void EnlistInSystemTransaction(IDbConnection connection, System.Transactions.Transaction transaction);

	public virtual int ExecuteNonQuery(string query) {
		Log.Debug(Environment.NewLine + query);
		try {
			using (var scope = this.EnterScope(true))
			using (var command = scope.Connection.CreateCommand()) {
				command.CommandTimeout = 0;
				command.CommandText = query;
				command.CommandType = CommandType.Text;
				if (scope.Transaction != null)
					command.Transaction = ((RestrictedTransaction)scope.Transaction).DangerousInternalTransaction;
				var updates = command.ExecuteNonQuery();
				return updates;
			}
		} catch (Exception error) {
			Log.Error(error.ToDiagnosticString());
			throw;
		}
	}

	public virtual object ExecuteScalar(string query) {
		Log.Debug(Environment.NewLine + query);

		using (var scope = this.EnterScope(true))
		using (var command = scope.Connection.CreateCommand()) {
			command.CommandText = query;
			command.CommandType = CommandType.Text;
			if (scope.Transaction != null)
				command.Transaction = ((RestrictedTransaction)scope.Transaction).DangerousInternalTransaction;
			return command.ExecuteScalar();
		}
	}

	public virtual DataTable[] ExecuteBatch(ISQLBuilder sqlBuilder) {
		try {
			var results = new List<DataTable>();

			using (var scope = this.EnterScope(true)) {
				using (var command = scope.Connection.CreateCommand()) {
					command.CommandTimeout = 0;
					command.CommandType = CommandType.Text;
					//command.Transaction =;
					if (scope.Transaction != null)
						command.Transaction = ((RestrictedTransaction)scope.Transaction).DangerousInternalTransaction;
					// var fileID = Path.Combine("c:\\temp\\", this.ConnectionString.ToPathSafe() + ".txt");
					foreach (var batch in GetBatches(sqlBuilder)) {
						// File.AppendAllText(fileID, batch);
						command.CommandText = batch;
						Log.Debug(Environment.NewLine + batch);
						//command.ExecuteNonQuery();
// TODO: this code needs to be studied for optimization

						using (var reader = command.ExecuteReader(CommandBehavior.Default)) {
							results.AddRange(reader.ToDataTables());
						}
					}
				}
			}
			return results.ToArray();
		} catch (Exception error) {
			Log.Error(error.ToDiagnosticString());
			throw;
		}
	}

	public virtual IDataReader ExecuteReader(string query) {
		Log.Debug(Environment.NewLine + query);

		using (var scope = this.EnterScope(true)) {
			try {
				var command = scope.Connection.CreateCommand();
				if (scope.Transaction != null)
					command.Transaction = ((RestrictedTransaction)scope.Transaction).DangerousInternalTransaction;
				command.CommandTimeout = 0;
				command.CommandText = query;
				command.CommandType = CommandType.Text;
				var reader = command.ExecuteReader(CommandBehavior.Default);
				return new AutoClosingDataReader(reader, command);
			} catch (Exception error) {
				Log.Error(error.ToDiagnosticString());
				throw;
			}
		}

	}

	public virtual long Insert(string tableName, IEnumerable<ColumnValue> values) {
		var sqlBuilder = CreateSQLBuilder();
		sqlBuilder.Insert(tableName, values);
		return ExecuteNonQuery(sqlBuilder.ToString());
	}

	public virtual long Update(string tableName, IEnumerable<ColumnValue> setValues, IEnumerable<ColumnValue> whereValues) {
		var sqlBuilder = CreateSQLBuilder();
		sqlBuilder.Update(tableName, setValues, matchColumns: whereValues);
		return ExecuteNonQuery(sqlBuilder.ToString());
	}

	public virtual long Delete(string tableName, IEnumerable<ColumnValue> matchColumns) {
		var sqlBuilder = CreateSQLBuilder();
		sqlBuilder.Delete(tableName, matchColumns);
		return ExecuteNonQuery(sqlBuilder.ToString());
	}

	public abstract void BulkInsert(DataTable table, BulkInsertOptions bulkInsertOptions, TimeSpan timeout);

	public DBSchema GetSchema() {
		using (var scope = this.EnterScope()) {
			var schema =
				new DBSchema {
					DatabaseID = this.ConnectionString,
					Tables = NormalizeTables(GetDenormalizedTableDescriptions()),
					Triggers = NormalizeTriggers(GetDenormalizedTriggerDescriptions()),
					SQL = string.Empty
				};
			if (ArtificialKeys != null) {
				ArtificialKeys.ApplyToSchema(schema);
			}
			schema.FinishedBuilding();
			return schema;
		}
	}

	protected virtual void OnExecuting(string sql) {
	}

	protected virtual void OnExecuted(string sql) {
	}

	#endregion

	#region Auxilliary

	protected void NotifyExecuting(string sql) {
		OnExecuting(sql);
		if (Executing != null)
			Executing(this, sql);
	}

	protected void NotifyExecuted(string sql) {
		OnExecuted(sql);
		if (Executed != null)
			Executed(this, sql);
	}


	protected abstract DataTable GetDenormalizedTableDescriptions();

	protected abstract DataTable GetDenormalizedTriggerDescriptions();

	protected virtual IEnumerable<string> GetBatches(ISQLBuilder sqlBuilder) => new[] { sqlBuilder.ToString() };

	/// <summary>
	/// Inserts the rows of <paramref name="table"/> into the database table of the same name with one prepared, parameterised INSERT statement
	/// that runs once per row, for providers without a native bulk copy. The rows join the scope's transaction, or are inserted within a
	/// transaction of their own that commits only once every row is inserted.
	/// </summary>
	/// <param name="table">The rows to insert. The table's name names the database table, and its column names name the database columns.</param>
	/// <param name="bulkInsertOptions">
	/// The options, of which <see cref="GetBulkInsertColumns"/> describes how <see cref="BulkInsertOptions.KeepIdentity"/> applies.
	/// </param>
	/// <param name="timeout">The limit for the whole insert, or zero for no limit.</param>
	protected void BulkInsertWithPreparedStatement(DataTable table, BulkInsertOptions bulkInsertOptions, TimeSpan timeout) {
		// Write the columns that the database does not generate, from the rows that are not deleted
		var columns = GetBulkInsertColumns(table, bulkInsertOptions);
		var rows = GetBulkInsertRows(table);
		Guard.Argument(columns.Length > 0, nameof(table), "The table has no columns to insert");
		if (rows.Length == 0)
			return;

		// Name the columns once and bind each row's values to numbered parameters
		var insertBuilder = CreateSQLBuilder();
		insertBuilder.Emit("INSERT INTO ").TableName(table.TableName).Emit(" (");
		foreach (var column in columns.WithDescriptions()) {
			if (column.Index > 0)
				insertBuilder.Emit(", ");
			insertBuilder.ColumnName(column.Item.ColumnName);
		}
		insertBuilder.Emit(") VALUES (");
		for (var index = 0; index < columns.Length; index++)
			insertBuilder.Emit(index > 0 ? ", @p{0}" : "@p{0}", index);
		insertBuilder.Emit(")");

		// Join the caller's transaction, or insert every row within one transaction of its own
		using var scope = this.EnterScope();
		var ownsTransaction = !scope.ParticipatesWithinTransaction;
		if (ownsTransaction)
			scope.BeginTransaction();

		// Prepare one command within the transaction, with a parameter per column
		using (var command = scope.Connection.CreateCommand()) {
			command.CommandText = insertBuilder.ToString();
			command.CommandType = CommandType.Text;
			if (scope.Transaction != null)
				command.Transaction = ((RestrictedTransaction)scope.Transaction).DangerousInternalTransaction;
			var parameters = new IDbDataParameter[columns.Length];
			for (var index = 0; index < columns.Length; index++) {
				parameters[index] = command.CreateParameter();
				parameters[index].ParameterName = $"@p{index}";
				command.Parameters.Add(parameters[index]);
			}
			Log.Debug(Environment.NewLine + command.CommandText);

			// The timeout limits the whole insert, so each row's command gets the time that is left
			var stopwatch = Stopwatch.StartNew();
			foreach (var row in rows) {
				command.CommandTimeout = GetRemainingBulkInsertSeconds(timeout, stopwatch.Elapsed);
				for (var index = 0; index < columns.Length; index++)
					parameters[index].Value = ConvertBulkInsertValue(row[columns[index]]) ?? DBNull.Value;
				command.ExecuteNonQuery();
			}
		}
		if (ownsTransaction)
			scope.Commit();
	}

	/// <summary>
	/// Converts a value before <see cref="BulkInsertWithPreparedStatement"/> binds it to a parameter, so that the database stores it as the dialect's
	/// literals would. The default returns the value unchanged.
	/// </summary>
	/// <param name="value">The row's value, or <see cref="DBNull.Value"/>.</param>
	protected virtual object ConvertBulkInsertValue(object value) => value;

	/// <summary>
	/// Gets the columns of <paramref name="table"/> that a bulk insert writes. These are all its columns except those marked
	/// <see cref="DataColumn.AutoIncrement"/>, whose values the database generates, unless <see cref="BulkInsertOptions.KeepIdentity"/> is set.
	/// </summary>
	/// <param name="table">The rows to insert.</param>
	/// <param name="bulkInsertOptions">The options, of which only <see cref="BulkInsertOptions.KeepIdentity"/> changes the columns.</param>
	protected static DataColumn[] GetBulkInsertColumns(DataTable table, BulkInsertOptions bulkInsertOptions)
		=> table.Columns.Cast<DataColumn>().Where(column => !column.AutoIncrement || bulkInsertOptions.HasFlag(BulkInsertOptions.KeepIdentity)).ToArray();

	/// <summary>
	/// Gets the rows of <paramref name="table"/> that a bulk insert writes, which are all its rows except deleted ones, whose values can no longer be read.
	/// </summary>
	/// <param name="table">The rows to insert.</param>
	protected static DataRow[] GetBulkInsertRows(DataTable table)
		=> table.Rows.Cast<DataRow>().Where(row => row.RowState != DataRowState.Deleted).ToArray();

	/// <summary>
	/// Gets the whole seconds left of a bulk insert's <paramref name="timeout"/>, which limits the whole insert as SqlBulkCopy's does, for the next command.
	/// </summary>
	/// <param name="timeout">The limit for the whole insert, or zero for no limit.</param>
	/// <param name="elapsed">The time the insert has taken so far.</param>
	/// <returns>The seconds left, rounded up to between one and <see cref="int.MaxValue"/>, or zero when there is no limit.</returns>
	/// <exception cref="TimeoutException">The insert has taken longer than <paramref name="timeout"/>.</exception>
	protected static int GetRemainingBulkInsertSeconds(TimeSpan timeout, TimeSpan elapsed) {
		// Zero means no limit, as it does for SqlBulkCopy and command timeouts
		if (timeout <= TimeSpan.Zero)
			return 0;

		// Stop once the insert has run out of time, and otherwise give the next command at least one second. A longer time than an int holds is
		// clamped, because .NET 8 converts an out-of-range double to int.MinValue
		var remaining = timeout - elapsed;
		if (remaining <= TimeSpan.Zero)
			throw new TimeoutException($"The bulk insert did not complete within {timeout}");
		return (int)Math.Clamp(Math.Ceiling(remaining.TotalSeconds), 1, int.MaxValue);
	}

	/// <summary>
	/// Builds the table schemas from a provider's table descriptions, which hold one row per column with its table, type, flags and the keys it is in.
	/// </summary>
	private DBTableSchema[] NormalizeTables(DataTable denormalizedTableDescriptions) {
		// Group the column rows by table, and build each table's columns, primary key, foreign keys and unique constraints from them
		var sqlBuilder = CreateSQLBuilder();
		return
			(from row in denormalizedTableDescriptions.Rows.Cast<DataRow>()
			 group row by row.Get<string>("TableName").Trim()
			 into tableResults
			 select new DBTableSchema {
				 Name = tableResults.Key,
				 Columns = (
					 from groupedRow in tableResults
					 orderby groupedRow.Get<int>("Position") ascending
					 let dataType = groupedRow.Get<string>("Type").Trim()
					 let dataTypeLen = groupedRow.Get<int?>("Length") ?? 0
					 select new DBColumnSchema() {
						 Name = groupedRow.Get<string>("ColumnName").Trim(),
						 Position = groupedRow.Get<int>("Position"),
						 DataType = dataType,
						 DataTypeLength = dataTypeLen,
						 Precision = groupedRow.Get<int?>("Precision") ?? 0,
						 Scale = groupedRow.Get<int?>("Scale") ?? 0,
						 // Providers give the flags as Booleans or as the text 0 or 1, both of which read as text 0 or 1
						 IsAutoIncrement = groupedRow.Get<string>("IsAutoIncrement")?.Trim() == "1",
						 Sequence = null,
						 IsForeignKey = groupedRow["ForeignKeyName"] != DBNull.Value,
						 IsNullable = groupedRow.Get<string>("IsNullable").Trim() == "1",
						 IsPrimaryKey = groupedRow["PrimaryKeyName"] != DBNull.Value,
						 IsUnique = groupedRow["UniqueName"] != DBNull.Value,
						 CascadesOnUpdate = groupedRow.Get<string>("CascadeUpdate").Trim() == "1",
						 CascadesOnDelete = groupedRow.Get<string>("CascadeDelete").Trim() == "1",
						 Type = sqlBuilder.ConvertSQLTypeToType(dataType, dataTypeLen),
					 }
				 ).ToArray(),

				 // The primary key is the columns that name one, in position order
				 PrimaryKey =
					 tableResults.Any(groupedRow => groupedRow["PrimaryKeyName"] != DBNull.Value)
						 ? new DBPrimaryKeySchema {
							 Name = tableResults.First(row => row["PrimaryKeyName"] != DBNull.Value).Get<string>("PrimaryKeyName").Trim(),
							 ColumnNames = (
								 from groupedRow in tableResults
								 where groupedRow["PrimaryKeyName"] != DBNull.Value
								 orderby groupedRow.Get<int>("Position") ascending
								 select groupedRow.Get<string>("ColumnName").Trim()
							 ).ToArray(),
							 Sequence = null
						 }
						 : null,

				 // Each foreign key groups the columns that share its name
				 ForeignKeys = (
					 from columnMetaData in tableResults
					 where columnMetaData["ForeignKeyName"] != DBNull.Value
					 group columnMetaData by columnMetaData.Get<string>("ForeignKeyName").Trim()
					 into foreignKeyGroups
					 select new DBForeignKeySchema {
						 Name = foreignKeyGroups.Key,
						 ForeignKeyTable = foreignKeyGroups.First().Get<string>("TableName").Trim(),
						 ForeignKeyColumns = (
							 from fkCol in foreignKeyGroups
							 orderby fkCol.Get<int>("Position") ascending
							 select fkCol.Get<string>("ColumnName").Trim()
						 ).ToArray(),
						 ReferenceTable = foreignKeyGroups.First().Get<string>("ReferenceTableName").Trim(),
						 ReferenceColumns = (
							 from fkCol in foreignKeyGroups
							 orderby fkCol.Get<int>("Position") ascending
							 select fkCol.Get<string>("ReferenceColumnName").Trim()
						 ).ToArray(),
						 CascadesOnUpdate = foreignKeyGroups.First().Get<string>("CascadeUpdate").Trim() == "1",
						 CascadesOnDelete = foreignKeyGroups.First().Get<string>("CascadeDelete").Trim() == "1"
					 }
				 ).ToArray(),

				 // Each unique constraint groups the columns that share its name
				 UniqueConstraints = (
					 from columnMetaData in tableResults
					 where columnMetaData["UniqueName"] != DBNull.Value
					 group columnMetaData by columnMetaData.Get<string>("UniqueName").Trim()
					 into uniqueConstraints
					 select new DBUniqueConstraintSchema {
						 Name = uniqueConstraints.Key,
						 Columns = (
							 from uniqueCol in uniqueConstraints
							 orderby uniqueCol.Get<int>("Position") ascending
							 select uniqueCol.Get<string>("ColumnName").Trim()
						 ).ToArray(),
					 }
				 ).ToArray(),
			 }
			).ToArray();
	}

	private DBTriggerSchema[] NormalizeTriggers(DataTable denormalizedTriggerDescriptions) {
		return (
			from row in denormalizedTriggerDescriptions.Rows.Cast<DataRow>()
			select new DBTriggerSchema {
				Name = row.Get<string>("Name").Trim()
			}
		).ToArray();
	}

	#endregion

}

