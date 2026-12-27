// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Data;
using System.IO;
using NUnit.Framework;
using Sphere10.Framework.Data.Tests.Properties;

namespace Sphere10.Framework.Data.Tests;

[TestFixture]
public class DACFactoryTests {
	private string _databaseFile;

	[SetUp]
	public void CreateDatabase() {
		_databaseFile = Path.GetTempFileName();
		File.WriteAllBytes(_databaseFile, Resource.TestDatabase);
	}

	[TearDown]
	public void DeleteDatabase() {
		Tools.Sqlite.ClearAllPools();
		File.Delete(_databaseFile);
	}

	[Test]
	public void CreatesADACWithoutALogger() {
		var dac = DACFactory.CreateDAC(DBMSType.Sqlite, Tools.Sqlite.ToConnectionString(_databaseFile));
		Assert.That(dac, Is.InstanceOf<SqliteDAC>());
		Assert.That(dac.Log, Is.InstanceOf<NoOpLogger>());
		Assert.That(dac.DBMSType, Is.EqualTo(DBMSType.Sqlite));
		using var connection = dac.CreateOpenConnection();
		Assert.That(connection.State, Is.EqualTo(ConnectionState.Open));
	}

	[Test]
	public void GivesTheDACItsLogger() {
		var logger = new NoOpLogger();
		var dac = DACFactory.CreateDAC(DBMSType.Sqlite, Tools.Sqlite.ToConnectionString(_databaseFile), logger);
		Assert.That(dac.Log, Is.SameAs(logger));
	}
}
