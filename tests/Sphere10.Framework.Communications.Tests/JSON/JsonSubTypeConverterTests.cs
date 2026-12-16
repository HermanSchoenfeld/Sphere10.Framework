// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Tests;

/// <summary>
/// <see cref="JsonSubTypeConverter"/> reads a JSON object as the subtype its discriminator names, follows a subtype's own
/// discriminator, falls back for values it does not know and leaves writing to the serializer, unless its declaration asks it to
/// write the discriminator for subtypes that have no member for it.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class JsonSubTypeConverterTests {

	/// <summary>The discriminator's text selects the declared subtype, wherever the member stands in the object.</summary>
	[TestCase("""{"type":"circle","radius":2}""", typeof(Circle))]
	[TestCase("""{"radius":2,"type":"circle"}""", typeof(Circle))]
	[TestCase("""{"type":"square","side":3}""", typeof(Square))]
	[TestCase("""{"TYPE":"square","side":3}""", typeof(Square))]
	public void DiscriminatorSelectsTheSubType(string json, Type expected)
		=> Assert.That(JsonConvert.DeserializeObject<Shape>(json), Is.TypeOf(expected));

	/// <summary>The members of the selected subtype are read, including those the base type declares.</summary>
	[Test]
	public void SubTypeMembersAreRead() {
		// Read a circle through its base type.
		var shape = JsonConvert.DeserializeObject<Shape>("""{"type":"circle","name":"dot","radius":2.5}""");

		// Both the base member and the subtype member arrived.
		Assert.That(shape.Name, Is.EqualTo("dot"));
		Assert.That(((Circle)shape).Radius, Is.EqualTo(2.5));
	}

	/// <summary>A value no declaration lists, a null and a missing discriminator all read as the fallback subtype.</summary>
	[TestCase("""{"type":"hexagon","name":"new"}""")]
	[TestCase("""{"type":null,"name":"new"}""")]
	[TestCase("""{"name":"new"}""")]
	public void UnlistedDiscriminatorReadsTheFallback(string json) {
		// Read an object the declarations do not know.
		var shape = JsonConvert.DeserializeObject<Shape>(json);

		// It is the fallback, with its members read.
		Assert.That(shape, Is.TypeOf<UnknownShape>());
		Assert.That(shape.Name, Is.EqualTo("new"));
	}

	/// <summary>A failure says what was written, what may be written, and where it stands, also inside another object.</summary>
	[TestCase("[\n {\"kind\":\"Fish\"}]", "The kind 'Fish' names no Animal. It must be one of ", 2)]
	[TestCase("[\n\n {\"name\":\"x\"}]", "An object has no 'kind', so no Animal can be read from it. It must be one of ", 3)]
	public void UnlistedDiscriminatorIsNamedAtItsPlace(string json, string message, int line) {
		// Read a list whose only object selects no subtype.
		var error = Assert.Throws<JsonSerializationException>(() => JsonConvert.DeserializeObject<Animal[]>(json));

		// The message is one its author can act on, and the exception carries the line.
		Assert.That(error.Message, Does.StartWith(message));
		Assert.That(error.LineNumber, Is.EqualTo(line));
	}

	/// <summary>Without a fallback, an unlisted value fails with the type that could not be created.</summary>
	[Test]
	public void UnlistedDiscriminatorWithoutFallbackFails()
		=> Assert.That(
			() => JsonConvert.DeserializeObject<Animal>("""{"kind":"Fish"}"""),
			Throws.TypeOf<JsonSerializationException>().With.Message.Contains(nameof(Animal))
		);

	/// <summary>A subtype that carries the converter itself is resolved further by its own discriminator.</summary>
	[TestCase("""{"object":"shape","type":"circle","radius":1}""", typeof(Circle))]
	[TestCase("""{"object":"shape","type":"hexagon"}""", typeof(UnknownShape))]
	[TestCase("""{"object":"label","text":"hello"}""", typeof(Label))]
	public void NestedDiscriminatorIsFollowed(string json, Type expected)
		=> Assert.That(JsonConvert.DeserializeObject<IDrawing>(json), Is.TypeOf(expected));

	/// <summary>An enumeration value selects a subtype by its name, as a string enumeration member writes it.</summary>
	[TestCase("""{"kind":"Dog","barks":true}""", typeof(Dog))]
	[TestCase("""{"kind":"Cat"}""", typeof(Cat))]
	[TestCase("""{"kind":1}""", typeof(Cat))]
	public void EnumerationDiscriminatorSelectsTheSubType(string json, Type expected)
		=> Assert.That(JsonConvert.DeserializeObject<Animal>(json), Is.TypeOf(expected));

	/// <summary>A subtype that is asked for directly inherits the converter and is read as itself.</summary>
	[Test]
	public void SubTypeAskedForDirectlyIsReadAsItself() {
		// Ask for the subtype, with a discriminator that names its sibling.
		var circle = JsonConvert.DeserializeObject<Circle>("""{"type":"square","radius":4}""");

		// The requested type wins, because a subtype declares no subtypes of its own.
		Assert.That(circle, Is.TypeOf<Circle>());
		Assert.That(circle.Radius, Is.EqualTo(4));
	}

	/// <summary>Members typed as the base are resolved inside arrays and inside other subtypes, and a null stays a null.</summary>
	[Test]
	public void BaseTypedMembersAreResolvedAtAnyDepth() {
		// Read a group that holds a null, a circle and another group.
		var json = """{"type":"group","items":[null,{"type":"circle","radius":1},{"type":"group","items":[{"type":"square","side":2}]}]}""";
		var group = (Group)JsonConvert.DeserializeObject<Shape>(json);

		// Every level resolved its own subtype.
		Assert.That(group.Items, Has.Length.EqualTo(3));
		Assert.That(group.Items[0], Is.Null);
		Assert.That(group.Items[1], Is.TypeOf<Circle>());
		Assert.That(((Group)group.Items[2]).Items[0], Is.TypeOf<Square>());
	}

	/// <summary>Writing is the serializer's, so an object written through its base type reads back as the same subtype.</summary>
	[Test]
	public void WrittenObjectReadsBackAsTheSameSubType() {
		// Write a square through its base type.
		Shape square = new Square { Name = "tile", Side = 3 };
		var json = JsonConvert.SerializeObject(square);

		// The discriminator member was written, and the text reads back as a square.
		Assert.That(json, Is.EqualTo("""{"type":"square","side":3.0,"name":"tile"}"""));
		Assert.That(JsonConvert.DeserializeObject<Shape>(json), Is.TypeOf<Square>().With.Property(nameof(Square.Side)).EqualTo(3));
	}

	/// <summary>The serializer's settings reach the members of the subtype.</summary>
	[Test]
	public void SerializerSettingsReachTheSubType() {
		// A missing member is an error under these settings.
		var settings = new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error };

		// The subtype's read reports the member the type does not have.
		Assert.That(
			() => JsonConvert.DeserializeObject<Shape>("""{"type":"circle","sides":0}""", settings),
			Throws.TypeOf<JsonSerializationException>().With.Message.Contains("sides")
		);
	}

	/// <summary>Text that looks like a date reaches a string member as it is written, and a date member is still read as a date.</summary>
	[TestCase("2026-11-24T16:05:07.0000000+10:00")]
	[TestCase("2026-11-24T06:05:07Z")]
	[TestCase("2026-11-24")]
	public void TextThatLooksLikeADateStaysText(string text) {
		// Read a note whose text and time hold the same characters, inside a group and on its own.
		var json = $$"""{"type":"group","items":[{"type":"note","name":"{{text}}","at":"{{text}}"}]}""";
		var note = (Note)((Group)JsonConvert.DeserializeObject<Shape>(json)).Items[0];

		// The text is untouched, and the time is what the serializer reads from that text on its own.
		Assert.That(note.Name, Is.EqualTo(text));
		Assert.That(note.At, Is.EqualTo(JsonConvert.DeserializeObject<DateTimeOffset>($"\"{text}\"")));
	}

	/// <summary>A declaration that asks the converter to write gets the declared discriminator first, at every depth.</summary>
	[Test]
	public void WritingConverterWritesTheDeclaredDiscriminator() {
		// Write a fleet that holds a car, a null and a car whose members are all left out.
		Vehicle fleet = new Fleet { Name = "north", Items = [new Car { Name = "ute", Wheels = 4 }, null, new Car()] };
		var json = JsonConvert.SerializeObject(fleet);

		// Each object starts with its discriminator, and the members keep the serializer's order and their own null and default handling.
		Assert.That(json, Is.EqualTo("""{"kind":"fleet","items":[{"kind":"car","wheels":4,"name":"ute"},null,{"kind":"car"}],"name":"north"}"""));
	}

	/// <summary>What a writing converter wrote reads back as the same subtypes with the same members.</summary>
	[Test]
	public void WritingConverterRoundTrips() {
		// Write a fleet and read it back through the base type.
		Vehicle fleet = new Fleet { Items = [new Car { Name = "ute", Wheels = 6, Colour = Paint.Red }] };
		var read = (Fleet)JsonConvert.DeserializeObject<Vehicle>(JsonConvert.SerializeObject(fleet));

		// The car arrived with its members, including the one its own converter wrote by name.
		Assert.That(read.Items, Has.Length.EqualTo(1));
		Assert.That(read.Items[0], Is.TypeOf<Car>().With.Property(nameof(Car.Wheels)).EqualTo(6));
		Assert.That(((Car)read.Items[0]).Colour, Is.EqualTo(Paint.Red));
		Assert.That(JsonConvert.SerializeObject(fleet), Does.Contain("\"colour\":\"Red\""));
	}

	/// <summary>A member left out by a <c>Specified</c> member or by <c>ShouldSerialize</c> is left out by the converter as well.</summary>
	[Test]
	public void WritingConverterHonoursSpecifiedAndShouldSerialize() {
		// A car whose seat count was never set and whose note declines to be written.
		var unset = JsonConvert.SerializeObject((Vehicle)new Car { Note = "skip" });
		var set = JsonConvert.SerializeObject((Vehicle)new Car { Seats = 0, SeatsSpecified = true, Note = "keep" });

		// Only the second car writes the two members.
		Assert.That(unset, Is.EqualTo("""{"kind":"car"}"""));
		Assert.That(set, Is.EqualTo("""{"kind":"car","seats":0,"note":"keep"}"""));
	}

	/// <summary>A subtype that no declaration lists cannot be written, because it could not be read back.</summary>
	[Test]
	public void WritingConverterRejectsAnUnlistedSubType()
		=> Assert.That(
			() => JsonConvert.SerializeObject((Vehicle)new Boat()),
			Throws.TypeOf<JsonSerializationException>().With.Message.Contains(nameof(Boat))
		);

	#region Inner Types

	/// <summary>A vehicle, whose subtypes have no member for the discriminator, so the converter writes it.</summary>
	[JsonConverter(typeof(JsonSubTypeConverter), "kind", true)]
	[JsonSubType(typeof(Car), "car")]
	[JsonSubType(typeof(Fleet), "fleet")]
	public abstract class Vehicle {

		/// <summary>A member of the base type, left out when null.</summary>
		[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
		public string Name { get; set; }
	}

	/// <summary>The colours a car is painted in.</summary>
	public enum Paint {
		None,
		Red
	}

	/// <summary>A vehicle subtype whose members each leave themselves out in a different way.</summary>
	public class Car : Vehicle {

		/// <summary>The number of wheels, left out when zero.</summary>
		[JsonProperty("wheels", DefaultValueHandling = DefaultValueHandling.Ignore)]
		public int Wheels { get; set; }

		/// <summary>The colour, written by name through the member's own converter and left out when none.</summary>
		[JsonProperty("colour", DefaultValueHandling = DefaultValueHandling.Ignore)]
		[JsonConverter(typeof(StringEnumConverter))]
		public Paint Colour { get; set; }

		/// <summary>The number of seats, written only when <see cref="SeatsSpecified"/> says it was set.</summary>
		[JsonProperty("seats")]
		public int Seats { get; set; }

		/// <summary>Whether <see cref="Seats"/> was set.</summary>
		[JsonIgnore]
		public bool SeatsSpecified { get; set; }

		/// <summary>A note, written only when <see cref="ShouldSerializeNote"/> allows it.</summary>
		[JsonProperty("note", NullValueHandling = NullValueHandling.Ignore)]
		public string Note { get; set; }

		/// <summary>Whether the note is written, which the serializer asks by this method's name.</summary>
		public bool ShouldSerializeNote() => Note != "skip";
	}

	/// <summary>A vehicle subtype that holds members typed as the base.</summary>
	public class Fleet : Vehicle {

		/// <summary>The vehicles in the fleet.</summary>
		[JsonProperty("items")]
		public Vehicle[] Items { get; set; }
	}

	/// <summary>A vehicle subtype that no declaration lists.</summary>
	public class Boat : Vehicle {
	}

	/// <summary>A drawing element, resolved by its <c>object</c> member.</summary>
	[JsonConverter(typeof(JsonSubTypeConverter), "object")]
	[JsonSubType(typeof(Shape), "shape")]
	[JsonSubType(typeof(Label), "label")]
	public interface IDrawing {
	}

	/// <summary>A shape, resolved by its <c>type</c> member.</summary>
	[JsonConverter(typeof(JsonSubTypeConverter), "type")]
	[JsonSubType(typeof(Circle), "circle")]
	[JsonSubType(typeof(Square), "square")]
	[JsonSubType(typeof(Group), "group")]
	[JsonSubType(typeof(Note), "note")]
	[JsonFallbackSubType(typeof(UnknownShape))]
	public abstract class Shape : IDrawing {

		/// <summary>The discriminator, written for every subtype.</summary>
		[JsonProperty("type", Order = -2)]
		public abstract string Type { get; }

		/// <summary>A member of the base type.</summary>
		[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
		public string Name { get; set; }
	}

	/// <summary>A subtype with a member of its own.</summary>
	public class Circle : Shape {

		/// <inheritdoc />
		public override string Type => "circle";

		/// <summary>The circle's radius.</summary>
		[JsonProperty("radius")]
		public double Radius { get; set; }
	}

	/// <summary>A second subtype.</summary>
	public class Square : Shape {

		/// <inheritdoc />
		public override string Type => "square";

		/// <summary>The length of a side.</summary>
		[JsonProperty("side", Order = -1)]
		public double Side { get; set; }
	}

	/// <summary>A subtype that holds members typed as the base.</summary>
	public class Group : Shape {

		/// <inheritdoc />
		public override string Type => "group";

		/// <summary>The shapes in the group.</summary>
		[JsonProperty("items")]
		public Shape[] Items { get; set; }
	}

	/// <summary>A subtype with a time beside the text of its base.</summary>
	public class Note : Shape {

		/// <inheritdoc />
		public override string Type => "note";

		/// <summary>The time the note names.</summary>
		[JsonProperty("at")]
		public DateTimeOffset At { get; set; }
	}

	/// <summary>The subtype read for a discriminator no declaration lists.</summary>
	public class UnknownShape : Shape {

		/// <inheritdoc />
		public override string Type => "unknown";
	}

	/// <summary>A drawing element that is not a shape.</summary>
	public class Label : IDrawing {

		/// <summary>The label's text.</summary>
		[JsonProperty("text")]
		public string Text { get; set; }
	}

	/// <summary>The kinds of animal, used as an enumeration discriminator.</summary>
	public enum AnimalKind {
		Dog,
		Cat,
		Fish
	}

	/// <summary>An animal, resolved by an enumeration member and without a fallback.</summary>
	[JsonConverter(typeof(JsonSubTypeConverter), "kind")]
	[JsonSubType(typeof(Dog), AnimalKind.Dog)]
	[JsonSubType(typeof(Cat), AnimalKind.Cat)]
	public abstract class Animal {

		/// <summary>The discriminator, written by name.</summary>
		[JsonProperty("kind")]
		[JsonConverter(typeof(StringEnumConverter))]
		public abstract AnimalKind Kind { get; }
	}

	/// <summary>An animal subtype with a member of its own.</summary>
	public class Dog : Animal {

		/// <inheritdoc />
		public override AnimalKind Kind => AnimalKind.Dog;

		/// <summary>Whether the dog barks.</summary>
		[JsonProperty("barks")]
		public bool Barks { get; set; }
	}

	/// <summary>A second animal subtype.</summary>
	public class Cat : Animal {

		/// <inheritdoc />
		public override AnimalKind Kind => AnimalKind.Cat;
	}

	#endregion
}
