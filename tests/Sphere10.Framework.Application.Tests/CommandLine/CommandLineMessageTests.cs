// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using NUnit.Framework;

namespace Sphere10.Framework.Application.Tests;

/// <summary>
/// What a command line tells a person: the help and the version it answers, the message for an empty or mistaken line, the products that
/// override how it is written or created, and the mistakes of a class that refuse it before any line is read.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class CommandLineMessageTests {
	private const string Header = "Tool 1.2.3" + "\n" + "Copyright Test";

	[Test]
	public void HelpIsAnsweredForTheRootOrTheCommandAskedAbout() {
		// The help option at the root lists the root's commands.
		Assert.That(ToolCommandLine.TryParse(new[] { "--help" }, out ToolCommandLine _, out var message, out var errorType), Is.False);
		Assert.That(errorType, Is.EqualTo(CommandLineErrorType.Help));
		Assert.That(message, Does.Contain("Shows the status"));

		// The help option after a command describes that command.
		Assert.That(ToolCommandLine.TryParse(new[] { "cms", "-h" }, out ToolCommandLine _, out message, out errorType), Is.False);
		Assert.That(errorType, Is.EqualTo(CommandLineErrorType.Help));
		Assert.That(message, Does.Contain("Creates a database").And.Not.Contain("Shows the status"));

		// Help is answered even when the line could not run as it stands, for the nested command it names.
		Assert.That(ToolCommandLine.TryParse(new[] { "cms", "add", "--help" }, out ToolCommandLine _, out message, out errorType), Is.False);
		Assert.That(errorType, Is.EqualTo(CommandLineErrorType.Help));
		Assert.That(message, Does.Contain("--parent").And.Not.Contain("Shows the status"));
	}

	[Test]
	public void TheHelpMessageHasTheHeaderAndTheCommandsArgsWithTheirDefaults() {
		// The header, then the command's args with their texts and defaults.
		Assert.That(ToolCommandLine.TryParse(new[] { "cms", "add", "--help" }, out ToolCommandLine _, out var message), Is.False);
		Assert.That(Normalize(message), Does.StartWith(Header));
		Assert.That(message, Does.Contain("--parent").And.Contain("Notion parent page").And.Contain("--title").And.Contain("My Website"));
		Assert.That(message, Does.Not.Contain("--hidden-switch"));

		// The root lists its commands and the choices of an enumeration.
		Assert.That(ToolCommandLine.TryParse(new[] { "--help" }, out ToolCommandLine _, out message), Is.False);
		Assert.That(message, Does.Contain("cms").And.Contain("Works with the CMS database").And.Contain("Quiet|Loud"));
	}

	[Test]
	public void TheVersionIsTheProductAndItsVersion() {
		// The version option answers the product's own texts, not the assembly's.
		Assert.That(ToolCommandLine.TryParse(new[] { "--version" }, out ToolCommandLine _, out var message, out var errorType), Is.False);
		Assert.That(errorType, Is.EqualTo(CommandLineErrorType.Version));
		Assert.That(message, Is.EqualTo("Tool 1.2.3"));
	}

	[Test]
	public void ParseReturnsWhatTryParseReadsAndThrowsWhatItReports() {
		// A parsed line returns the root, or the command asked for.
		Assert.That(ToolCommandLine.Parse(new[] { "status" }).Status, Is.Not.Null);
		Assert.That(ToolCommandLine.Parse(new[] { "cms", "add", "--parent", "page" }).CMS.Add.ParentPage, Is.EqualTo("page"));

		// Help, the version and a mistaken line throw with the error type and the text TryParse would give.
		Assert.That(() => ToolCommandLine.Parse(new[] { "--version" }),
			Throws.TypeOf<CommandLineParseException>().With.Message.EqualTo("Tool 1.2.3").And.Property(nameof(CommandLineParseException.ErrorType)).EqualTo(CommandLineErrorType.Version));
		Assert.That(() => ToolCommandLine.Parse(new[] { "cms", "-h" }),
			Throws.TypeOf<CommandLineParseException>().With.Property(nameof(CommandLineParseException.ErrorType)).EqualTo(CommandLineErrorType.Help));
		Assert.That(() => ToolCommandLine.Parse(new[] { "cms", "add" }),
			Throws.TypeOf<CommandLineParseException>().With.Message.Contains("--parent' is required").And.Property(nameof(CommandLineParseException.ErrorType)).EqualTo(CommandLineErrorType.Invalid));
	}

	[Test]
	public void AnEmptyLineIsAnsweredWithTheHelpOfTheRootAndNoMistakes() {
		// The root requires a command, but an empty line is shown how to start rather than told it is wrong.
		Assert.That(ToolCommandLine.TryParse(Array.Empty<string>(), out ToolCommandLine _, out var message, out var errorType), Is.False);
		Assert.That(errorType, Is.EqualTo(CommandLineErrorType.Empty));
		Assert.That(Normalize(message), Does.StartWith(Header + "\n\nDescription:"));
		Assert.That(message, Does.Contain("cms").And.Not.Contain("is required"));
	}

	[Test]
	public void AMistakenLineIsAnsweredWithItsMistakesAndTheHelpOfTheCommandItReached() {
		// The header, the mistake, then the help of the command reached.
		Assert.That(ToolCommandLine.TryParse(new[] { "cms", "add" }, out ToolCommandLine _, out var message), Is.False);
		var text = Normalize(message);
		Assert.That(text, Does.StartWith(Header + "\n\n"));
		var mistake = text.IndexOf("--parent' is required", StringComparison.Ordinal);
		var help = text.IndexOf("Usage:", StringComparison.Ordinal);
		Assert.That(mistake, Is.GreaterThan(0));
		Assert.That(help, Is.GreaterThan(mistake));
		Assert.That(text.Substring(help), Does.Contain("--title"));
	}

	[Test]
	public void AProductOverridesHowTheLineIsWrittenAndRead() {
		// The header and the help names are its own.
		Assert.That(CustomCommandLine.TryParse(new[] { "/?" }, out CustomCommandLine _, out var message), Is.False);
		Assert.That(message, Does.StartWith("== Custom =="));

		// The names it gave up are ordinary unknown names.
		Assert.That(CustomCommandLine.TryParse(new[] { "--help" }, out CustomCommandLine _, out message, out var errorType), Is.False);
		Assert.That(errorType, Is.EqualTo(CommandLineErrorType.Invalid));
		Assert.That(message, Does.Contain("'--help'"));
	}

	[Test]
	public void SystemCommandLineConvertsTheValues() {
		// A type System.CommandLine knows is read by it, and a token it cannot read is refused with the token and the option.
		Assert.That(CustomCommandLine.TryParse(new[] { "-at", "12:30" }, out CustomCommandLine line, out var message), Is.True, message);
		Assert.That(line.At, Is.EqualTo(new TimeSpan(12, 30, 0)));
		Assert.That(CustomCommandLine.TryParse(new[] { "-at", "noon" }, out _, out message), Is.False);
		Assert.That(message, Does.Contain("'noon'").And.Contain("'-at'"));
	}

	[Test]
	public void AProductCreatesItsCommandsItself() {
		// The override decides which instance the line reads into.
		Assert.That(CustomCommandLine.TryParse(new[] { "run" }, out CustomCommandLine.RunCommand run, out var message), Is.True, message);
		Assert.That(run.CreatedByOverride, Is.True);
	}

	[Test]
	public void AMistakeInTheClassIsRefusedBeforeAnyLineIsRead() {
		// A name given twice and a command that contains itself.
		Assert.That(() => DuplicateNameCommandLine.Parse(Array.Empty<string>()), Throws.InvalidOperationException.With.Message.Contains("-x"));
		Assert.That(() => RecursiveCommandLine.Parse(Array.Empty<string>()), Throws.InvalidOperationException.With.Message.Contains("contains itself"));
	}

	// The message with its line breaks written as \n, whatever the platform writes.
	private static string Normalize(string message) => message.Replace("\r\n", "\n");

	#region Inner Types

	/// <summary>How loud the tool is.</summary>
	public enum Volume {

		/// <summary>Quietly.</summary>
		Quiet,

		/// <summary>Loudly.</summary>
		Loud
	}

	/// <summary>A tool with nested commands and a required arg.</summary>
	[CommandLineArguments(Product = "Tool", Version = "1.2.3", Copyright = "Copyright Test", Description = "A test tool")]
	[CommandLineArgGroup("command", CommandLineArgGroupPolicy.ExactlyOne)]
	public class ToolCommandLine : CommandLineArguments<ToolCommandLine> {

		/// <summary>How loud the tool is.</summary>
		[CommandLineArg("--volume", Default = Volume.Quiet, HelpText = "How loud")]
		public Volume Volume { get; set; }

		/// <summary>The CMS command.</summary>
		[CommandLineArg("cms", Group = "command", HelpText = "Works with the CMS database")]
		public CMSCommand CMS { get; set; }

		/// <summary>The status command.</summary>
		[CommandLineArg("status", Group = "command", HelpText = "Shows the status")]
		public StatusCommand Status { get; set; }

		/// <summary>Works with the CMS database.</summary>
		public class CMSCommand : CommandLine {

			/// <summary>Creates a database.</summary>
			[CommandLineArg("add", HelpText = "Creates a database")]
			public AddCommand Add { get; set; }

			/// <summary>A switch the help does not show.</summary>
			[CommandLineArg("--hidden-switch", Hidden = true)]
			public bool HiddenSwitch { get; set; }
		}

		/// <summary>Creates a database.</summary>
		public class AddCommand : CommandLine {

			/// <summary>The parent page.</summary>
			[CommandLineArg("--parent", Required = true, HelpText = "Notion parent page")]
			public string ParentPage { get; set; }

			/// <summary>The title.</summary>
			[CommandLineArg("--title", Default = "My Website", HelpText = "Database title")]
			public string Title { get; set; }
		}

		/// <summary>Shows the status.</summary>
		public class StatusCommand : CommandLine {
		}
	}

	/// <summary>A product that writes its own header, uses its own help names and creates its own commands.</summary>
	[CommandLineArguments(Product = "Custom", Version = "9")]
	public class CustomCommandLine : CommandLineArguments<CustomCommandLine> {

		/// <summary>A time of day, as a span because System.CommandLine's .NET Standard build, used before .NET 10, does not read TimeOnly.</summary>
		[CommandLineArg("-at", HelpText = "Time of day")]
		public TimeSpan At { get; set; }

		/// <summary>The run command.</summary>
		[CommandLineArg("run", HelpText = "Runs")]
		public RunCommand Run { get; set; }

		/// <summary>Help is asked with /? only.</summary>
		protected override string[] HelpOptionNames => new[] { "/?" };

		/// <summary>The header is the product between equals signs.</summary>
		protected override string BuildHeader() => $"== {ResolveText("Custom")} ==";

		/// <summary>Creates the run command itself, and other commands through the default.</summary>
		protected override CommandLine CreateCommand(Type type) => type == typeof(RunCommand) ? new RunCommand { CreatedByOverride = true } : base.CreateCommand(type);

		/// <summary>Runs.</summary>
		public class RunCommand : CommandLine {

			/// <summary>The product's override created this instance.</summary>
			public bool CreatedByOverride { get; set; }
		}
	}

	/// <summary>Gives -x twice.</summary>
	public class DuplicateNameCommandLine : CommandLineArguments<DuplicateNameCommandLine> {

		/// <summary>The first -x.</summary>
		[CommandLineArg("-x")]
		public bool First { get; set; }

		/// <summary>The second -x, as an alias.</summary>
		[CommandLineArg("-second", "-x")]
		public bool Second { get; set; }
	}

	/// <summary>Contains a command that contains itself.</summary>
	public class RecursiveCommandLine : CommandLineArguments<RecursiveCommandLine> {

		/// <summary>The command that loops.</summary>
		[CommandLineArg("loop")]
		public LoopCommand Loop { get; set; }

		/// <summary>Contains itself.</summary>
		public class LoopCommand : CommandLine {

			/// <summary>Itself.</summary>
			[CommandLineArg("again")]
			public LoopCommand Again { get; set; }
		}
	}

	#endregion
}
