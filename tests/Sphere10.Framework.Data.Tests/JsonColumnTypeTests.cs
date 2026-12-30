// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Data.SQLite;
using NUnit.Framework;
using Sphere10.Framework.Data.NHibernate;

namespace Sphere10.Framework.Data.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class JsonColumnTypeTests {

	[TestCase("")]
	[TestCase("   ")]
	public void BlankColumnReadsAsEmptyString(string stored) {
		Assert.That(new JsonColumnType<string>().Deserialize(stored), Is.EqualTo(string.Empty));
		Assert.That(new SecretTextColumnType().Deserialize(stored), Is.EqualTo(string.Empty));
	}

	[TestCase("")]
	[TestCase("   ")]
	public void BlankColumnReadsAsEmptyArray(string stored)
		=> Assert.That(new JsonColumnType<int[]>().Deserialize(stored), Is.Empty);

	[TestCase("")]
	[TestCase("   ")]
	public void BlankColumnReadsAsNewObject(string stored) {
		Assert.That(new JsonColumnType<Settings>().Deserialize(stored), Is.Not.Null.And.Property(nameof(Settings.Name)).EqualTo("default"));
		Assert.That(new JsonColumnType<Card>().Deserialize(stored), Is.Not.Null.And.Property(nameof(Card.Number)).Null);
	}

	[TestCase("")]
	[TestCase("   ")]
	public void BlankColumnOfAnInterfaceReadsAsNull(string stored)
		=> Assert.That(new JsonColumnType<IList<string>>().Deserialize(stored), Is.Null);

	[Test]
	public void StringColumnReadsEveryStoredForm() {
		var type = new JsonColumnType<string>();
		using var connection = new SQLiteConnection("Data Source=:memory:;");
		connection.Open();
		using var command = connection.CreateCommand();
		command.CommandText = "CREATE TABLE Sample (Id INTEGER, Value TEXT); INSERT INTO Sample VALUES (1, NULL), (2, ''), (3, '   '), (4, @json);";
		command.Parameters.AddWithValue("@json", type.Serialize("4111"));
		command.ExecuteNonQuery();
		command.CommandText = "SELECT Value FROM Sample ORDER BY Id";
		using var reader = command.ExecuteReader();
		var read = new List<object>();
		while (reader.Read())
			read.Add(type.NullSafeGet(reader, new[] { "Value" }, null, null));
		Assert.That(read, Is.EqualTo(new object[] { null, string.Empty, string.Empty, "4111" }));
	}

	#region Inner Types

	public class SecretTextColumnType : EncryptedJsonColumnTypeBase<string> {
		public SecretTextColumnType() : base("test password") {
		}
	}

	public class Settings {
		public string Name { get; set; } = "default";
	}

	public record Card(string Number);

	#endregion
}
