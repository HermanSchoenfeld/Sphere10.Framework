// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Sphere10.Framework.Application.Tests;

/// <summary>Settings members whose defaults come from environment variables, through <see cref="EnvironmentDefaultAttribute"/>.</summary>
[TestFixture]
[NonParallelizable]
public class EnvironmentDefaultTests {
	private const string PortVariable = "SPHERE10_TEST_ENVDEFAULT_PORT";
	private const string HostVariable = "SPHERE10_TEST_ENVDEFAULT_HOST";
	private const string PasswordVariable = "SPHERE10_TEST_ENVDEFAULT_PASSWORD";
	private const string CountVariable = "SPHERE10_TEST_ENVDEFAULT_COUNT";
	private const string EnabledVariable = "SPHERE10_TEST_ENVDEFAULT_ENABLED";
	private const string ShadeVariable = "SPHERE10_TEST_ENVDEFAULT_SHADE";
	private const string RatioVariable = "SPHERE10_TEST_ENVDEFAULT_RATIO";
	private const string IntervalVariable = "SPHERE10_TEST_ENVDEFAULT_INTERVAL";
	private const string LimitVariable = "SPHERE10_TEST_ENVDEFAULT_LIMIT";
	private const string KeyVariable = "SPHERE10_TEST_ENVDEFAULT_KEY";
	private const string CodeVariable = "SPHERE10_TEST_ENVDEFAULT_CODE";
	private const string FirstVariable = "SPHERE10_TEST_ENVDEFAULT_FIRST";
	private const string SecondVariable = "SPHERE10_TEST_ENVDEFAULT_SECOND";
	private const string ShapeVariable = "SPHERE10_TEST_ENVDEFAULT_SHAPE";
	private const string FeaturesVariable = "SPHERE10_TEST_ENVDEFAULT_FEATURES";
	private const string GadgetVariable = "SPHERE10_TEST_ENVDEFAULT_GADGET";

	[Test]
	public void ANewRecordTakesItsDefaultsFromTheEnvironment() {
		using var port = SetVariable(PortVariable, "8080");
		using var host = SetVariable(HostVariable, "example.org");
		using var password = SetVariable(PasswordVariable, "s3cret");
		using var directory = CreateDirectory(out var path);
		ISettingsProvider provider = new DirectoryFileSettingsProvider(path);

		// The provider creates the record, as a plain constructor does
		foreach (var options in new[] { provider.Get<ServerOptions>(), new ServerOptions() }) {
			Assert.That(options.Port, Is.EqualTo(8080));
			Assert.That(options.Host, Is.EqualTo("example.org"));
			Assert.That(options.Password, Is.EqualTo("s3cret"));
		}
	}

	[Test]
	public void WithoutTheVariableTheOtherDefaultsApply([Values(null, "")] string value) {
		using var port = SetVariable(PortVariable, value);
		using var host = SetVariable(HostVariable, value);
		using var password = SetVariable(PasswordVariable, value);

		var options = new ServerOptions();

		Assert.That(options.Port, Is.EqualTo(80), "[DefaultValue]");
		Assert.That(options.Host, Is.EqualTo("localhost"), "initializer");
		Assert.That(options.Password, Is.Null);
	}

	[Test]
	public void AStoredValueComesBeforeTheEnvironment() {
		using var directory = CreateDirectory(out var path);
		var saving = ((ISettingsProvider)new DirectoryFileSettingsProvider(path)).Get<ServerOptions>();
		saving.Port = 9000;
		saving.Host = "saved.example.org";
		saving.Save();

		// The next session has the variables, and the stored record keeps its values
		using var port = SetVariable(PortVariable, "8080");
		using var host = SetVariable(HostVariable, "example.org");
		var loaded = ((ISettingsProvider)new DirectoryFileSettingsProvider(path)).Get<ServerOptions>();
		Assert.That(loaded.Port, Is.EqualTo(9000));
		Assert.That(loaded.Host, Is.EqualTo("saved.example.org"));
	}

	[Test]
	public void TheVariableIsReadWhenDefaultsAreRestored() {
		using var first = SetVariable(PortVariable, "8080");
		var options = new ServerOptions { Port = 1 };

		using var second = SetVariable(PortVariable, "8081");
		options.RestoreDefaultValues();

		Assert.That(options.Port, Is.EqualTo(8081));
	}

	[Test]
	[SetCulture("de-DE")]
	public void TheTextIsConvertedToTheMemberTypeWithTheInvariantCulture() {
		using var count = SetVariable(CountVariable, "42");
		using var enabled = SetVariable(EnabledVariable, "true");
		using var shade = SetVariable(ShadeVariable, "Dark");
		using var ratio = SetVariable(RatioVariable, "1.5");
		using var interval = SetVariable(IntervalVariable, "00:01:30");
		using var limit = SetVariable(LimitVariable, "7");
		using var key = SetVariable(KeyVariable, "0f8fad5b-d9cb-469f-a165-70867728950e");

		var options = new TypedOptions();

		Assert.That(options.Count, Is.EqualTo(42));
		Assert.That(options.Enabled, Is.True, "field");
		Assert.That(options.Shade, Is.EqualTo(Shade.Dark));
		Assert.That(options.Ratio, Is.EqualTo(1.5));
		Assert.That(options.Interval, Is.EqualTo(TimeSpan.FromSeconds(90)));
		Assert.That(options.Limit, Is.EqualTo(7));
		Assert.That(options.Key, Is.EqualTo(Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e")));
	}

	[TestCase(CountVariable, "eighty", nameof(TypedOptions.Count))]
	[TestCase(ShadeVariable, "Purple", nameof(TypedOptions.Shade))]
	[TestCase(EnabledVariable, "maybe", nameof(TypedOptions.Enabled))]
	[TestCase(ShadeVariable, "99", nameof(TypedOptions.Shade))]
	public void TextThatDoesNotConvertIsAWarningAndTheNextDefaultApplies(string variable, string text, string member) {
		using var value = SetVariable(variable, text);
		using var log = CaptureWarnings(out var warnings);

		var options = new TypedOptions();

		Assert.That(options.Count, Is.Zero);
		Assert.That(options.Shade, Is.EqualTo(Shade.Light));
		Assert.That(options.Enabled, Is.False);
		Assert.That(warnings, Has.Count.EqualTo(1));
		Assert.That(warnings.Single(), Does.Contain(variable).And.Contain(member).And.Not.Contain(text));
	}

	[Test]
	public void NumericTextGivesANamedEnumerationValueOrAnyFlagsCombination() {
		using var shade = SetVariable(ShadeVariable, "1");
		using var features = SetVariable(FeaturesVariable, "3");

		var options = new TypedOptions();

		Assert.That(options.Shade, Is.EqualTo(Shade.Dark));
		Assert.That(options.Features, Is.EqualTo(Features.Alerts | Features.Reports));
	}

	[Test]
	public void AConverterThatFailsToBeAskedIsAWarningAndTheNextDefaultApplies() {
		using var gadget = SetVariable(GadgetVariable, "spare");
		using var log = CaptureWarnings(out var warnings);

		Assert.That(new GadgetOptions().Gadget, Is.Null);
		Assert.That(warnings.Single(), Does.Contain(GadgetVariable).And.Not.Contain("spare"));
	}

	[Test]
	public void AConverterThatFailsAnotherWayNeverRevealsTheText() {
		using var code = SetVariable(CodeVariable, "leak-me");
		using var log = CaptureWarnings(out var warnings);

		Assert.That(new CodedOptions().Code, Is.Null);
		Assert.That(warnings.Single(), Does.Contain(CodeVariable).And.Not.Contain("leak-me"));
	}

	[Test]
	public void ATypeWithoutAConverterFromTextIsAWarningAndTheNextDefaultApplies() {
		using var shape = SetVariable(ShapeVariable, "round");
		using var log = CaptureWarnings(out var warnings);

		Assert.That(new ShapedOptions().Shape, Is.SameAs(ShapedOptions.Square));
		Assert.That(warnings.Single(), Does.Contain(ShapeVariable).And.Contain(nameof(ShapedOptions.Shape)).And.Not.Contain("round"));
	}

	// The first variable that supplies a value wins, and an unset, empty or unconvertible one passes on to the next default
	[TestCase("1", "2", 1, 0)]
	[TestCase(null, "2", 2, 0)]
	[TestCase("", "2", 2, 0)]
	[TestCase("bad", "2", 2, 1)]
	[TestCase("1", "bad", 1, 0)]
	[TestCase(null, null, 80, 0)]
	[TestCase("bad", "", 80, 1)]
	[TestCase("bad", "worse", 80, 2)]
	public void SeveralVariablesOnOneMemberFormAChainInDeclaredOrder(string first, string second, int expected, int warningCount) {
		using var one = SetVariable(FirstVariable, first);
		using var two = SetVariable(SecondVariable, second);
		using var log = CaptureWarnings(out var warnings);

		var options = new ChainedOptions();

		Assert.That(options.Port, Is.EqualTo(expected), "property");
		Assert.That(options.Backlog, Is.EqualTo(expected == 80 ? 10 : expected), "field");
		Assert.That(warnings, Has.Count.EqualTo(warningCount * 2));
	}

	// Any MemberDefaultAttribute is a link, so another kind of default sits in the chain where it is declared
	[TestCase(null, "2", 5)]
	[TestCase("bad", "2", 5)]
	[TestCase("1", "2", 1)]
	public void AnotherKindOfDefaultIsALinkInTheChain(string first, string second, int expected) {
		using var one = SetVariable(FirstVariable, first);
		using var two = SetVariable(SecondVariable, second);
		using var log = CaptureWarnings(out _);

		Assert.That(new MixedOptions().Port, Is.EqualTo(expected));
	}

	// A value the member refuses passes on like text that does not convert, and the warning holds neither the value nor the refusal
	[TestCase("70000", "8080", 8080, 1)]
	[TestCase("70000", null, 80, 1)]
	[TestCase("70000", "99999", 80, 2)]
	public void AValueTheMemberRefusesIsAWarningAndTheNextDefaultApplies(string first, string second, int expected, int warningCount) {
		using var one = SetVariable(FirstVariable, first);
		using var two = SetVariable(SecondVariable, second);
		using var log = CaptureWarnings(out var warnings);

		Assert.That(new GuardedOptions().Port, Is.EqualTo(expected));
		Assert.That(warnings, Has.Count.EqualTo(warningCount));
		Assert.That(warnings, Has.All.Contain($"{nameof(GuardedOptions)}.{nameof(GuardedOptions.Port)}"));
		Assert.That(warnings.First(), Does.Contain(FirstVariable));
		Assert.That(warnings, Has.None.Contain("70000").And.None.Contain("99999").And.None.Contain(GuardedOptions.Refusal));
	}

	[Test]
	public void AValueTheMemberRefusesNeverStopsALoadASaveOrAReset() {
		using var directory = CreateDirectory(out var path);
		var saving = ((ISettingsProvider)new DirectoryFileSettingsProvider(path)).Get<GuardedOptions>();
		saving.Port = 9000;
		saving.Save();

		using var first = SetVariable(FirstVariable, "70000");
		using var log = CaptureWarnings(out _);
		var loaded = ((ISettingsProvider)new DirectoryFileSettingsProvider(path)).Get<GuardedOptions>();
		Assert.That(loaded.Port, Is.EqualTo(9000), "stored");
		Assert.That(() => loaded.Save(), Throws.Nothing);
		loaded.RestoreDefaultValues();
		Assert.That(loaded.Port, Is.EqualTo(80), "[DefaultValue]");
	}

	// A link's value of another type is converted to the member's type, and one that does not convert passes on to the next link
	[TestCase(null, 3)]
	[TestCase("4", 4)]
	public void ALinkValueOfAnotherTypeIsConvertedOrPassesOn(string second, int expectedSize) {
		using var two = SetVariable(SecondVariable, second);
		using var log = CaptureWarnings(out var warnings);

		var options = new WidenedOptions();

		Assert.That(options.Count, Is.EqualTo(5L), "widened");
		Assert.That(options.Rank, Is.EqualTo(6), "converted from text");
		Assert.That(options.Size, Is.EqualTo(expectedSize));
		Assert.That(warnings.Single(), Does.Contain(nameof(FixedDefaultAttribute)).And.Contain($"{nameof(WidenedOptions)}.{nameof(WidenedOptions.Size)}")
			.And.Not.Contain("not a number"));
	}

	[Test]
	public void LoadingIntoDefaultsWithAnUnconvertibleVariableTakesTheNextDefault() {
		using var directory = CreateDirectory(out var path);
		((ISettingsProvider)new DirectoryFileSettingsProvider(path)).Get<ServerOptions>().Save();
		// A record saved before Port existed lacks it
		var file = Directory.GetFiles(path).Single();
		var record = JObject.Parse(File.ReadAllText(file));
		Assert.That(record.Remove(nameof(ServerOptions.Port)), Is.True);
		File.WriteAllText(file, record.ToString());

		using var port = SetVariable(PortVariable, "80a");
		using var log = CaptureWarnings(out var warnings);
		var loaded = (ServerOptions)new DirectoryFileSettingsProvider(path).LoadSetting(new ServerOptions());

		Assert.That(loaded.Port, Is.EqualTo(80), "[DefaultValue]");
		Assert.That(warnings, Is.Not.Empty.And.All.Contain(PortVariable).And.All.Not.Contain("80a"));
	}

	[Test]
	public void AnUnconvertibleVariableNeverStopsALoadASaveOrAReset() {
		using var directory = CreateDirectory(out var path);
		var saving = ((ISettingsProvider)new DirectoryFileSettingsProvider(path)).Get<ServerOptions>();
		saving.Port = 9000;
		saving.Save();

		// Every construction reads the variable, the provider's included, and none of them throws
		using var port = SetVariable(PortVariable, "80a");
		using var log = CaptureWarnings(out var warnings);
		var loaded = ((ISettingsProvider)new DirectoryFileSettingsProvider(path)).Get<ServerOptions>();
		Assert.That(loaded.Port, Is.EqualTo(9000), "stored");
		loaded.Port = 9001;
		Assert.That(() => loaded.Save(), Throws.Nothing);
		Assert.That(((ISettingsProvider)new DirectoryFileSettingsProvider(path)).Get<ServerOptions>().Port, Is.EqualTo(9001));
		loaded.RestoreDefaultValues();
		Assert.That(loaded.Port, Is.EqualTo(80), "[DefaultValue]");
		Assert.That(warnings, Is.Not.Empty.And.All.Contain(PortVariable).And.All.Not.Contain("80a"));
	}

	[Test]
	public void TheConverterOfTheMemberTypeConvertsTheText() {
		using var code = SetVariable(CodeVariable, "A7");

		Assert.That(new CodedOptions().Code, Is.EqualTo(new Code("A7")));
	}

	[Test]
	public void LoadingIntoDefaultsKeepsStoredValuesAndTakesTheVariableForAMissingMember() {
		using var directory = CreateDirectory(out var path);
		var saving = ((ISettingsProvider)new DirectoryFileSettingsProvider(path)).Get<ServerOptions>();
		saving.Port = 9000;
		saving.Host = "saved.example.org";
		saving.Save();
		// A record saved before Host existed lacks it
		var file = Directory.GetFiles(path).Single();
		var record = JObject.Parse(File.ReadAllText(file));
		Assert.That(record.Remove(nameof(ServerOptions.Host)), Is.True);
		File.WriteAllText(file, record.ToString());

		// The screen, block and plugin adapters load into the defaults object they hold
		using var port = SetVariable(PortVariable, "8080");
		using var host = SetVariable(HostVariable, "example.org");
		var loaded = (ServerOptions)new DirectoryFileSettingsProvider(path).LoadSetting(new ServerOptions());

		Assert.That(loaded.Port, Is.EqualTo(9000), "stored");
		Assert.That(loaded.Host, Is.EqualTo("example.org"), "environment");
	}

	[Test]
	public void TheCachedProviderSharesTheRecordAndKeepsWhatWasSaved() {
		using var directory = CreateDirectory(out var path);
		using var first = SetVariable(PortVariable, "8080");
		ISettingsProvider cache = new CachedSettingsProvider(new DirectoryFileSettingsProvider(path));
		var options = cache.Get<ServerOptions>();

		Assert.That(options.Port, Is.EqualTo(8080));
		Assert.That(cache.Get<ServerOptions>(), Is.SameAs(options));

		// Once saved, a later session's cache reads the stored value whatever the variable says
		options.Port = 9000;
		options.Save();
		using var second = SetVariable(PortVariable, "8081");
		ISettingsProvider next = new CachedSettingsProvider(new DirectoryFileSettingsProvider(path));
		Assert.That(next.Get<ServerOptions>().Port, Is.EqualTo(9000));
	}

	[Test]
	public void AnEncryptedMemberStoresTheEnvironmentValueEncrypted() {
		using var password = SetVariable(PasswordVariable, "s3cret");
		using var directory = CreateDirectory(out var path);
		var options = ((ISettingsProvider)new DirectoryFileSettingsProvider(path)).Get<ServerOptions>();

		options.Save();

		Assert.That(File.ReadAllText(Directory.GetFiles(path).Single()), Does.Contain("\"cipher:s3cret\""));
		Assert.That(options.Password, Is.EqualTo("s3cret"));
		var loaded = ((ISettingsProvider)new DirectoryFileSettingsProvider(path)).Get<ServerOptions>();
		Assert.That(loaded.Password, Is.EqualTo("s3cret"));
	}

	[TestCase(null)]
	[TestCase("")]
	[TestCase(" ")]
	public void TheAttributeNeedsAVariableName(string variable)
		=> Assert.That(() => new EnvironmentDefaultAttribute(variable), Throws.InstanceOf<ArgumentException>());

	// Sets a variable for one test and restores what the process had before
	private static IDisposable SetVariable(string name, string value) {
		var previous = Environment.GetEnvironmentVariable(name);
		Environment.SetEnvironmentVariable(name, value);
		return Tools.Scope.ExecuteOnDispose(() => Environment.SetEnvironmentVariable(name, previous));
	}

	// Collects this fixture's warnings, which name its variables or its own link type, from the system log until the scope ends
	private static IDisposable CaptureWarnings(out List<string> warnings) {
		var captured = new List<string>();
		var logger = new ActionLogger(_ => { }, _ => { }, message => {
			if (message.Contains("SPHERE10_TEST_ENVDEFAULT_") || message.Contains(nameof(FixedDefaultAttribute)))
				captured.Add(message);
		}, _ => { });
		SystemLog.RegisterLogger(logger);
		warnings = captured;
		return Tools.Scope.ExecuteOnDispose(() => SystemLog.DeregisterLogger(logger));
	}

	// Creates an empty settings directory that the scope deletes
	private static IDisposable CreateDirectory(out string path) {
		var created = Path.Combine(Path.GetTempPath(), "Sphere10EnvironmentDefault-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(created);
		path = created;
		return Tools.Scope.ExecuteOnDispose(() => Directory.Delete(created, true));
	}

	#region Inner Types

	public enum Shade {
		Light,
		Dark
	}

	public sealed class ServerOptions : SettingsObject {
		[EnvironmentDefault(PortVariable)]
		[DefaultValue(80)]
		public int Port { get; set; }

		[EnvironmentDefault(HostVariable)]
		public string Host { get; set; } = "localhost";

		[EnvironmentDefault(PasswordVariable)]
		[ProbeEncryption]
		public string Password { get; set; }
	}

	public sealed class TypedOptions : SettingsObject {
		[EnvironmentDefault(EnabledVariable)]
		public bool Enabled;

		[EnvironmentDefault(CountVariable)]
		public int Count { get; set; }

		[EnvironmentDefault(ShadeVariable)]
		public Shade Shade { get; set; }

		[EnvironmentDefault(RatioVariable)]
		public double Ratio { get; set; }

		[EnvironmentDefault(IntervalVariable)]
		public TimeSpan Interval { get; set; }

		[EnvironmentDefault(LimitVariable)]
		public int? Limit { get; set; }

		[EnvironmentDefault(KeyVariable)]
		public Guid Key { get; set; }

		[EnvironmentDefault(FeaturesVariable)]
		public Features Features { get; set; }
	}

	[TypeConverter(typeof(CodeConverter))]
	public sealed record Code(string Value);

	public sealed class CodedOptions : SettingsObject {
		[EnvironmentDefault(CodeVariable)]
		public Code Code { get; set; }
	}

	public sealed class ChainedOptions : SettingsObject {
		[EnvironmentDefault(FirstVariable)]
		[EnvironmentDefault(SecondVariable)]
		public int Backlog = 10;

		[EnvironmentDefault(FirstVariable)]
		[EnvironmentDefault(SecondVariable)]
		[DefaultValue(80)]
		public int Port { get; set; }
	}

	public sealed class MixedOptions : SettingsObject {
		[EnvironmentDefault(FirstVariable)]
		[FixedDefault(5)]
		[EnvironmentDefault(SecondVariable)]
		[DefaultValue(80)]
		public int Port { get; set; }
	}

	public sealed class GuardedOptions : SettingsObject {
		public const string Refusal = "port out of range";
		private int _port = 1;

		[EnvironmentDefault(FirstVariable)]
		[EnvironmentDefault(SecondVariable)]
		[DefaultValue(80)]
		public int Port {
			get => _port;
			set => _port = value is > 0 and <= 65535 ? value : throw new ArgumentOutOfRangeException(nameof(value), Refusal);
		}
	}

	public sealed class WidenedOptions : SettingsObject {
		[FixedDefault(5)]
		public long Count { get; set; }

		[FixedDefault("6")]
		public int Rank { get; set; }

		[FixedDefault("not a number")]
		[EnvironmentDefault(SecondVariable)]
		[DefaultValue(3)]
		public int Size { get; set; }
	}

	// A link that always supplies its value. This assembly sees the Application internals, so the override keeps protected internal
	public sealed class FixedDefaultAttribute(object value) : MemberDefaultAttribute {
		protected internal override bool TryGetDefault(Type type, string member, out object supplied) {
			supplied = value;
			return true;
		}
	}

	[Flags]
	public enum Features {
		None = 0,
		Alerts = 1,
		Reports = 2
	}

	// A type whose converter fails when it is asked whether it reads text
	[TypeConverter(typeof(GadgetConverter))]
	public sealed class Gadget;

	public sealed class GadgetConverter : TypeConverter {
		public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => throw new InvalidOperationException("broken converter");
	}

	public sealed class GadgetOptions : SettingsObject {
		[EnvironmentDefault(GadgetVariable)]
		public Gadget Gadget { get; set; }
	}

	// A type with no converter from text
	public sealed class Shape;

	public sealed class ShapedOptions : SettingsObject {
		public static readonly Shape Square = new();

		[EnvironmentDefault(ShapeVariable)]
		public Shape Shape { get; set; } = Square;
	}

	// Reads a Code from text, and fails with an exception type converters do not usually throw, whose message repeats the text
	public sealed class CodeConverter : TypeConverter {
		public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string);

		public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
			=> ((string)value).StartsWith("leak") ? throw new InvalidOperationException($"Cannot read '{value}'.") : new Code((string)value);
	}

	// A deterministic encryption keeps these tests off the application's static secret, and keeps null as EncryptedStringAttribute does
	public sealed class ProbeEncryptionAttribute : EncryptedStringAttribute {
		public override string Encrypt(string value) => value == null ? null : "cipher:" + value;

		public override string Decrypt(string value) => value?.Substring("cipher:".Length);
	}

	#endregion
}
