// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using NUnit.Framework;

namespace Sphere10.Framework.Application.Tests;

/// <summary>Two running copies of a program read the same settings record from one folder.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class DirectoryFileSettingsSharingTests {

	[Test]
	public void ARecordLoadsWhileAnotherReaderHoldsIt() {
		var folder = Path.Combine(Path.GetTempPath(), "Sphere10SettingsSharing-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(folder);
		using var removeFolder = Tools.Scope.ExecuteOnDispose(() => Directory.Delete(folder, true));
		var provider = new DirectoryFileSettingsProvider(folder);
		provider.SaveSetting(new Preferences { Caption = "stored" });

		// The other copy holds the file as this provider itself opens it for reading
		using var otherReader = new FileStream(provider.DetermineFilepath(typeof(Preferences)), FileMode.Open, FileAccess.Read, FileShare.Read);
		Assert.That(((Preferences)provider.LoadSetting(typeof(Preferences))).Caption, Is.EqualTo("stored"));
		Assert.That(((Preferences)provider.LoadSetting(new Preferences())).Caption, Is.EqualTo("stored"));
	}

	#region Inner Types

	private sealed class Preferences : SettingsObject {
		public string Caption { get; set; }
	}

	#endregion
}