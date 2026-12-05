// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using NUnit.Framework;

namespace Sphere10.Framework.Application.Tests;

/// <summary>
/// Reading a line into a declarative command-line class: commands written bare or with dashes, args before and after them, value policies,
/// defaults, groups, the selection of the returned command and the strict read.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class CommandLineArgumentsTests {
	private static readonly Guid Parent = Guid.Parse("1b2c3d4e-0000-4000-8000-000000000001");

	[Test]
	public void ABareCommandReadsItsArgsIntoItsProperty() {
		// The line names the bare command with its options, and the root holds it.
		Assert.That(RepositoryCommandLine.TryParse(new[] { "pull", "--all", "-p", "D:\\site" }, out var line, out var message), Is.True, message);
		Assert.That(line.Pull, Is.Not.Null);
		Assert.That(line.Pull.All, Is.True);
		Assert.That(line.Pull.Path, Is.EqualTo("D:\\site"));
		Assert.That(line.Sync, Is.Null, "A command the line does not name is not created.");
		Assert.That(line.Pull.Parent, Is.SameAs(line));
		Assert.That(line.Pull.Arguments, Is.SameAs(line));
		Assert.That(line.WasSpecified(nameof(RepositoryCommandLine.Pull)), Is.True);
	}

	[Test]
	public void DashedCommandsNestAndEachKeepsItsOwnArgs() {
		// The line enters a command, gives it an arg, then enters the command declared inside it.
		var args = new[] { "--cms", "-path", "D:\\site", "--add", "-parent", Parent.ToString(), "-title", "Docs" };
		Assert.That(SiteCommandLine.TryParse(args, out SiteCommandLine.AddCommand add, out var message), Is.True, message);
		Assert.That(add.ParentPage, Is.EqualTo(Parent));
		Assert.That(add.Title, Is.EqualTo("Docs"));
		Assert.That(add.Parent, Is.InstanceOf<SiteCommandLine.CMSCommand>());
		Assert.That(((SiteCommandLine.CMSCommand)add.Parent).Path, Is.EqualTo("D:\\site"));
		Assert.That(((SiteCommandLine)add.Arguments).CMS.Add, Is.SameAs(add));
	}

	[Test]
	public void ALineWithoutCommandsReadsTheRootsArgs() {
		// The args are declared on the root itself.
		Assert.That(ConverterCommandLine.TryParse(new[] { "-input", "a.txt", "-count", "2" }, out var line, out var message), Is.True, message);
		Assert.That(line.Input, Is.EqualTo("a.txt"));
		Assert.That(line.Count, Is.EqualTo(2));

		// A required arg the line leaves out is a mistake that names it.
		Assert.That(ConverterCommandLine.TryParse(new[] { "-count", "2" }, out _, out message), Is.False);
		Assert.That(message, Does.Contain("'-input' is required"));
	}

	[Test]
	public void AnArgTheLineDoesNotGiveTakesItsDefault() {
		// The attribute's default, the initial value and an empty list, none of them specified by the line.
		Assert.That(RepositoryCommandLine.TryParse(new[] { "sync", "--all" }, out var line, out var message), Is.True, message);
		Assert.That(line.Sync.PollFrequency, Is.EqualTo(30));
		Assert.That(line.Sync.Path, Is.EqualTo("."));
		Assert.That(line.Sync.Objects, Is.Empty, "A list the line does not name is empty, never null.");
		Assert.That(line.LogLevel, Is.EqualTo(TestLevel.Info));
		Assert.That(line.Sync.WasSpecified(nameof(RepositoryCommandLine.PullCommand.Objects)), Is.False);
		Assert.That(line.Sync.WasSpecified(nameof(RepositoryCommandLine.PullCommand.All)), Is.True);

		// A text default has its tokens resolved, and a default given as text is converted to the property's type.
		Assert.That(ConverterCommandLine.TryParse(new[] { "-input", "a.txt" }, out var converter, out message), Is.True, message);
		Assert.That(converter.Year, Is.EqualTo(DateTime.Now.Year.ToString()));
		Assert.That(converter.Count, Is.EqualTo(1));
		Assert.That(converter.Ratio, Is.EqualTo(0.5));
	}

	[Test]
	public void ASingleValueTakesTheNextTokenWhateverItLooksLike() {
		// A negative number and a token that is another arg's name are both values of the arg before them.
		Assert.That(ConverterCommandLine.TryParse(new[] { "-input", "a.txt", "-count", "-5" }, out var line, out var message), Is.True, message);
		Assert.That(line.Count, Is.EqualTo(-5));
		Assert.That(ConverterCommandLine.TryParse(new[] { "-input", "-count" }, out line, out message), Is.True, message);
		Assert.That(line.Input, Is.EqualTo("-count"));

		// The value may also follow the name after = or :.
		Assert.That(ConverterCommandLine.TryParse(new[] { "-input=a.txt", "-count:7" }, out line, out message), Is.True, message);
		Assert.That(line.Input, Is.EqualTo("a.txt"));
		Assert.That(line.Count, Is.EqualTo(7));
	}

	[Test]
	public void AListTakesTokensUntilTheNextNameInScope() {
		// The objects stop at the switch that follows them.
		var first = Guid.NewGuid();
		var second = Guid.NewGuid();
		var args = new[] { "pull", "-o", first.ToString(), second.ToString(), "--render", "false" };
		Assert.That(RepositoryCommandLine.TryParse(args, out var line, out var message), Is.True, message);
		Assert.That(line.Pull.Objects, Is.EqualTo(new[] { first, second }));
		Assert.That(line.Pull.Render, Is.False);

		// A token that is not an object identifier is refused with the token and the arg's name.
		Assert.That(RepositoryCommandLine.TryParse(new[] { "pull", "-o", "not-an-id" }, out _, out message), Is.False);
		Assert.That(message, Does.Contain("Cannot parse argument 'not-an-id' for option '--objects'"));
	}

	[Test]
	public void AListTakesNoMoreValuesThanItsMaximum() {
		// Two values are the pair, and a third is left over for the positional value.
		var args = new[] { "--redirect", "-pair", "old", "new", "extra" };
		Assert.That(SiteCommandLine.TryParse(args, out SiteCommandLine.RedirectCommand redirect, out var message), Is.True, message);
		Assert.That(redirect.Pair, Is.EqualTo(new[] { "old", "new" }));
		Assert.That(redirect.Note, Is.EqualTo("extra"));

		// One value is too few.
		Assert.That(SiteCommandLine.TryParse(new[] { "--redirect", "-pair", "old" }, out _, out _), Is.False);
	}

	[Test]
	public void AnOptionalBoolIsTrueWhenNamedAloneAndTakesTrueOrFalse() {
		// Named alone it is true, it takes a following true or false, and it keeps its initial value when the line leaves it out.
		Assert.That(Read<RepositoryCommandLine.PullCommand>("pull", "--all", "--render").Render, Is.True);
		Assert.That(Read<RepositoryCommandLine.PullCommand>("pull", "--all", "--render", "false").Render, Is.False);
		Assert.That(Read<RepositoryCommandLine.PullCommand>("pull", "--all").Render, Is.True);

		// Another word after it is not its value.
		Assert.That(RepositoryCommandLine.TryParse(new[] { "pull", "--all", "--render", "maybe" }, out _, out var message), Is.False);
		Assert.That(message, Does.Contain("'maybe'"));
	}

	[Test]
	public void AGlobalArgMayFollowTheCommands() {
		// The root's global arg before and after the command.
		Assert.That(Read<RepositoryCommandLine>("--log-level", "debug", "pull", "--all").LogLevel, Is.EqualTo(TestLevel.Debug));
		Assert.That(Read<RepositoryCommandLine>("pull", "--all", "-l", "warning").LogLevel, Is.EqualTo(TestLevel.Warning));
	}

	[Test]
	public void AnEnumerationIsReadByItsNamesInAnyCaseOrItsNumbers() {
		// The serialized name, the member name in any case and a member's number are read.
		Assert.That(Read<RepositoryCommandLine>("-l", "warning", "pull", "--all").LogLevel, Is.EqualTo(TestLevel.Warning));
		Assert.That(Read<RepositoryCommandLine>("-l", "Warning", "pull", "--all").LogLevel, Is.EqualTo(TestLevel.Warning));
		Assert.That(Read<RepositoryCommandLine>("-l", "WARNING", "pull", "--all").LogLevel, Is.EqualTo(TestLevel.Warning));
		Assert.That(Read<RepositoryCommandLine>("-l", "0", "pull", "--all").LogLevel, Is.EqualTo(TestLevel.Debug));

		// Another word and a number that no member has are refused with the arg's name and the names it accepts.
		foreach (var token in new[] { "loud", "17" }) {
			Assert.That(RepositoryCommandLine.TryParse(new[] { "-l", token, "pull", "--all" }, out _, out var message), Is.False, token);
			Assert.That(message, Does.Contain($"Cannot parse argument '{token}' for option '--log-level'. Must be one of: debug, info, warning."), token);
		}
	}

	[Test]
	public void GroupsAdmitAsManyArgsAsTheirPolicyAllows() {
		// A pull names objects or all of them.
		Assert.That(RepositoryCommandLine.TryParse(new[] { "pull" }, out _, out var message), Is.False);
		Assert.That(message, Does.Contain("At least one of '--objects' and '--all' is required."));

		// The root admits exactly one command.
		Assert.That(RepositoryCommandLine.TryParse(new[] { "-l", "debug" }, out _, out message), Is.False);
		Assert.That(message, Does.Contain("One of 'pull' and 'sync' is required."));

		// The converter's output formats admit at most one.
		Assert.That(ConverterCommandLine.TryParse(new[] { "-input", "a", "-json", "-xml" }, out _, out message), Is.False);
		Assert.That(message, Does.Contain("Only one of '-json' and '-xml' may be given."));
		Assert.That(ConverterCommandLine.TryParse(new[] { "-input", "a", "-json" }, out _, out message), Is.True, message);
	}

	[Test]
	public void ACommandsOwnCheckReportsItsMistake() {
		// The redirect refuses a note without a pair.
		Assert.That(SiteCommandLine.TryParse(new[] { "--redirect", "lonely" }, out _, out var message), Is.False);
		Assert.That(message, Does.Contain("A note needs -pair."));
	}

	[Test]
	public void NamesAreReadExactlyAsWritten() {
		// An unknown name is refused rather than split into shorter names, and @ is an ordinary character.
		Assert.That(SiteCommandLine.TryParse(new[] { "--cms", "-pathx" }, out _, out var message), Is.False);
		Assert.That(message, Does.Contain("'-pathx'"));
		Assert.That(ReadSite<SiteCommandLine.RedirectCommand>("--redirect", "-pair", "@old", "@new").Pair, Is.EqualTo(new[] { "@old", "@new" }));
	}

	[Test]
	public void TheRequestedCommandTypeIsReturnedOrRefused() {
		// A sync is a pull, so asking for a pull returns it.
		Assert.That(RepositoryCommandLine.TryParse(new[] { "sync", "--all" }, out RepositoryCommandLine.PullCommand pull, out var message), Is.True, message);
		Assert.That(pull, Is.InstanceOf<RepositoryCommandLine.SyncCommand>());

		// The last command is returned as a command, and asking for a command the line does not name is a mistake.
		Assert.That(RepositoryCommandLine.TryParse(new[] { "pull", "--all" }, out CommandLine last, out message), Is.True, message);
		Assert.That(last, Is.InstanceOf<RepositoryCommandLine.PullCommand>());
		Assert.That(SiteCommandLine.TryParse(new[] { "--cms" }, out SiteCommandLine.AddCommand add, out message), Is.False);
		Assert.That(add, Is.Null);
		Assert.That(message, Does.Contain("The line names no AddCommand."));
	}

	[Test]
	public void AnExactReadKnowsOnlyWhatTheClassDeclares() {
		// The built-in help is an unknown name to a strict read, and the mistakes come without the help.
		Assert.That(RepositoryCommandLine.TryParseExact(new[] { "--help" }, out var line, out var errors), Is.False);
		Assert.That(line, Is.Null);
		Assert.That(errors, Has.Some.Contains("'--help'"));
		Assert.That(RepositoryCommandLine.TryParseExact(new[] { "pull" }, out line, out errors), Is.False);
		Assert.That(errors, Is.EqualTo(new[] { "At least one of '--objects' and '--all' is required." }));

		// A good line reads as it does for people.
		Assert.That(RepositoryCommandLine.TryParseExact(new[] { "pull", "--all" }, out line, out errors), Is.True, string.Join(Environment.NewLine, errors));
		Assert.That(line.Pull.All, Is.True);
	}

	[Test]
	public void EachParseReadsANewInstance() {
		// Two reads of different lines do not share their roots or their values.
		var first = Read<RepositoryCommandLine>("pull", "--all");
		var second = Read<RepositoryCommandLine>("sync", "--all");
		Assert.That(first, Is.Not.SameAs(second));
		Assert.That(first.Sync, Is.Null);
		Assert.That(second.Pull, Is.Null);
	}

	// Reads a repository line that must parse and returns the root or the command asked for.
	private static T Read<T>(params string[] args)
		where T : class
		=> RepositoryCommandLine.TryParse(args, out T result, out var message) ? result : throw new AssertionException(message);

	// Reads a site line that must parse and returns the root or the command asked for.
	private static T ReadSite<T>(params string[] args)
		where T : class
		=> SiteCommandLine.TryParse(args, out T result, out var message) ? result : throw new AssertionException(message);

	#region Inner Types

	/// <summary>Levels that the log-level arg reads by the names they serialize with.</summary>
	public enum TestLevel {

		/// <summary>Everything.</summary>
		[EnumMember(Value = "debug")]
		Debug,

		/// <summary>Information and worse.</summary>
		[EnumMember(Value = "info")]
		Info,

		/// <summary>Warnings and errors.</summary>
		[EnumMember(Value = "warning")]
		Warning
	}

	/// <summary>A line of bare commands with -- and - args, like a repository tool's.</summary>
	[CommandLineArguments(Product = "Repository Tool", Version = "1.2.3", Copyright = "Copyright Test")]
	[CommandLineArgGroup("command", CommandLineArgGroupPolicy.ExactlyOne)]
	public class RepositoryCommandLine : CommandLineArguments<RepositoryCommandLine> {

		/// <summary>The log level, which any command accepts.</summary>
		[CommandLineArg("--log-level", "-l", Global = true, Default = TestLevel.Info, HelpText = "Logging level")]
		public TestLevel LogLevel { get; set; }

		/// <summary>The pull command.</summary>
		[CommandLineArg("pull", Group = "command", HelpText = "Pulls objects")]
		public PullCommand Pull { get; set; }

		/// <summary>The sync command.</summary>
		[CommandLineArg("sync", Group = "command", HelpText = "Pulls objects until stopped")]
		public SyncCommand Sync { get; set; }

		/// <summary>Pulls named objects, or all of them.</summary>
		public class PullCommand : CommandLine {

			/// <summary>The objects to pull.</summary>
			[CommandLineArg("--objects", "-o", Group = "target", HelpText = "Objects to pull")]
			public Guid[] Objects { get; set; }

			/// <summary>Pulls every object.</summary>
			[CommandLineArg("--all", "-a", Group = "target", HelpText = "Pull every object")]
			public bool All { get; set; }

			/// <summary>The repository folder.</summary>
			[CommandLineArg("--path", "-p", HelpText = "Repository folder")]
			public string Path { get; set; } = ".";

			/// <summary>Renders after the pull.</summary>
			[CommandLineArg("--render", HelpText = "true or false; bare means true")]
			public bool? Render { get; set; } = true;
		}

		/// <summary>A pull that repeats.</summary>
		public class SyncCommand : PullCommand {

			/// <summary>Seconds between pulls.</summary>
			[CommandLineArg("--poll-frequency", "-f", Default = 30, HelpText = "Seconds between pulls")]
			public int PollFrequency { get; set; }
		}
	}

	/// <summary>A line of dashed commands, nested commands, single-dash args and positional values.</summary>
	[CommandLineArguments(Product = "Site Tool", Version = "2.0", Copyright = "Copyright Test")]
	public class SiteCommandLine : CommandLineArguments<SiteCommandLine> {

		/// <summary>The CMS command.</summary>
		[CommandLineArg("--cms", HelpText = "Works with the CMS database")]
		public CMSCommand CMS { get; set; }

		/// <summary>The redirect command.</summary>
		[CommandLineArg("--redirect", HelpText = "Adds a redirect")]
		public RedirectCommand Redirect { get; set; }

		/// <summary>Works with the CMS database, through the commands inside it.</summary>
		public class CMSCommand : CommandLine {

			/// <summary>The repository folder.</summary>
			[CommandLineArg("-path", "-p", HelpText = "Repository folder")]
			public string Path { get; set; }

			/// <summary>Creates a database.</summary>
			[CommandLineArg("--add", HelpText = "Creates a blank CMS database")]
			public AddCommand Add { get; set; }
		}

		/// <summary>Creates a database beneath a parent page.</summary>
		public class AddCommand : CommandLine {

			/// <summary>The parent page.</summary>
			[CommandLineArg("-parent", Required = true, HelpText = "Parent page")]
			public Guid ParentPage { get; set; }

			/// <summary>The database's title.</summary>
			[CommandLineArg("-title", Default = "My Website", HelpText = "Database title")]
			public string Title { get; set; }
		}

		/// <summary>Adds a redirect from one address to another.</summary>
		public class RedirectCommand : CommandLine {

			/// <summary>The old and the new address.</summary>
			[CommandLineArg("-pair", Min = 2, Max = 2, HelpText = "Old and new address")]
			public string[] Pair { get; set; }

			/// <summary>A note kept with the redirect.</summary>
			[CommandLineValue(0, "note", HelpText = "A note")]
			public string Note { get; set; }

			/// <summary>A note needs a pair.</summary>
			protected override IEnumerable<string> Validate() {
				if (Note != null && Pair.Length == 0)
					yield return "A note needs -pair.";
			}
		}
	}

	/// <summary>A line without commands, whose args belong to the root.</summary>
	[CommandLineArgGroup("format", CommandLineArgGroupPolicy.AtMostOne)]
	public class ConverterCommandLine : CommandLineArguments<ConverterCommandLine> {

		/// <summary>The file to convert.</summary>
		[CommandLineArg("-input", "-i", Required = true, HelpText = "File to convert")]
		public string Input { get; set; }

		/// <summary>Copies to write.</summary>
		[CommandLineArg("-count", "-c", HelpText = "Copies to write")]
		public int Count { get; set; } = 1;

		/// <summary>A default of the property's type.</summary>
		[CommandLineArg("-ratio", Default = 0.5, HelpText = "Ratio")]
		public double Ratio { get; set; }

		/// <summary>A default with a token.</summary>
		[CommandLineArg("-year", Default = "{CurrentYear}", HelpText = "Year")]
		public string Year { get; set; }

		/// <summary>Writes JSON.</summary>
		[CommandLineArg("-json", Group = "format", HelpText = "Write JSON")]
		public bool Json { get; set; }

		/// <summary>Writes XML.</summary>
		[CommandLineArg("-xml", Group = "format", HelpText = "Write XML")]
		public bool Xml { get; set; }
	}

	#endregion
}
