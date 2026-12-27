// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using NUnit.Framework;

namespace Sphere10.Framework.Data.Tests;

/// <summary>
/// The SQL literal of a value is the same under every culture of the thread that writes it, and every value has one. The cultures here
/// write a decimal comma, a minus sign that is not the hyphen, a time separator that is not the colon, and years of another calendar.
/// </summary>
[TestFixture]
public class SQLLiteralTests {

	private static readonly string[] Cultures = { "en-US", "de-DE", "sv-SE", "fi-FI", "fr-FR", "th-TH", "ar-SA", "fa-IR" };

	private enum Colour : short {
		Red = 1,
		Green = 2,
		Faded = -3
	}

	private sealed class Named {
		public override string ToString() => "O'Brien";
	}

	/// <summary>Numbers are written with a decimal point, a hyphen for the minus sign and no grouping.</summary>
	[TestCaseSource(nameof(Cultures))]
	public void NumbersAreWrittenTheSameUnderEveryCulture(string culture) => UnderCulture(culture, () => {
		Assert.That(Tools.Object.ToSQLString(19.95m), Is.EqualTo("19.95"));
		Assert.That(Tools.Object.ToSQLString(-1234567.5m), Is.EqualTo("-1234567.5"));
		Assert.That(Tools.Object.ToSQLString(19.95d), Is.EqualTo("19.95"));
		Assert.That(Tools.Object.ToSQLString(-0.5d), Is.EqualTo("-0.5"));
		Assert.That(Tools.Object.ToSQLString(1.5f), Is.EqualTo("1.5"));
		Assert.That(Tools.Object.ToSQLString(-5), Is.EqualTo("-5"));
		Assert.That(Tools.Object.ToSQLString(-5L), Is.EqualTo("-5"));
		Assert.That(Tools.Object.ToSQLString((short)-5), Is.EqualTo("-5"));
		Assert.That(Tools.Object.ToSQLString((sbyte)-5), Is.EqualTo("-5"));
		Assert.That(Tools.Object.ToSQLString(1234567UL), Is.EqualTo("1234567"));
	});

	/// <summary>Dates and times are written in the Gregorian calendar with hyphens and colons.</summary>
	[TestCaseSource(nameof(Cultures))]
	public void DatesAndTimesAreWrittenTheSameUnderEveryCulture(string culture) => UnderCulture(culture, () => {
		Assert.That(Tools.Object.ToSQLString(new DateTime(2026, 12, 24, 13, 45, 30, 123)), Is.EqualTo("'2026-12-24 13:45:30.123'"));
		Assert.That(Tools.Object.ToSQLString(new DateTimeOffset(2026, 12, 24, 13, 45, 30, 123, TimeSpan.FromHours(10))), Is.EqualTo("'2026-12-24 13:45:30.123+10:00'"));
		Assert.That(Tools.Object.ToSQLString(new DateTimeOffset(2026, 12, 24, 13, 45, 30, 123, TimeSpan.FromHours(-3.5))), Is.EqualTo("'2026-12-24 13:45:30.123-03:30'"));
		Assert.That(Tools.Object.ToSQLString(new DateOnly(2026, 12, 24)), Is.EqualTo("'2026-12-24'"));
		Assert.That(Tools.Object.ToSQLString(new TimeOnly(13, 45, 30, 123)), Is.EqualTo("'13:45:30.123'"));
		Assert.That(Tools.Object.ToSQLString(new TimeSpan(1, 2, 3, 4, 5)), Is.EqualTo("'1.02:03:04.0050000'"));
	});

	/// <summary>Every dialect writes numbers and times the same under every culture.</summary>
	[TestCaseSource(nameof(Cultures))]
	public void EveryDialectWritesTheSameUnderEveryCulture(string culture) => UnderCulture(culture, () => {
		foreach (var builder in Builders()) {
			var dialect = builder.GetType().Name;
			Assert.That(Literal(builder, -19.95m), Is.EqualTo("-19.95"), dialect);
			Assert.That(Literal(builder, 0.125d), Is.EqualTo("0.125"), dialect);
			Assert.That(Literal(builder, -5L), Is.EqualTo("-5"), dialect);
			Assert.That(Literal(builder, new DateTime(2026, 12, 24, 13, 45, 30, 123)), Does.Contain("'2026-12-24 13:45:30.123'"), dialect);
			Assert.That(Literal(builder, new DateTimeOffset(2026, 12, 24, 13, 45, 30, 123, TimeSpan.FromHours(10))), Does.Contain("2026-12-24 13:45:30.123").And.Contain("+10:00"), dialect);
		}
	});

	/// <summary>A value put in a statement's placeholder, or cast as it is, is written the same under every culture.</summary>
	[TestCaseSource(nameof(Cultures))]
	public void AValueInAPlaceholderIsWrittenTheSameUnderEveryCulture(string culture) => UnderCulture(culture, () => {
		foreach (var builder in Builders()) {
			var dialect = builder.GetType().Name;
			builder.Clear();
			Assert.That(builder.Emit("WHERE Price > {0}", -19.95m).ToString(), Does.Contain("WHERE Price > -19.95"), dialect);
			builder.Clear();
			Assert.That(builder.Cast(SQLBuilderStringValueKind.Auto, 0.125d, typeof(decimal)).ToString(), Does.Contain("CAST(0.125 AS "), dialect);
		}
	});

	/// <summary>An enum is written as its number.</summary>
	[TestCaseSource(nameof(Cultures))]
	public void AnEnumIsWrittenAsItsNumber(string culture) => UnderCulture(culture, () => {
		Assert.That(Tools.Object.ToSQLString(Colour.Green), Is.EqualTo("2"));
		Assert.That(Tools.Object.ToSQLString(Colour.Faded), Is.EqualTo("-3"));
		Assert.That(Tools.Object.ToSQLString(DayOfWeek.Wednesday), Is.EqualTo("3"));
	});

	/// <summary>Characters are quoted with their quotes doubled, whether one character, an array of them or text.</summary>
	[Test]
	public void CharactersAreQuotedWithTheirQuotesDoubled() {
		Assert.That(Tools.Object.ToSQLString("O'Brien"), Is.EqualTo("'O''Brien'"));
		Assert.That(Tools.Object.ToSQLString("O'Brien".ToCharArray()), Is.EqualTo("'O''Brien'"));
		Assert.That(Tools.Object.ToSQLString('x'), Is.EqualTo("'x'"));
		Assert.That(Tools.Object.ToSQLString('\''), Is.EqualTo("''''"));
	}

	/// <summary>A value of a type with no literal of its own is written as its quoted text, where it was written as empty text.</summary>
	[Test]
	public void AValueOfAnyOtherTypeIsWrittenAsItsQuotedText() {
		Assert.That(Tools.Object.ToSQLString(new Named()), Is.EqualTo("'O''Brien'"));
		Assert.That(Tools.Object.ToSQLString(new Version(1, 2, 3)), Is.EqualTo("'1.2.3'"));
		Assert.That(Tools.Object.ToSQLString(new Uri("https://sphere10.com/a")), Is.EqualTo("'https://sphere10.com/a'"));
	}

	/// <summary>The literals that do not depend on the culture stay as they were.</summary>
	[Test]
	public void TheOtherLiteralsStayAsTheyWere() {
		Assert.That(Tools.Object.ToSQLString(null), Is.EqualTo("NULL"));
		Assert.That(Tools.Object.ToSQLString(DBNull.Value), Is.EqualTo("NULL"));
		Assert.That(Tools.Object.ToSQLString(true), Is.EqualTo("1"));
		Assert.That(Tools.Object.ToSQLString(false), Is.EqualTo("0"));
		Assert.That(Tools.Object.ToSQLString(new Guid("0a1b2c3d-4e5f-6071-8293-a4b5c6d7e8f9")), Is.EqualTo("'0A1B2C3D-4E5F-6071-8293-A4B5C6D7E8F9'"));
		Assert.That(Tools.Object.ToSQLString(new byte[] { 1, 2, 255 }), Is.EqualTo($"'{new byte[] { 1, 2, 255 }.ToHexString()}'"));
		Assert.That(Tools.Object.ToSQLString((byte)200), Is.EqualTo("200"));
		Assert.That(Tools.Object.ToSQLString(42), Is.EqualTo("42"));
	}

	/// <summary>A row's value read as another type converts the same under every culture.</summary>
	[TestCaseSource(nameof(Cultures))]
	public void ARowValueReadAsAnotherTypeConvertsTheSameUnderEveryCulture(string culture) => UnderCulture(culture, () => {
		var table = new DataTable();
		table.Columns.Add("Price", typeof(double));
		table.Columns.Add("Balance", typeof(long));
		table.Columns.Add("When", typeof(DateTime));
		table.Columns.Add("Text", typeof(string));
		table.Columns.Add("Missing", typeof(double));
		var row = table.Rows.Add(19.95d, -5L, new DateTime(2026, 12, 24, 13, 45, 30, 123), "-0.75", DBNull.Value);

		Assert.That(row.Get<decimal>("Price"), Is.EqualTo(19.95m));
		Assert.That(row.Get<string>("Price"), Is.EqualTo("19.95"));
		Assert.That(row.Get<int>("Balance"), Is.EqualTo(-5));
		Assert.That(row.Get<decimal?>("Balance"), Is.EqualTo(-5m));
		Assert.That(row.Get<string>("When"), Is.EqualTo("2026-12-24 13:45:30.123"));
		Assert.That(row.Get<double>("Text"), Is.EqualTo(-0.75d));
		Assert.That(row.Get<decimal?>("Missing"), Is.Null);
		Assert.That(row.Get<double>("Price"), Is.EqualTo(19.95d), "A value of the column's own type is not converted.");
	});

	/// <summary>Text read from a row as another type is taken as it is stored, quotes included.</summary>
	[Test]
	public void TextOfARowIsReadAsItIsStored() {
		var table = new DataTable();
		table.Columns.Add("Text", typeof(string));
		table.Columns.Add("Letter", typeof(char));
		var row = table.Rows.Add("42", '\'');

		Assert.That(row.Get<int>("Text"), Is.EqualTo(42));
		Assert.That(row.Get<string>("Letter"), Is.EqualTo("'"));
	}

	private static IEnumerable<ISQLBuilder> Builders() {
		yield return new SqliteSQLBuilder();
		yield return new MSSQLBuilder();
		yield return new MySQLBuilder();
		yield return new PostgreSQLBuilder();
		yield return new OracleSQLBuilder();
		yield return new FirebirdSQLBuilder();
	}

	private static string Literal(ISQLBuilder builder, object value) {
		builder.Clear();
		return builder.Literal(value).ToString();
	}

	private static void UnderCulture(string culture, Action test) {
		var previous = CultureInfo.CurrentCulture;
		CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
		try {
			test();
		} finally {
			CultureInfo.CurrentCulture = previous;
		}
	}
}
