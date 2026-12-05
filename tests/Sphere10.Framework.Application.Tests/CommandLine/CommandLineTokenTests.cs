// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Sphere10.Framework.Application.Tests;

/// <summary>
/// The texts of a command line are formatted by the Framework's token formatter, whose product tokens the started Framework answers. The
/// formatter is process-wide, so these tests do not run beside others.
/// </summary>
[TestFixture]
[NonParallelizable]
public class CommandLineTokenTests {

	[Test]
	public void TheTextsCarryTheProductTheFrameworkWasStartedWith() {
		// Each start answers for its own product, and its end takes its answers away again.
		foreach (var (name, version) in new[] { ("First Product", "1.2.3.4"), ("Second Product", "5.6.7.8") }) {
			using (StartProduct(name, version)) {
				var help = Read("--help");
				Assert.That(Read("--version"), Is.EqualTo($"{name} {version}"));
				Assert.That(help, Does.StartWith($"{name} {version}{Environment.NewLine}Copyright {DateTime.Now.Year} {name}"));
				Assert.That(help, Does.Contain($"Runs {name} in {DateTime.Now.Year}"));
				Assert.That(help, Does.Contain($"The tool of {name}"));
			}
			Assert.That(Read("--version"), Is.EqualTo("{ProductName} {ProductLongVersion}"));
		}
	}

	[Test]
	public void BeforeTheFrameworkStartsOnlyTheBuiltInTokensResolve() {
		// Nothing answers the product's tokens yet, so they stay as written beside the year.
		Assert.That(Read("--version"), Is.EqualTo("{ProductName} {ProductLongVersion}"));
		var help = Read("--help");
		Assert.That(help, Does.StartWith("{ProductName} {ProductLongVersion}" + Environment.NewLine + "{CopyrightNotice}"));
		Assert.That(help, Does.Contain($"Runs {{ProductName}} in {DateTime.Now.Year}"));
	}

	// Starts a Framework of its own for a product, as a host's Main does, without counting the product's uses.
	private static IDisposable StartProduct(string name, string version) {
		var framework = new Sphere10Framework()
			.Build()
			.WithProductInformation(product => {
				product.ProductName = name;
				product.ProductDescription = "The tool of {ProductName}";
				product.ProductVersion = ApplicationVersion.Parse(version);
				product.CopyrightNotice = "Copyright {CurrentYear} {ProductName}";
			})
			.AddModule<UncountedModule>();
		return framework.Start();
	}

	// The message a line is answered with.
	private static string Read(params string[] line) {
		Assert.That(TokenLine.TryParse(line, out var _, out var message), Is.False);
		return message;
	}

	#region Inner Types

	[CommandLineArguments(Version = "{ProductLongVersion}", Copyright = "{CopyrightNotice}")]
	private sealed class TokenLine : CommandLineArguments<TokenLine> {

		[CommandLineArg("run", HelpText = "Runs {ProductName} in {CurrentYear}")]
		public bool Run { get; set; }
	}

	// The application module without the services that read or record the uses of the product in the user's data folder.
	private sealed class UncountedModule : ModuleConfiguration {

		public override void RegisterComponents(IServiceCollection serviceCollection) {
			base.RegisterComponents(serviceCollection);
			foreach (var registration in serviceCollection.Where(x =>
				x.ImplementationType == typeof(IncrementUsageByOneInitializer) ||
				x.ImplementationType == typeof(ProductUsageInformationTokenResolver)).ToArray())
				serviceCollection.Remove(registration);
		}
	}

	#endregion
}
