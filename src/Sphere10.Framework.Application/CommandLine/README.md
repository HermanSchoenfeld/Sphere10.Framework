# Command lines

Declarative command lines on top of [System.CommandLine](https://learn.microsoft.com/dotnet/standard/commandline/). A product describes its command line as one class whose attributed properties are its args, commands and positional values, and `TryParse` reads `args` into a new instance of it.

The layer is a thin mapping. It turns each attributed property into a System.CommandLine symbol of the property's own type: an `Option<T>`, a `Command` or an `Argument<T>`. System.CommandLine then reads the tokens, converts the values, applies the defaults, checks required args and arity, and writes the help and the mistakes. The layer copies the result into the class's properties, checks the groups and the class's own rules, and puts a header with the product, its version and its copyright above every answer. When the line is not one to run, `TryParse` returns the text to show the person: the help for an empty line or a request for help, the version, or the mistakes followed by the help of the command the line reached.

```csharp
using Sphere10.Framework.Application;

[CommandLineArguments(Copyright = "Copyright (c) Example Software")]
[CommandLineArgGroup("command", CommandLineArgGroupPolicy.ExactlyOne)]
public sealed class RepositoryCommandLine : CommandLineArguments<RepositoryCommandLine> {

	[CommandLineArg("--verbosity", "-v", Global = true, Default = Verbosity.Normal, HelpText = "How much to report")]
	public Verbosity Verbosity { get; set; }

	[CommandLineArg("pull", HelpText = "Pulls objects into the repository", Group = "command")]
	public PullCommand Pull { get; set; }

	[CommandLineArg("sync", HelpText = "Pulls objects, then keeps pulling their changes", Group = "command")]
	public SyncCommand Sync { get; set; }
}

[CommandLineArgGroup("target", CommandLineArgGroupPolicy.ExactlyOne)]
public class PullCommand : CommandLine {

	[CommandLineArg("--objects", "-o", HelpText = "Objects to pull", Group = "target")]
	public string[] Objects { get; set; }

	[CommandLineArg("--all", "-a", HelpText = "Pull every object", Group = "target")]
	public bool All { get; set; }

	[CommandLineArg("--path", "-p", HelpText = "Repository folder")]
	public string Path { get; set; } = ".";
}

public sealed class SyncCommand : PullCommand {

	[CommandLineArg("--poll-frequency", "-f", Default = 30, HelpText = "Seconds between checks")]
	public int PollFrequency { get; set; }
}

public enum Verbosity { Quiet, Normal, Detailed }
```

```csharp
static int Main(string[] args) {
	var framework = Sphere10Framework.Instance
		.Build()
		.AddModule<ModuleConfiguration>();

	// Parse inside the started Framework, whose token resolvers answer {ProductName} and the other product tokens.
	using (framework.Start()) {
		if (!RepositoryCommandLine.TryParse(args, out var line, out var message)) {
			Console.Error.WriteLine(message);
			return 1;
		}
		if (line.Sync != null)
			return Sync(line.Sync, line.Verbosity);
		return Pull(line.Pull, line.Verbosity);
	}
}
```

`tool pull -o a b -p repo -v detailed` sets `line.Pull` with two objects, the folder `repo` and `Verbosity.Detailed`, and leaves `line.Sync` null. `tool pull` is refused with the group's mistake and the help of `pull`:

```text
Tool 1.0
Copyright (c) Example Software

One of '--objects' and '--all' is required.

Description:
  Pulls objects into the repository

Usage:
  tool pull [options]

Options:
  -o, --objects <objects>                  Objects to pull
  -a, --all                                Pull every object
  -p, --path <path>                        Repository folder [default: .]
  -v, --verbosity <Quiet|Normal|Detailed>  How much to report [default: Normal]
  -?, -h, --help                           Show help and usage information
```

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`CommandLine`](CommandLine.cs) | abstract class | The base of a command, with its `Parent`, its root `Arguments`, `WasSpecified` and the overridable `Validate` |
| [`CommandLineArgAttribute`](CommandLineArgAttribute.cs) | attribute | `[CommandLineArg]` declares a property as an option or a command under its exact name and aliases, with its help text, default, group, value counts and whether it is required, hidden or global |
| [`CommandLineArgGroupAttribute`](CommandLineArgGroupAttribute.cs) | attribute | Declares on a command class how many args of one named group a line must or may give |
| [`CommandLineArgGroupPolicy`](CommandLineArgGroupPolicy.cs) | enum | `AtLeastOne`, `AtMostOne` or `ExactlyOne` arg of a group |
| [`CommandLineArguments`](CommandLineArguments.cs) | abstract class | The root of a line, which maps the class onto System.CommandLine's symbols and binds the parse to its properties, with overridable texts, help names and command creation |
| [`CommandLineArguments<TSelf>`](CommandLineArguments.cs) | abstract class | The base of a product's command-line class, with the static `TryParse`, `TryParseExact` and `Parse`, which throws what `TryParse` reports |
| [`CommandLineArgumentsAttribute`](CommandLineArgumentsAttribute.cs) | attribute | The product, version, copyright and description of a line, as text with product tokens |
| [`CommandLineErrorType`](CommandLineErrorType.cs) | enum | Why `TryParse` did not read a line: `None`, `Help`, `Version`, `Empty` or `Invalid` |
| [`CommandLineParseException`](CommandLineParseException.cs) | exception | Thrown by `Parse` for a line that `TryParse` would not read, with the message for the person and its `ErrorType` |
| [`CommandLineValueAttribute`](CommandLineValueAttribute.cs) | attribute | `[CommandLineValue]` declares a property as the positional value at an index, with its help text, default and value counts |

## Names

An arg's name is exactly what the line gives, prefix included, and the product chooses the style by declaring it. `pull`, `--pull`, `-p` and `/p` are all valid names, so a line can mix bare commands with dashed args or use `--cms --add -parent <id>` throughout. Aliases are further names for the same arg. Names are matched case-sensitively and are never bundled, so `-pa` is one name rather than `-p` and `-a`. A value may follow its name as the next token or after `=` or `:`, as in `-count=5` or `-count:5`. A token that starts with `@` is an ordinary value, not a response file.

## Args and commands

Every attributed property is an arg. An arg whose property type derives from `CommandLine` is a command, which the line names to enter that class's own args, and its property stays null unless the line names it. Commands nest to any depth, so `tool --cms --add -parent <id> -title Docs` creates the `--cms` command, then its `--add` command, and sets both properties.

Once the line names a command, the rest of the line belongs to that command. The args of the commands above it are no longer recognised there unless they are declared `Global`, which makes them valid after any command below the one that declares them, as `-v` is after `pull` above. Each command created has its `Parent` set to the command above it and `Arguments` set to the root.

A command class inherits its base class's args and groups, so `sync` above accepts everything `pull` does. Args are ordered base class first, then in declaration order, which is the order of the help.

## Value types

The property's type is the option's type, so System.CommandLine converts every value: `int`, `double`, `Guid`, `DateTime`, `TimeSpan` and the other types it knows need no extra code, and a token it cannot convert is refused with the token and the option's name. System.CommandLine 3.0 ships a .NET 10 build and a .NET Standard build, and the one an application on .NET 8 or 9 gets does not read `TimeOnly`. The type also sets how many tokens the option takes after its name.

| Property type | Takes |
|---|---|
| `bool` | No token, so naming the option is its value |
| `bool?` | An optional `true` or `false`, and `true` when named alone. The property stays null when the line leaves the option out |
| Any other single value | One token, even one that starts with a dash, so `-count -5` reads `-5` |
| Array or sequence | Every token up to the next name in scope, at least `Min` and at most `Max` (one or more by default), also after the name given again |

```csharp
[CommandLineArg("-from", Min = 2, Max = 2, HelpText = "The old and the new address")]
public string[] Pair { get; set; }
```

A list with `Max = 1` takes one value and still reaches its property as an array, which suits an option that a command uses only when the line gives it.

An enumeration accepts its member names and the names its `EnumMember` attributes give, in any case, and the number of a member. It refuses another word and a number that no member has, naming the option and the names it accepts. The help shows the names in place of the value, as `<Quiet|Normal|Detailed>` above.

## Positional values

A `[CommandLineValue(index, name)]` property takes a token that matches no name in scope. Values are numbered from 0 in the order the line gives them, and only the last should be an array, which takes every token left.

```csharp
public sealed class RedirectCommand : CommandLine {

	[CommandLineArg("-from", Min = 2, Max = 2, HelpText = "The old and the new address")]
	public string[] Pair { get; set; }

	[CommandLineValue(0, "note", HelpText = "Why the page moved")]
	public string Note { get; set; }
}
```

`tool --redirect -from a b c` reads `a` and `b` into `Pair`, because it takes no more than two, and `c` into `Note`.

## Defaults

An arg or value that the line does not give takes its attribute's `Default`, which is of the property's type, as `Default = 30` is for `PollFrequency` above. Without one it keeps the value its property was initialised with, so `Path` above is `.` unless the line gives `-p`. An array that the line does not give is empty rather than null. A text default has its product tokens resolved, so `Default = "{CurrentYear}"` works on a text property. The help shows each default as System.CommandLine writes it, so an enumeration's default shows its member name, which the line also accepts.

`WasSpecified(nameof(Property))` tells a value the line gave from a default, and is true for a command property when the line named the command.

## Required args and groups

`Required = true` makes the line give an arg or a value.

Args that share a `Group` are counted together. `[CommandLineArgGroup(name, policy)]` on the command class sets how many of them the line must give: `AtLeastOne`, `AtMostOne` or `ExactlyOne`. A group without a `[CommandLineArgGroup]` needs at least one. Commands can be grouped like any other arg, as `pull` and `sync` are above. The groups become validators of the System.CommandLine command, so their mistakes come with System.CommandLine's own.

## Validation

A rule that the attributes cannot express goes in an override of `Validate`, which runs after every value of the line has been read and only when the line has no other mistake. Each text it returns is reported as a mistake, with the help of the command reached.

```csharp
protected override IEnumerable<string> Validate() {
	if (Note != null && Pair.Length == 0)
		yield return "A note needs -from.";
}
```

## Reading a line

`CommandLineArguments<TSelf>` reads a line in three ways. Each creates a new instance of the class, so parses never share state.

| Method | Use it to | On failure |
|---|---|---|
| `TryParse(args, out line, out userMessage)` | Run a line typed by a person | `userMessage` is the text to show, and help and the version count as failures because there is nothing to run |
| `TryParse(args, out line, out userMessage, out errorType)` | Also tell help and the version from mistakes, for example to set exit codes | As above, and `errorType` is `Help`, `Version`, `Empty` or `Invalid` |
| `TryParseExact(args, out line, out parseErrors)` | Read a line built by a program | `parseErrors` holds the mistakes. Only what the class declares is recognised, so `--help` and `--version` are mistakes too |
| `Parse(args)` | Read a line that must be valid | Throws `CommandLineParseException`, whose message is `userMessage` and whose `ErrorType` is `errorType` |

| The line | `userMessage` |
|---|---|
| Empty | The header and the help of the root, which lists the commands, with no mistakes |
| Asks for help with `--help`, `-h` or `-?` after any command | The header and the help of the command asked about |
| Asks for the version with `--version` | The product and its version |
| Has a mistake | The header, every mistake, then the help of the command the line reached |

```csharp
if (!RepositoryCommandLine.TryParse(args, out var line, out var message, out var errorType)) {
	var isMistake = errorType is CommandLineErrorType.Invalid or CommandLineErrorType.Empty;
	(isMistake ? Console.Error : Console.Out).WriteLine(message);
	return isMistake ? 1 : 0;
}
```

The `T` of `TryParse<T>` and `TryParseExact<T>` chooses what is returned. The command-line class returns the root. A command class returns the last command the line names, and a line that names a command of another type is refused. `SyncCommand` derives from `PullCommand`, so both `pull` and `sync` lines return a `PullCommand` here.

```csharp
if (RepositoryCommandLine.TryParse(args, out PullCommand pull, out var message))
	Pull(pull, ((RepositoryCommandLine)pull.Arguments).Verbosity);
```

A line that names no command fills the root's own args, so a tool without commands declares its args on the root class.

```csharp
[CommandLineArguments(Product = "Converter", Version = "2.0")]
[CommandLineArgGroup("format", CommandLineArgGroupPolicy.AtMostOne)]
public sealed class ConverterCommandLine : CommandLineArguments<ConverterCommandLine> {

	[CommandLineArg("-input", "-i", Required = true, HelpText = "File to convert")]
	public string Input { get; set; }

	[CommandLineArg("-count", "-c", HelpText = "Records to skip, negative to count from the end")]
	public int Count { get; set; } = 1;

	[CommandLineArg("-json", Group = "format")]
	public bool Json { get; set; }

	[CommandLineArg("-xml", Group = "format")]
	public bool Xml { get; set; }
}
```

`converter -input a.csv -count -5 -json` sets all three, and `converter -input a.csv -json -xml` is refused with `Only one of '-json' and '-xml' may be given.`

## Header, help and version

`[CommandLineArguments]` sets the texts of the header and the version. `Product`, `Version`, `Copyright` and `Description` default to the tokens `{ProductName}`, `{ProductVersion}`, `{CopyrightNotice}` and `{ProductDescription}`. A product declares other texts on the attribute, for example `Version = "{ProductLongVersion}"` for the four-part version. The same tokens may appear in `HelpText` and in text defaults.

Every text goes through `Tools.Text.FormatEx`, the Framework's [token formatter](../../Sphere10.Framework/Text/README.md#token-formatting). The application module's token resolvers answer the product tokens for the product the Framework was started with: the entry assembly, unless the builder names another with `UseAssemblyInfo(assembly)` or `WithProductInformation(...)`. So parse inside the started Framework, as `Main` above does. Before it starts, or after it ends, only the built-in tokens such as `{CurrentYear}` resolve, and a product token stays as written.

System.CommandLine writes the help, through its `HelpOption`. Every line understands `--help`, `-h` and `-?` after any command, and `--version` at the start, which answers the product's own version text rather than the assembly's.

## Overrides

| Override | Default |
|---|---|
| `HelpOptionNames` | `--help`, `-h` and `-?`, of which the first is the one the help names |
| `BuildHeader()` | The product and version, then the copyright |
| `BuildVersion()` | The resolved `Product` and `Version` |
| `BuildUserMessage(errorType, errors, help)` | Chooses the text for each error type, as the table above shows |
| `ResolveText(text)` | `Tools.Text.FormatEx` through the Framework's registered token resolvers |
| `CreateCommand(type)` | `TypeActivator.Activate`, which a product replaces to create commands through its container |

```csharp
public sealed class ScheduleCommandLine : CommandLineArguments<ScheduleCommandLine> {

	[CommandLineArg("-at", HelpText = "Time of day")]
	public TimeSpan At { get; set; }

	[CommandLineArg("run")]
	public RunCommand Run { get; set; }

	protected override string[] HelpOptionNames => new[] { "/?" };

	protected override CommandLine CreateCommand(Type type) => type == typeof(RunCommand) ? new RunCommand(TimeProvider.System) : base.CreateCommand(type);
}
```

`schedule -at 12:30 run` reads the time with System.CommandLine and creates `run` with the product's own constructor. Only `/?` asks for help, so `--help` is an unknown name.

## Mistakes in the class

The layer throws `InvalidOperationException` when it maps a class in which a command contains itself or a command gives the same name twice, because System.CommandLine accepts both without complaint.

## Trimming and Native AOT

The layer reads the classes by reflection. `CommandLineArguments<TSelf>` keeps the public constructor and properties of the command-line class itself, but a trimmed or Native AOT application also has to keep the command classes it reaches through its properties, for example with `DynamicDependency` on the command-line class's constructor:

```csharp
[DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicProperties, typeof(PullCommand))]
[DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicProperties, typeof(SyncCommand))]
public RepositoryCommandLine() {
}
```

The layer also creates each `Option<T>` and `Argument<T>` for the property's type with `MakeGenericMethod`, which Native AOT supports only for instantiations it compiled ahead of time. Check a Native AOT build of a product with value-type options before relying on it.

The [command-line tests](../../../tests/Sphere10.Framework.Application.Tests/CommandLine/) cover each rule on this page.
