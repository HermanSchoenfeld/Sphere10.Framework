// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using Newtonsoft.Json;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// <see cref="DateCustomConverter"/> writes a <see cref="Date"/> as Notion expects it, as plain dates or as UTC times with only the
/// members that have a value, and reads Notion's dates back with the time flag set when either end carries a time. The cases follow
/// the date converter tests of the Notion SDK for .NET.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class DateCustomConverterTests {

	/// <summary>The converter writes a missing date as the JSON null.</summary>
	[Test]
	public void MissingDateIsWrittenAsNull() {
		// Write no date through the converter itself.
		using var text = new StringWriter();
		using var writer = new JsonTextWriter(text);
		new DateCustomConverter().WriteJson(writer, (Date)null, new JsonSerializer());
		writer.Flush();

		// The output is the JSON null.
		Assert.That(text.ToString(), Is.EqualTo("null"));
	}

	/// <summary>A date with only a start and no time is written as that day alone.</summary>
	[Test]
	public void StartWithoutTimeIsWrittenAsADay() {
		// A start at midnight UTC, without its time.
		var date = new Date { Start = new DateTimeOffset(2023, 5, 15, 0, 0, 0, TimeSpan.Zero), IncludeTime = false };
		var json = JsonConvert.SerializeObject(date);

		// Only the day of the start is written.
		Assert.That(json, Does.Contain("\"start\":\"2023-05-15\""));
		Assert.That(json, Does.Not.Contain("\"end\":"));
		Assert.That(json, Does.Not.Contain("\"time_zone\":"));
	}

	/// <summary>A range without time is written as its two days.</summary>
	[Test]
	public void RangeWithoutTimeIsWrittenAsTwoDays() {
		// A start and an end at midnight UTC, without their times.
		var date = new Date {
			Start = new DateTimeOffset(2023, 5, 15, 0, 0, 0, TimeSpan.Zero),
			End = new DateTimeOffset(2023, 5, 20, 0, 0, 0, TimeSpan.Zero),
			IncludeTime = false
		};
		var json = JsonConvert.SerializeObject(date);

		// Both days are written and no time zone.
		Assert.That(json, Does.Contain("\"start\":\"2023-05-15\""));
		Assert.That(json, Does.Contain("\"end\":\"2023-05-20\""));
		Assert.That(json, Does.Not.Contain("\"time_zone\":"));
	}

	/// <summary>A date with its time is written to the second in UTC.</summary>
	[Test]
	public void StartWithTimeIsWrittenToTheSecond() {
		// A start in the afternoon, with its time.
		var date = new Date { Start = new DateTimeOffset(2023, 5, 15, 14, 30, 45, TimeSpan.Zero), IncludeTime = true };
		var json = JsonConvert.SerializeObject(date);

		// The time is written with the UTC mark.
		Assert.That(json, Does.Contain("\"start\":\"2023-05-15T14:30:45Z\""));
	}

	/// <summary>A time zone that was given is written beside the start.</summary>
	[Test]
	public void TimeZoneIsWrittenWhenGiven() {
		// A start with its time and a named time zone.
		var date = new Date { Start = new DateTimeOffset(2023, 5, 15, 14, 30, 45, TimeSpan.Zero), TimeZone = "Europe/London", IncludeTime = true };
		var json = JsonConvert.SerializeObject(date);

		// Both the start and the time zone are written.
		Assert.That(json, Does.Contain("\"start\":\"2023-05-15T14:30:45Z\""));
		Assert.That(json, Does.Contain("\"time_zone\":\"Europe/London\""));
	}

	/// <summary>The JSON null is read as no date.</summary>
	[Test]
	public void NullIsReadAsNoDate() {
		// Read the JSON null.
		var date = JsonConvert.DeserializeObject<Date>("null");

		// There is no date.
		Assert.That(date, Is.Null);
	}

	/// <summary>A day alone is read as midnight UTC of that day, without a time.</summary>
	[Test]
	public void DayIsReadAsMidnightUtcWithoutTime() {
		// Read a start that is only a day.
		var date = JsonConvert.DeserializeObject<Date>("""{"start":"2023-05-15"}""");

		// The start is that day, and nothing else has a value.
		Assert.That(date.Start, Is.EqualTo(new DateTimeOffset(2023, 5, 15, 0, 0, 0, TimeSpan.Zero)));
		Assert.That(date.End, Is.Null);
		Assert.That(date.TimeZone, Is.Null);
		Assert.That(date.IncludeTime, Is.False);
	}

	/// <summary>A start with a time is read as UTC and sets the time flag.</summary>
	[Test]
	public void StartWithTimeSetsTheTimeFlag() {
		// Read a start with a time and no offset.
		var date = JsonConvert.DeserializeObject<Date>("""{"start":"2023-05-15T14:30:45"}""");

		// The time was read as UTC and the flag is set.
		Assert.That(date.Start, Is.EqualTo(new DateTimeOffset(2023, 5, 15, 14, 30, 45, TimeSpan.Zero)));
		Assert.That(date.IncludeTime, Is.True);
	}

	/// <summary>A range with times and a time zone is read completely.</summary>
	[Test]
	public void RangeWithTimeZoneIsReadCompletely() {
		// Read a start, an end and a time zone.
		var date = JsonConvert.DeserializeObject<Date>("""{"start":"2023-05-15T14:30:45","end":"2023-05-20T16:45:00","time_zone":"America/New_York"}""");

		// All three were read and the flag is set.
		Assert.That(date.Start, Is.EqualTo(new DateTimeOffset(2023, 5, 15, 14, 30, 45, TimeSpan.Zero)));
		Assert.That(date.End, Is.EqualTo(new DateTimeOffset(2023, 5, 20, 16, 45, 0, TimeSpan.Zero)));
		Assert.That(date.TimeZone, Is.EqualTo("America/New_York"));
		Assert.That(date.IncludeTime, Is.True);
	}

	/// <summary>A date property value keeps its date when written and read back.</summary>
	[Test]
	public void DatePropertyValueSurvivesARoundTrip() {
		// A property value with a full date.
		var original = new DatePropertyValue {
			Date = new Date {
				Start = new DateTimeOffset(2023, 5, 15, 14, 30, 45, TimeSpan.Zero),
				End = new DateTimeOffset(2023, 5, 20, 16, 45, 0, TimeSpan.Zero),
				TimeZone = "Europe/Berlin",
				IncludeTime = true
			}
		};
		var copy = JsonConvert.DeserializeObject<DatePropertyValue>(JsonConvert.SerializeObject(original));

		// The copy is a date property with the same date.
		Assert.That(copy.Type, Is.EqualTo(PropertyValueType.Date));
		Assert.That(copy.Date.Start, Is.EqualTo(original.Date.Start));
		Assert.That(copy.Date.End, Is.EqualTo(original.Date.End));
		Assert.That(copy.Date.TimeZone, Is.EqualTo(original.Date.TimeZone));
		Assert.That(copy.Date.IncludeTime, Is.EqualTo(original.Date.IncludeTime));
	}

	/// <summary>A full date is the same after being written and read back.</summary>
	[Test]
	public void DateSurvivesARoundTrip() {
		// A range in UTC with a time zone.
		var original = new Date {
			Start = new DateTimeOffset(2023, 5, 15, 14, 30, 45, TimeSpan.Zero),
			End = new DateTimeOffset(2023, 5, 20, 16, 45, 0, TimeSpan.Zero),
			TimeZone = "Europe/Berlin",
			IncludeTime = true
		};
		var copy = JsonConvert.DeserializeObject<Date>(JsonConvert.SerializeObject(original));

		// Every member came back.
		Assert.That(copy.Start, Is.EqualTo(original.Start));
		Assert.That(copy.End, Is.EqualTo(original.End));
		Assert.That(copy.TimeZone, Is.EqualTo(original.TimeZone));
		Assert.That(copy.IncludeTime, Is.True);
	}

	/// <summary>Times with an offset are written as the UTC times they denote.</summary>
	[Test]
	public void OffsetTimesAreWrittenAsUtc() {
		// A start two hours ahead of UTC and an end five hours behind.
		var date = new Date {
			Start = new DateTimeOffset(2023, 5, 15, 14, 30, 45, TimeSpan.FromHours(2)),
			End = new DateTimeOffset(2023, 5, 20, 16, 45, 0, TimeSpan.FromHours(-5)),
			IncludeTime = true
		};
		var json = JsonConvert.SerializeObject(date);

		// 14:30:45 +02:00 is 12:30:45 UTC, and 16:45:00 -05:00 is 21:45:00 UTC.
		Assert.That(json, Does.Contain("\"start\":\"2023-05-15T12:30:45Z\""));
		Assert.That(json, Does.Contain("\"end\":\"2023-05-20T21:45:00Z\""));
	}

	/// <summary>Times that Notion marks as UTC are read as those UTC times.</summary>
	[Test]
	public void UtcTimesAreReadAsUtc() {
		// Read a range whose times carry the UTC mark.
		var date = JsonConvert.DeserializeObject<Date>("""{"start":"2023-05-15T12:30:45Z","end":"2023-05-20T21:45:00Z"}""");

		// Both times are unchanged and the flag is set.
		Assert.That(date.Start, Is.EqualTo(new DateTimeOffset(2023, 5, 15, 12, 30, 45, TimeSpan.Zero)));
		Assert.That(date.End, Is.EqualTo(new DateTimeOffset(2023, 5, 20, 21, 45, 0, TimeSpan.Zero)));
		Assert.That(date.IncludeTime, Is.True);
	}

	/// <summary>A time with an offset comes back from a round trip as the UTC time it denotes.</summary>
	[Test]
	public void OffsetTimeSurvivesARoundTripAsUtc() {
		// A start one hour ahead of UTC and an end in UTC.
		var original = new Date {
			Start = new DateTimeOffset(2024, 6, 26, 0, 0, 0, TimeSpan.FromHours(1)),
			End = new DateTimeOffset(2025, 12, 8, 0, 0, 0, TimeSpan.Zero),
			IncludeTime = true
		};
		var copy = JsonConvert.DeserializeObject<Date>(JsonConvert.SerializeObject(original));

		// Midnight +01:00 on 26 June is 23:00 UTC on 25 June.
		Assert.That(copy.Start, Is.EqualTo(new DateTimeOffset(2024, 6, 25, 23, 0, 0, TimeSpan.Zero)));
		Assert.That(copy.End, Is.EqualTo(new DateTimeOffset(2025, 12, 8, 0, 0, 0, TimeSpan.Zero)));
		Assert.That(copy.IncludeTime, Is.True);
	}

	/// <summary>Without the time flag a date is written as a day, whatever time and offset it has.</summary>
	[Test]
	public void WithoutTheTimeFlagOnlyTheDayIsWritten() {
		// A range with times and offsets, without the time flag.
		var date = new Date {
			Start = new DateTimeOffset(2023, 5, 15, 14, 30, 45, TimeSpan.FromHours(2)),
			End = new DateTimeOffset(2023, 5, 20, 16, 45, 0, TimeSpan.FromHours(-3)),
			IncludeTime = false
		};
		var json = JsonConvert.SerializeObject(date);

		// Both ends are written as days.
		Assert.That(json, Does.Contain("\"start\":\"2023-05-15\""));
		Assert.That(json, Does.Contain("\"end\":\"2023-05-20\""));
	}

	/// <summary>An empty start is read as no start.</summary>
	[Test]
	public void EmptyStartIsReadAsNoStart() {
		// Read an empty start beside an end that is a day.
		var date = JsonConvert.DeserializeObject<Date>("""{"start":"","end":"2023-05-20"}""");

		// There is no start, the end was read and no time was seen.
		Assert.That(date.Start, Is.Null);
		Assert.That(date.End, Is.EqualTo(new DateTimeOffset(2023, 5, 20, 0, 0, 0, TimeSpan.Zero)));
		Assert.That(date.IncludeTime, Is.False);
	}

	/// <summary>A time separated from its day by a space instead of a T still sets the time flag.</summary>
	[Test]
	public void SpaceSeparatedTimeSetsTheTimeFlag() {
		// Read a start whose time follows a space.
		var date = JsonConvert.DeserializeObject<Date>("""{"start":"2023-05-15 14:30:45"}""");

		// The time was read and the flag is set.
		Assert.That(date.Start, Is.EqualTo(new DateTimeOffset(2023, 5, 15, 14, 30, 45, TimeSpan.Zero)));
		Assert.That(date.IncludeTime, Is.True);
	}

	/// <summary>A date without an end is written without the end member.</summary>
	[Test]
	public void MissingEndIsLeftOut() {
		// A start with its time and no end.
		var date = new Date { Start = new DateTimeOffset(2023, 5, 15, 14, 30, 45, TimeSpan.Zero), End = null, IncludeTime = true };
		var json = JsonConvert.SerializeObject(date);

		// Only the start is written.
		Assert.That(json, Does.Contain("\"start\":\"2023-05-15T14:30:45Z\""));
		Assert.That(json, Does.Not.Contain("\"end\":"));
	}

	/// <summary>A date without a start is written without the start member.</summary>
	[Test]
	public void MissingStartIsLeftOut() {
		// An end with its time and no start.
		var date = new Date { Start = null, End = new DateTimeOffset(2023, 5, 20, 16, 45, 0, TimeSpan.Zero), IncludeTime = true };
		var json = JsonConvert.SerializeObject(date);

		// Only the end is written.
		Assert.That(json, Does.Not.Contain("\"start\":"));
		Assert.That(json, Does.Contain("\"end\":\"2023-05-20T16:45:00Z\""));
	}

	/// <summary>A time on the end alone sets the time flag.</summary>
	[Test]
	public void TimeOnTheEndAloneSetsTheTimeFlag() {
		// Read a start that is a day and an end with a time.
		var date = JsonConvert.DeserializeObject<Date>("""{"start":"2023-05-15","end":"2023-05-20T16:45:00"}""");

		// Both were read, and the end's time sets the flag.
		Assert.That(date.Start, Is.EqualTo(new DateTimeOffset(2023, 5, 15, 0, 0, 0, TimeSpan.Zero)));
		Assert.That(date.End, Is.EqualTo(new DateTimeOffset(2023, 5, 20, 16, 45, 0, TimeSpan.Zero)));
		Assert.That(date.IncludeTime, Is.True);
	}

	/// <summary>A time on the start alone sets the time flag.</summary>
	[Test]
	public void TimeOnTheStartAloneSetsTheTimeFlag() {
		// Read a start with a time and an end that is a day.
		var date = JsonConvert.DeserializeObject<Date>("""{"start":"2023-05-15T14:30:00","end":"2023-05-20"}""");

		// Both were read, and the start's time sets the flag.
		Assert.That(date.Start, Is.EqualTo(new DateTimeOffset(2023, 5, 15, 14, 30, 0, TimeSpan.Zero)));
		Assert.That(date.End, Is.EqualTo(new DateTimeOffset(2023, 5, 20, 0, 0, 0, TimeSpan.Zero)));
		Assert.That(date.IncludeTime, Is.True);
	}

	/// <summary>A range of two days clears the time flag.</summary>
	[Test]
	public void RangeOfDaysClearsTheTimeFlag() {
		// Read a start and an end that are both days.
		var date = JsonConvert.DeserializeObject<Date>("""{"start":"2023-05-15","end":"2023-05-20"}""");

		// Both were read, and without any time the flag is clear.
		Assert.That(date.Start, Is.EqualTo(new DateTimeOffset(2023, 5, 15, 0, 0, 0, TimeSpan.Zero)));
		Assert.That(date.End, Is.EqualTo(new DateTimeOffset(2023, 5, 20, 0, 0, 0, TimeSpan.Zero)));
		Assert.That(date.IncludeTime, Is.False);
	}
}
