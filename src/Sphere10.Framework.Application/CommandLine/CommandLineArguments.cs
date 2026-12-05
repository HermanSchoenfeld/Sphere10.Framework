// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.CommandLine;
using System.CommandLine.Help;
using System.CommandLine.Parsing;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Sphere10.Framework.Application;

/// <summary>
/// The root of a declarative command line over System.CommandLine. A product derives its command-line class from
/// <see cref="CommandLineArguments{TSelf}"/> and declares its options, commands and values as attributed properties. A parse turns the class into
/// System.CommandLine's symbols, lets System.CommandLine read, convert and check the line, and copies the result into a new instance.
/// </summary>
/// <remarks>
/// Each <see cref="CommandLineArgAttribute"/> becomes an <see cref="Option{T}"/> of its property's type, or a <see cref="Command"/> when the
/// property is a <see cref="CommandLine"/>, and each <see cref="CommandLineValueAttribute"/> an <see cref="Argument{T}"/>. Groups become command
/// validators. The layer adds only what System.CommandLine lacks: enumerations read by the names they serialize with, the header with the product's
/// token texts, and one message for the person.
/// </remarks>
public abstract class CommandLineArguments : CommandLine {
	private const string VersionOptionName = "--version";
	private static readonly MethodInfo CreateOptionMethod = typeof(CommandLineArguments).GetMethod(nameof(CreateOption), BindingFlags.NonPublic | BindingFlags.Instance);
	private static readonly MethodInfo CreateArgumentMethod = typeof(CommandLineArguments).GetMethod(nameof(CreateArgument), BindingFlags.NonPublic | BindingFlags.Instance);

	/// <summary>Makes the instance the root of its own line.</summary>
	protected CommandLineArguments() => Arguments = this;

	/// <summary>The class's <see cref="CommandLineArgumentsAttribute"/>, or one with the default texts when the class has none.</summary>
	protected CommandLineArgumentsAttribute Declaration => GetType().GetCustomAttribute<CommandLineArgumentsAttribute>(true) ?? new CommandLineArgumentsAttribute();

	/// <summary>The names that ask for help at any point of the line. The first is the one the help is written with.</summary>
	protected virtual string[] HelpOptionNames => new[] { "--help", "-h", "-?" };

	/// <summary>The header of every message: the product with its version, then the copyright. A line that resolves to nothing is left out.</summary>
	protected virtual string BuildHeader() => JoinLines(BuildVersion(), ResolveText(Declaration.Copyright));

	/// <summary>The product's name and version, as the version option answers.</summary>
	protected virtual string BuildVersion() => $"{ResolveText(Declaration.Product)} {ResolveText(Declaration.Version)}".Trim();

	/// <summary>
	/// The text for a person about a line that was not read: the version, or the header with the mistakes and the help of the command the line
	/// reached. Help and an empty line have no mistakes.
	/// </summary>
	protected virtual string BuildUserMessage(CommandLineErrorType errorType, string[] errors, string help) => errorType switch {
		CommandLineErrorType.None => string.Empty,
		CommandLineErrorType.Version => BuildVersion(),
		CommandLineErrorType.Invalid => JoinParagraphs(BuildHeader(), string.Join(Environment.NewLine, errors), help),
		_ => JoinParagraphs(BuildHeader(), help)
	};

	/// <summary>
	/// Resolves the tokens of a text with <c>Tools.Text.FormatEx</c>, through the token resolvers the Framework has registered. A started
	/// Framework answers the product tokens, such as <c>{ProductName}</c>, for the product it was started with, so parse after starting it.
	/// </summary>
	protected virtual string ResolveText(string text) => string.IsNullOrEmpty(text) ? string.Empty : Tools.Text.FormatEx(text);

	/// <summary>Creates a command of <paramref name="type"/>, with <see cref="TypeActivator"/>. Override to create commands through a container.</summary>
	protected virtual CommandLine CreateCommand(Type type) => (CommandLine)TypeActivator.Activate(type);

	// Reads the line into this instance and the commands it names. An exact read has no help or version option.
	private CommandLine Read(string[] args, bool exact, out CommandLineErrorType errorType, out string[] errors, out string help) {
		Guard.ArgumentNotNull(args, nameof(args));
		var syntax = BuildSyntax(!exact);
		var parse = syntax.Root.Parse(args, CreateParserConfiguration());
		errors = Array.Empty<string>();
		help = null;

		// Help, also for a line that could not run as it stands, then the version.
		if (syntax.HelpOption != null && parse.GetResult(syntax.HelpOption) != null) {
			errorType = CommandLineErrorType.Help;
			help = WriteHelp(syntax, parse);
			return null;
		}
		if (parse.Errors.Count == 0 && syntax.VersionOption != null && parse.GetResult(syntax.VersionOption) != null) {
			errorType = CommandLineErrorType.Version;
			return null;
		}

		// System.CommandLine's mistakes, then the commands' own checks once the values are copied.
		var command = parse.Errors.Count == 0 ? Bind(parse, syntax, out errors) : null;
		if (parse.Errors.Count > 0)
			errors = parse.Errors.Select(error => error.Message).Distinct().ToArray();
		if (errors.Length == 0) {
			errorType = CommandLineErrorType.None;
			return command;
		}
		errorType = args.Length == 0 ? CommandLineErrorType.Empty : CommandLineErrorType.Invalid;
		help = exact ? null : WriteHelp(syntax, parse);
		return null;
	}

	// The System.CommandLine symbols of this class and its commands, with the help and version options unless the line is read exactly.
	private Syntax BuildSyntax(bool builtIns) {
		// The root without System.CommandLine's own help, version and directives, so that every token is read as the class declares it.
		var root = new RootCommand(ResolveText(Declaration.Description));
		root.Options.Clear();
		root.Directives.Clear();
		var syntax = new Syntax(root);
		AddCommand(syntax, root, GetType(), this, new[] { GetType() });
		if (!builtIns)
			return syntax;

		var helpNames = HelpOptionNames;
		Guard.Ensure(helpNames is { Length: > 0 }, $"{GetType().Name} has no help option name.");
		syntax.HelpOption = new HelpOption(helpNames[0], helpNames.Skip(1).ToArray());
		syntax.VersionOption = new VersionOption(VersionOptionName, Array.Empty<string>());
		root.Options.Add(syntax.HelpOption);
		root.Options.Add(syntax.VersionOption);
		return syntax;
	}

	// Gives a System.CommandLine command the options, commands and values of a command class, and the validators of its groups.
	private void AddCommand(Syntax syntax, Command symbol, Type type, CommandLine sample, Type[] ancestors) {
		// A command that ends the line needs an action, or System.CommandLine asks for one of its commands.
		symbol.SetAction(_ => 0);
		var members = new List<Member>();
		syntax.Members.Add(symbol, members);

		// Options and commands in declaration order, base class first, then the values in index order.
		var properties = type
			.GetProperties(BindingFlags.Public | BindingFlags.Instance)
			.OrderBy(property => GetInheritanceDepth(property.DeclaringType))
			.ThenBy(property => property.MetadataToken)
			.ToArray();
		var groups = new Dictionary<string, List<Symbol>>(StringComparer.Ordinal);
		foreach (var property in properties) {
			var arg = property.GetCustomAttribute<CommandLineArgAttribute>(true);
			if (arg == null)
				continue;
			Symbol member;
			if (typeof(CommandLine).IsAssignableFrom(property.PropertyType)) {
				Guard.Ensure(!ancestors.Contains(property.PropertyType), $"Command-line class {property.PropertyType.Name} contains itself.");
				var child = new Command(arg.Name, ResolveText(arg.HelpText)) { Hidden = arg.Hidden };
				foreach (var alias in arg.Aliases)
					child.Aliases.Add(alias);
				symbol.Subcommands.Add(child);
				syntax.Properties.Add(child, property);
				AddCommand(syntax, child, property.PropertyType, CreateCommand(property.PropertyType), ancestors.Append(property.PropertyType).ToArray());
				member = child;
			} else {
				var option = (Option)CreateOptionMethod.MakeGenericMethod(GetValueType(property, arg.Max)).Invoke(this, new object[] { arg, property, sample, members });
				symbol.Options.Add(option);
				member = option;
			}
			if (arg.Group != null)
				(groups.TryGetValue(arg.Group, out var group) ? group : groups[arg.Group] = new List<Symbol>()).Add(member);
		}
		foreach (var (property, value) in properties
			.Select(property => (property, value: property.GetCustomAttribute<CommandLineValueAttribute>(true)))
			.Where(item => item.value != null)
			.OrderBy(item => item.value.Index)) {
			var argument = (Argument)CreateArgumentMethod.MakeGenericMethod(GetValueType(property, value.Max)).Invoke(this, new object[] { value, property, sample, members });
			symbol.Arguments.Add(argument);
		}

		// System.CommandLine does not refuse a name given twice, so the class is refused here.
		var duplicate = symbol.Options.SelectMany(option => option.Aliases.Prepend(option.Name))
			.Concat(symbol.Subcommands.SelectMany(command => command.Aliases.Prepend(command.Name)))
			.GroupBy(name => name, StringComparer.Ordinal)
			.FirstOrDefault(names => names.Count() > 1);
		Guard.Ensure(duplicate == null, $"Command-line class {type.Name} gives the name {duplicate?.Key} twice.");

		// Each group admits as many of its members as its policy allows. A group without a declaration needs at least one.
		var policies = type.GetCustomAttributes<CommandLineArgGroupAttribute>(true).ToDictionary(group => group.Name, group => group.Policy, StringComparer.Ordinal);
		foreach (var (name, group) in groups) {
			var policy = policies.TryGetValue(name, out var declared) ? declared : CommandLineArgGroupPolicy.AtLeastOne;
			symbol.Validators.Add(result => CheckGroup(result, group, policy));
		}
	}

	// An option of the property's own type, which System.CommandLine converts. Enumerations are read by the names they serialize with.
	private Option<T> CreateOption<T>(CommandLineArgAttribute arg, PropertyInfo property, CommandLine sample, List<Member> members) {
		var element = GetElementType(property.PropertyType);
		var option = new Option<T>(arg.Name, arg.Aliases) {
			Description = ResolveText(arg.HelpText),
			HelpName = arg.HelpName ?? DescribeChoices(element ?? property.PropertyType),
			Required = arg.Required,
			Hidden = arg.Hidden,
			Recursive = arg.Global
		};

		// A bool is a switch and a bool? takes an optional true or false. A list takes its tokens up to the next name.
		var many = typeof(T).IsArray;
		if (property.PropertyType == typeof(bool))
			option.Arity = ArgumentArity.Zero;
		else if (property.PropertyType == typeof(bool?))
			option.Arity = ArgumentArity.ZeroOrOne;
		else if (element != null) {
			option.AllowMultipleArgumentsPerToken = many;
			option.Arity = CreateArity(arg.Min < 0 ? 1 : arg.Min, arg.Max);
		}
		if (IsEnum(element ?? property.PropertyType))
			option.CustomParser = result => ParseEnums(result, element ?? property.PropertyType, many) is T parsed ? parsed : default;
		var declared = GetDefault(arg.Default, property, sample);
		if (declared is T value)
			option.DefaultValueFactory = _ => value;
		members.Add(new Member(
			property,
			declared is T,
			parse => parse.GetResult(option),
			element == null || many ? parse => parse.GetValue(option) : parse => ToList(element, parse.GetResult(option), parse.GetValue(option))
		));
		return option;
	}

	// A positional value of the property's own type. A list takes the tokens left, and one value is optional unless it is required.
	private Argument<T> CreateArgument<T>(CommandLineValueAttribute value, PropertyInfo property, CommandLine sample, List<Member> members) {
		var element = GetElementType(property.PropertyType);
		var argument = new Argument<T>(value.Name) {
			Description = ResolveText(value.HelpText),
			HelpName = DescribeChoices(element ?? property.PropertyType),
			Arity = element != null ? CreateArity(value.Min < 0 ? (value.Required ? 1 : 0) : value.Min, value.Max) : value.Required ? ArgumentArity.ExactlyOne : ArgumentArity.ZeroOrOne
		};
		var many = typeof(T).IsArray;
		if (IsEnum(element ?? property.PropertyType))
			argument.CustomParser = result => ParseEnums(result, element ?? property.PropertyType, many) is T parsed ? parsed : default;
		var declared = GetDefault(value.Default, property, sample);
		if (declared is T initial)
			argument.DefaultValueFactory = _ => initial;
		members.Add(new Member(
			property,
			declared is T,
			parse => parse.GetResult(argument),
			element == null || many ? parse => parse.GetValue(argument) : parse => ToList(element, parse.GetResult(argument), parse.GetValue(argument))
		));
		return argument;
	}

	// Creates the commands the line names, root first, and copies each option and value from the parse into its property.
	private CommandLine Bind(ParseResult parse, Syntax syntax, out string[] errors) {
		var path = new List<CommandResult>();
		for (var result = parse.CommandResult; result != null; result = result.Parent as CommandResult)
			path.Insert(0, result);

		var commands = new List<CommandLine>();
		var mistakes = new List<string>();
		foreach (var result in path) {
			// Each command below the root is created and set on its parent's property.
			CommandLine command = this;
			if (commands.Count > 0) {
				var parent = commands[^1];
				var property = syntax.Properties[result.Command];
				command = CreateCommand(property.PropertyType);
				command.Parent = parent;
				command.Arguments = this;
				property.SetValue(parent, command);
				parent.MarkSpecified(property.Name);
			}
			commands.Add(command);

			// The values the line gave or the declared defaults; a property without either keeps its initial value, even where System.CommandLine
			// implies one, as it implies false for a bool. A list the line leaves without a value is empty, never null. System.CommandLine reports a
			// list token it cannot convert only when the value is read.
			foreach (var member in syntax.Members[result.Command]) {
				var given = member.Find(parse);
				var implicitly = given is OptionResult { Implicit: true } or ArgumentResult { Implicit: true };
				if (given != null && (!implicitly || member.Defaulted)) {
					try {
						member.Property.SetValue(command, member.Read(parse));
					} catch (InvalidOperationException error) {
						mistakes.Add(error.Message);
					}
					if (!implicitly)
						command.MarkSpecified(member.Property.Name);
				}
				if (member.Property.GetValue(command) == null && GetElementType(member.Property.PropertyType) is { } element)
					member.Property.SetValue(command, Array.CreateInstance(element, 0));
			}
		}

		// The values' mistakes, or else the commands' own checks, root first.
		errors = mistakes.Count > 0 ? mistakes.ToArray() : commands.SelectMany(command => command.RunValidation()).ToArray();
		return commands[^1];
	}

	// The help System.CommandLine writes for the command a parse reached, asked for with the line that names the command and the help option.
	private static string WriteHelp(Syntax syntax, ParseResult parse) {
		var line = GetPath(parse.CommandResult).Append(syntax.HelpOption.Name).ToArray();
		using var writer = new StringWriter(CultureInfo.InvariantCulture);
		syntax.Root.Parse(line, CreateParserConfiguration()).Invoke(new InvocationConfiguration { Output = writer, Error = writer });
		return writer.ToString().TrimEnd();
	}

	// Adds the mistake of a group whose members the line gave too few or too many of.
	private static void CheckGroup(CommandResult result, List<Symbol> group, CommandLineArgGroupPolicy policy) {
		var given = group.Count(member => member is Option option ? result.GetResult(option) is { Implicit: false } : result.GetResult((Command)member) != null);
		var names = DescribeNames(group.Select(member => member.Name).ToArray());
		if (given == 0 && policy != CommandLineArgGroupPolicy.AtMostOne)
			result.AddError(policy == CommandLineArgGroupPolicy.AtLeastOne ? $"At least one of {names} is required." : $"One of {names} is required.");
		if (given > 1 && policy != CommandLineArgGroupPolicy.AtLeastOne)
			result.AddError($"Only one of {names} may be given.");
	}

	// Reads enumeration tokens by their member names, the names they serialize with or their members' numbers, in any case.
	private static object ParseEnums(ArgumentResult result, Type type, bool many) {
		var enumType = Nullable.GetUnderlyingType(type) ?? type;
		var flags = enumType.IsDefined(typeof(FlagsAttribute), false);
		var values = Array.CreateInstance(type, result.Tokens.Count);
		for (var i = 0; i < result.Tokens.Count; i++) {
			var token = result.Tokens[i].Value;
			if (!Tools.Enums.TryParseEnum(enumType, token, true, out var value) || !flags && !Enum.IsDefined(enumType, value)) {
				var owner = result.Parent is OptionResult option ? $"option '{option.Option.Name}'" : $"argument '{result.Argument.Name}'";
				result.AddError($"Cannot parse argument '{token}' for {owner}. Must be one of: {DescribeChoices(enumType).Replace("|", ", ")}.");
				return many ? values : null;
			}
			values.SetValue(value, i);
		}
		return many ? values : values.Length > 0 ? values.GetValue(0) : null;
	}

	// The default of an option or value: the declared one, with its tokens resolved when it is text, or the property's initial value.
	private object GetDefault(object declared, PropertyInfo property, CommandLine sample) {
		var value = declared is string text ? ResolveText(text) : declared ?? property.GetValue(sample);
		return value is false || value is Array { Length: 0 } ? null : value;
	}

	// The type System.CommandLine reads for a property: an array for a list, bool for a bool?, and the property's type otherwise. System.CommandLine
	// converts a list of at most one value as a single value, so such a list is read as its element and given to the property as an array.
	private static Type GetValueType(PropertyInfo property, int max) {
		var element = GetElementType(property.PropertyType);
		return element != null ? max == 1 ? element : element.MakeArrayType() : property.PropertyType == typeof(bool?) ? typeof(bool) : property.PropertyType;
	}

	// The value of a list read as its element: one element when the line gave a token, none otherwise.
	private static Array ToList(Type element, SymbolResult result, object value) {
		var list = Array.CreateInstance(element, result is { Tokens.Count: > 0 } ? 1 : 0);
		if (list.Length > 0)
			list.SetValue(value, 0);
		return list;
	}

	// The type of one value of an array or sequence property, or null for a property that holds one value.
	private static Type GetElementType(Type type) {
		if (type == typeof(string))
			return null;
		if (type.IsArray)
			return type.GetElementType();
		return type.IsInterface && type.IsGenericType && type.GetGenericArguments() is [var element] && type.IsAssignableFrom(element.MakeArrayType()) ? element : null;
	}

	// The names an enumeration accepts, as the help shows them in place of a value, or null for another type.
	private static string DescribeChoices(Type type) {
		var target = Nullable.GetUnderlyingType(type) ?? type;
		return target.IsEnum ? string.Join("|", Enum.GetValues(target).Cast<Enum>().Select(Tools.Enums.GetSerializableOrientedName)) : null;
	}

	// The names of the commands from the root to a command result.
	private static IEnumerable<string> GetPath(CommandResult result) {
		var names = new List<string>();
		for (; result?.Parent is CommandResult parent; result = parent)
			names.Insert(0, result.Command.Name);
		return names;
	}

	private static bool IsEnum(Type type) => (Nullable.GetUnderlyingType(type) ?? type).IsEnum;

	private static ArgumentArity CreateArity(int min, int max) => new(min, max < 0 ? ArgumentArity.ZeroOrMore.MaximumNumberOfValues : max);

	private static int GetInheritanceDepth(Type type) {
		var depth = 0;
		for (var current = type.BaseType; current != null; current = current.BaseType)
			depth++;
		return depth;
	}

	// The settings of the parser: names are read as they are written, and @ is an ordinary character.
	private static ParserConfiguration CreateParserConfiguration() => new() { EnablePosixBundling = false, ResponseFileTokenReplacer = null };

	// Names quoted and joined as a sentence lists them: 'a', 'b' and 'c'.
	private static string DescribeNames(string[] names) {
		var quoted = names.Select(name => $"'{name}'").ToArray();
		return quoted.Length < 2 ? string.Concat(quoted) : $"{string.Join(", ", quoted.Take(quoted.Length - 1))} and {quoted[^1]}";
	}

	private static string JoinLines(params string[] lines) => string.Join(Environment.NewLine, lines.Where(line => !string.IsNullOrWhiteSpace(line)));

	private static string JoinParagraphs(params string[] paragraphs)
		=> string.Join(Environment.NewLine + Environment.NewLine, paragraphs.Where(paragraph => !string.IsNullOrWhiteSpace(paragraph)));

	#region Inner Types

	// An option or value with its property, whether the layer declared its default, the result the parse holds for it and its value, which
	// System.CommandLine reads as the symbol's type.
	private sealed record Member(PropertyInfo Property, bool Defaulted, Func<ParseResult, SymbolResult> Find, Func<ParseResult, object> Read);

	// The System.CommandLine symbols of one line, with the property each command stands for and the options and values of each command.
	private sealed class Syntax {
		public Syntax(RootCommand root) => Root = root;

		public RootCommand Root { get; }

		public HelpOption HelpOption { get; set; }

		public VersionOption VersionOption { get; set; }

		public Dictionary<Command, List<Member>> Members { get; } = new();

		public Dictionary<Command, PropertyInfo> Properties { get; } = new();
	}

	#endregion

	/// <summary>Reads a line into a new <typeparamref name="TSelf"/> and returns the root or the command of type <typeparamref name="T"/>.</summary>
	private protected static bool Read<TSelf, T>(string[] args, bool exact, out T result, out string userMessage, out CommandLineErrorType errorType, out string[] errors)
		where TSelf : CommandLineArguments, new()
		where T : class {
		// The last command named, then the root, whichever is a T. A line that names another command is a mistake.
		var arguments = new TSelf();
		var command = arguments.Read(args, exact, out errorType, out errors, out var help);
		result = command as T ?? (command != null ? arguments as T : null);
		if (errorType == CommandLineErrorType.None && result == null) {
			errorType = CommandLineErrorType.Invalid;
			errors = new[] { $"The line names no {typeof(T).Name}." };
		}
		userMessage = exact ? string.Empty : arguments.BuildUserMessage(errorType, errors, help);
		return errorType == CommandLineErrorType.None;
	}
}

/// <summary>
/// The base of a product's command-line class, which names itself as <typeparamref name="TSelf"/> so that its static methods can create and
/// read it. <c>TryParse</c> reads a line for people and says why it did not, <c>TryParseExact</c> reads strictly, and <c>Parse</c> throws
/// what <c>TryParse</c> would report.
/// </summary>
/// <typeparam name="TSelf">The product's command-line class itself.</typeparam>
/// <remarks>
/// The <c>T</c> of <c>TryParse&lt;T&gt;</c> chooses what is returned. The command-line class returns the root, whose command properties hold
/// the commands the line names. A command class returns the last command the line names, and a line that names another is a mistake.
/// </remarks>
public abstract class CommandLineArguments<
	[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicProperties)] TSelf
> : CommandLineArguments
	where TSelf : CommandLineArguments<TSelf>, new() {

	/// <summary>Reads <paramref name="args"/> into the root, and throws <see cref="CommandLineParseException"/> for a line that was not read.</summary>
	public static TSelf Parse(string[] args)
		=> TryParse(args, out var arguments, out var userMessage, out var errorType) ? arguments : throw new CommandLineParseException(errorType, userMessage);

	/// <summary>Reads <paramref name="args"/> into the root. On failure <paramref name="userMessage"/> is the text to show the person.</summary>
	public static bool TryParse(string[] args, out TSelf arguments, out string userMessage) => TryParse(args, out arguments, out userMessage, out _);

	/// <summary>
	/// Reads <paramref name="args"/> into the root. On failure <paramref name="userMessage"/> is the text to show the person and
	/// <paramref name="errorType"/> says whether the line asked for help or the version, was empty or was mistaken.
	/// </summary>
	public static bool TryParse(string[] args, out TSelf arguments, out string userMessage, out CommandLineErrorType errorType)
		=> TryParse<TSelf>(args, out arguments, out userMessage, out errorType);

	/// <summary>Reads <paramref name="args"/> and returns the root or the command of type <typeparamref name="T"/>.</summary>
	public static bool TryParse<T>(string[] args, out T result, out string userMessage)
		where T : class
		=> TryParse(args, out result, out userMessage, out _);

	/// <summary>
	/// Reads <paramref name="args"/> and returns the root or the command of type <typeparamref name="T"/>. On failure
	/// <paramref name="userMessage"/> is the header with the help, the version, or the mistakes and the help of the command the line reached, and
	/// <paramref name="errorType"/> says which of those it is.
	/// </summary>
	public static bool TryParse<T>(string[] args, out T result, out string userMessage, out CommandLineErrorType errorType)
		where T : class
		=> Read<TSelf, T>(args, false, out result, out userMessage, out errorType, out _);

	/// <summary>Reads <paramref name="args"/> into the root strictly. On failure <paramref name="parseErrors"/> holds the mistakes.</summary>
	public static bool TryParseExact(string[] args, out TSelf arguments, out string[] parseErrors) => TryParseExact<TSelf>(args, out arguments, out parseErrors);

	/// <summary>
	/// Reads <paramref name="args"/> strictly and returns the root or the command of type <typeparamref name="T"/>. Only what the class declares is
	/// recognised, so help and version names are mistakes like any other unknown name. On failure <paramref name="parseErrors"/> holds the mistakes.
	/// </summary>
	public static bool TryParseExact<T>(string[] args, out T result, out string[] parseErrors)
		where T : class
		=> Read<TSelf, T>(args, true, out result, out _, out _, out parseErrors);
}
