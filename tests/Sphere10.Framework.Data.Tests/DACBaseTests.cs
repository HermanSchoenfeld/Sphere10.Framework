// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Data;
using System.Linq;
using NUnit.Framework;
using Sphere10.Framework.NUnit;

namespace Sphere10.Framework.Data.Tests;

/// <summary>
/// Tests two things that <see cref="DACBase"/> does for every provider, reading a schema whose flags are the text 0 or 1, and giving each command of a
/// bulk insert the whole seconds left of its timeout.
/// </summary>
[TestFixture]
public class DACBaseTests : DACTestFixture {
	/// <summary>A schema whose flags are the text 0 or 1, as the Firebird, MySQL, PostgreSQL and Oracle queries return them, reads as Booleans.</summary>
	[Test]
	public void GetSchema_TextFlags_ReadAsBooleans() {
		// Create a table with an auto-increment key, a required column and an optional one, and read its schema through a DAC that reports flags as text
		using var dac = EnterCreateEmptyDatabaseScope(DBMSType.Sqlite);
		dac.ExecuteNonQuery("CREATE TABLE Rows (ID INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, Amount INTEGER NULL)");
		var table = new TextFlagSqliteDAC(dac.ConnectionString).GetSchema().Tables.Single(candidate => candidate.Name == "Rows");

		// Each flag reads as the Boolean its text gives
		Assert.That(table["ID"].IsAutoIncrement, Is.True);
		Assert.That(table["Name"].IsAutoIncrement, Is.False);
		Assert.That(table["Name"].IsNullable, Is.False);
		Assert.That(table["Amount"].IsNullable, Is.True);
	}

	/// <summary>Each command gets the whole seconds left of the timeout, rounded up, and a timeout of zero means no limit.</summary>
	[TestCase(0d, 0)]
	[TestCase(0.4d, 1)]
	[TestCase(1.5d, 2)]
	public void GetRemainingBulkInsertSeconds_RoundsUp(double timeoutSeconds, int expected)
		=> Assert.That(BulkInsertSecondsDAC.GetRemainingSeconds(TimeSpan.FromSeconds(timeoutSeconds), TimeSpan.Zero), Is.EqualTo(expected));

	/// <summary>The longest timeout gives <see cref="int.MaxValue"/> seconds rather than overflowing to a negative count.</summary>
	[Test]
	public void GetRemainingBulkInsertSeconds_LongestTimeout_IsIntMaxValue()
		=> Assert.That(BulkInsertSecondsDAC.GetRemainingSeconds(TimeSpan.MaxValue, TimeSpan.Zero), Is.EqualTo(int.MaxValue));

	/// <summary>
	/// A SQLite DAC whose table descriptions give their flags as the text 0 or 1, as the Firebird, MySQL, PostgreSQL and Oracle queries do, rather than as
	/// Booleans.
	/// </summary>
	private sealed class TextFlagSqliteDAC : SqliteDAC {
		/// <summary>Opens the database of <paramref name="connectionString"/>.</summary>
		public TextFlagSqliteDAC(string connectionString)
			: base(connectionString) {
		}

		/// <summary>
		/// Copies the descriptions with each Boolean column as a text column of 0 or 1, where a missing flag is 0, as those providers' CASE expressions
		/// give it for a column without a foreign key.
		/// </summary>
		protected override DataTable GetDenormalizedTableDescriptions() {
			// Change the type of every Boolean column in an empty copy
			var descriptions = base.GetDenormalizedTableDescriptions();
			var flagOrdinals = descriptions.Columns.Cast<DataColumn>().Where(column => column.DataType == typeof(bool)).Select(column => column.Ordinal).ToHashSet();
			var textDescriptions = descriptions.Clone();
			foreach (var ordinal in flagOrdinals)
				textDescriptions.Columns[ordinal].DataType = typeof(string);

			// Copy the rows with their flags as text
			foreach (var row in descriptions.Rows.Cast<DataRow>())
				textDescriptions.Rows.Add(row.ItemArray.Select((value, ordinal) => flagOrdinals.Contains(ordinal) ? (value is true ? "1" : "0") : value).ToArray());
			return textDescriptions;
		}
	}

	/// <summary>Exposes <see cref="DACBase"/>'s bulk-insert timeout arithmetic, which needs no connection.</summary>
	private sealed class BulkInsertSecondsDAC : SqliteDAC {
		/// <summary>Never called, since the class exists only for its static member.</summary>
		private BulkInsertSecondsDAC()
			: base(string.Empty) {
		}

		/// <summary>The seconds that <see cref="DACBase"/> gives the next command of a bulk insert.</summary>
		public static int GetRemainingSeconds(TimeSpan timeout, TimeSpan elapsed) => GetRemainingBulkInsertSeconds(timeout, elapsed);
	}
}
