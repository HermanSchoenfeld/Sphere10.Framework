// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Data.Tests;

/// <summary>
/// Table specifications that the database and builder tests create or render.
/// </summary>
public static class TestTables {


	public static TableSpecification BasicTable {
		get {
			return new TableSpecification {
				Name = "BasicTable",
				Type = TableType.Persistent,
				Columns = new[] {
					new ColumnSpecification {
						Name = "ID",
						Type = typeof(int),
						DataType = "INTEGER",
						Nullable = false
					},
					new ColumnSpecification {
						Name = "Text",
						Type = typeof(string),
						DataType = "VARCHAR(1000)",
						Nullable = true
					},
					new ColumnSpecification {
						Name = "Number",
						Type = typeof(int),
						DataType = "VARCHAR(1000)",
						Nullable = true
					}
				},
				PrimaryKey = new PrimaryKeySpecification {
					Columns = new[] { "ID" }
				}
			};
		}
	}

	/// <summary>
	/// A one-column table named Users of the given type, whose column type each dialect chooses, for tests of the CREATE TABLE text.
	/// </summary>
	/// <param name="tableType">Whether the table is persistent, temporary or in memory.</param>
	public static TableSpecification Users(TableType tableType)
		=> new() {
			Name = "Users",
			Type = tableType,
			Columns = new[] {
				new ColumnSpecification {
					Name = "ID",
					Type = typeof(int),
					Nullable = false
				}
			},
			PrimaryKey = new PrimaryKeySpecification {
				Columns = new[] { "ID" }
			}
		};
}

