// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Xml.Serialization;
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// The elements that <see cref="VisualMarkup"/> reads and writes. Each element is the model class of the same name, or of the name its
/// <see cref="XmlRootAttribute"/> gives, as <see cref="EmbeddedForm"/> is <c>Form</c>. Where the model holds a list of an abstract type (a
/// container's blocks, a text's inline elements, a record's values), the list takes every class of this vocabulary that the type admits.
/// </summary>
/// <remarks>
/// A vocabulary builds one <see cref="XmlSerializer"/> per page kind on first use and keeps it, because each serializer built with attribute
/// overrides compiles code that is never unloaded. Use <see cref="Full"/> and <see cref="Safe"/>, or keep any other vocabulary for the life of
/// the process.
/// </remarks>
public sealed class VisualMarkupVocabulary {
	private static readonly Type[] PageTypes = [typeof(Page), typeof(SectionedPage), typeof(ArticlesPage), typeof(LibraryPage), typeof(GalleryPage)];

	private static readonly Type[] BlockTypes = [
		typeof(Paragraph), typeof(Heading), typeof(TypedText), typeof(Quote), typeof(Callout), typeof(ToDo), typeof(Toggle), typeof(BulletedList),
		typeof(NumberedList), typeof(Columns), typeof(Column), typeof(Group), typeof(Tabs), typeof(Tab), typeof(Carousel), typeof(Divider), typeof(Image),
		typeof(Video), typeof(Audio), typeof(Pdf), typeof(File), typeof(Embed), typeof(CodeBlock), typeof(EquationBlock), typeof(Bookmark),
		typeof(ReferenceBlock), typeof(Breadcrumb), typeof(TableOfContents), typeof(Table), typeof(Html), typeof(Template), typeof(Unsupported),
		typeof(Database), typeof(LibraryNavigation)
	];

	private static readonly Type[] InlineTypes = [
		typeof(Bold), typeof(Italic), typeof(Underline), typeof(Strikethrough), typeof(Code), typeof(Highlight), typeof(Link), typeof(Reference),
		typeof(Person), typeof(Date), typeof(Badge), typeof(Equation), typeof(Break)
	];

	private static readonly Type[] ValueTypes = [
		typeof(EmptyValue), typeof(TextValue), typeof(NumberValue), typeof(BooleanValue), typeof(DateValue), typeof(PeopleValue), typeof(FilesValue),
		typeof(ChoiceValue), typeof(ReferenceValue), typeof(LinkValue), typeof(CompoundValue), typeof(ComputedValue), typeof(PlaceValue),
		typeof(UnsupportedValue)
	];

	private static readonly Type[] LibraryTypes = [typeof(Entry), typeof(Book), typeof(Topic)];

	// A form in a page is one block, whose element the form model reads and writes itself.
	private static readonly Type[] FormTypes = [typeof(EmbeddedForm)];

	/// <summary>The elements that stand only inside a <c>&lt;Form&gt;</c>: its fields, its repeaters, its captcha and the old shapes of its text and links.</summary>
	internal static IReadOnlySet<string> FormOnlyElements => FormMarkup.FormOnlyElements;

	private readonly Dictionary<string, Type> _types;
	private readonly Dictionary<string, Type> _elementTypes = new(StringComparer.Ordinal);
	private readonly Dictionary<Type, Lazy<XmlSerializer>> _serializers;
	private readonly XmlAttributeOverrides _overrides;

	/// <summary>Creates a vocabulary of the given classes.</summary>
	/// <param name="types">The classes, each of which becomes the element of its name (<see cref="ElementNameOf"/>). Two classes may not share a name.</param>
	/// <param name="isSafe">Whether markup read with the vocabulary is held to the rules for markup that strangers write.</param>
	public VisualMarkupVocabulary(IEnumerable<Type> types, bool isSafe) {
		ArgumentNullException.ThrowIfNull(types);
		_types = new Dictionary<string, Type>(StringComparer.Ordinal);
		foreach (var type in types) {
			if (type.IsAbstract || !type.IsPublic)
				throw new ArgumentException($"{type.Name} is not a public concrete class.", nameof(types));
			if (!_types.TryAdd(ElementNameOf(type), type) && _types[ElementNameOf(type)] != type)
				throw new ArgumentException($"Two classes are named {ElementNameOf(type)}.", nameof(types));
		}
		IsSafe = isSafe;
		_overrides = BuildOverrides();
		_serializers = _types.Values
			.Where(type => typeof(PageBase).IsAssignableFrom(type))
			.ToDictionary(type => type, type => new Lazy<XmlSerializer>(() => new XmlSerializer(type, _overrides)));
		if (!_serializers.ContainsKey(typeof(Page)))
			throw new ArgumentException("A vocabulary needs the Page class, which holds content written with no root.", nameof(types));
	}

	/// <summary>Every element. For pages that a product builds itself.</summary>
	public static VisualMarkupVocabulary Full { get; } = new(PageTypes.Concat(BlockTypes).Concat(InlineTypes).Concat(ValueTypes).Concat(LibraryTypes).Concat(FormTypes), false);

	/// <summary>
	/// The elements that markup strangers write may use, such as a form, its success message and its emails. It leaves out <see cref="Html"/>,
	/// <see cref="Template"/>, <see cref="Database"/> and <see cref="Embed"/>, refuses an embedded <see cref="ReferenceBlock"/>, and lets links
	/// go only to http, https, mailto or an anchor of the page.
	/// </summary>
	public static VisualMarkupVocabulary Safe { get; } = new(
		Full.Types.Except([typeof(Html), typeof(Template), typeof(Database), typeof(Embed)]),
		true
	);

	/// <summary>Whether markup read with the vocabulary is held to the rules for markup that strangers write.</summary>
	public bool IsSafe { get; }

	/// <summary>The classes of the vocabulary.</summary>
	public IEnumerable<Type> Types => _types.Values;

	/// <summary>
	/// The name of a class's element: the element name its <see cref="XmlRootAttribute"/> gives, or else the class's own name. A class names
	/// its element only where the owner chose a name that differs from the class, as <see cref="EmbeddedForm"/> is <c>Form</c>.
	/// </summary>
	/// <param name="type">The class.</param>
	public static string ElementNameOf(Type type) {
		ArgumentNullException.ThrowIfNull(type);
		var root = type.GetCustomAttribute<XmlRootAttribute>(false)?.ElementName;
		return string.IsNullOrEmpty(root) ? type.Name : root;
	}

	/// <summary>Whether an element of this name is a page, which may be the root of markup.</summary>
	/// <param name="name">The element's name.</param>
	public bool IsPage(string name) => _types.TryGetValue(name ?? string.Empty, out var type) && _serializers.ContainsKey(type);

	/// <summary>Finds the class of an element.</summary>
	/// <param name="name">The element's name.</param>
	/// <param name="type">The class, or null.</param>
	public bool TryGetType(string name, out Type type) => _types.TryGetValue(name ?? string.Empty, out type);

	/// <summary>
	/// Finds the class of any element the vocabulary writes: its classes, and the elements named after a property, such as a caption. Null when
	/// the name is unknown or names two classes.
	/// </summary>
	/// <param name="name">The element's name.</param>
	internal Type FindElementType(string name) => _elementTypes.GetValueOrDefault(name ?? string.Empty);

	/// <summary>Returns the serializer of a page kind.</summary>
	/// <param name="pageType">The page kind, which must be in the vocabulary.</param>
	internal XmlSerializer GetSerializer(Type pageType) => _serializers[pageType].Value;

	private XmlAttributeOverrides BuildOverrides() {
		var overrides = new XmlAttributeOverrides();
		var visited = new HashSet<Type>();
		var pending = new Queue<Type>(_types.Values);
		foreach (var (name, type) in _types)
			NameElement(name, type);
		while (pending.TryDequeue(out var type)) {
			// Each class and its bases describe their own members, as the serializer reads them.
			for (var current = type; current != null && current != typeof(object) && IsModelType(current); current = current.BaseType) {
				if (!visited.Add(current))
					break;
				foreach (var property in current.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)) {
					if (property.SetMethod is not { IsPublic: true } || property.IsDefined(typeof(XmlIgnoreAttribute)) || property.IsDefined(typeof(XmlAttributeAttribute)))
						continue;
					var itemType = property.PropertyType.IsArray ? property.PropertyType.GetElementType() : property.PropertyType;
					if ((itemType == typeof(object) || itemType!.IsAbstract && IsModelType(itemType)) && NamesOwnElements(property)) {
						// A list that names its own elements keeps them, such as the rules of a field.
						foreach (var (name, declared) in DeclaredElements(property)) {
							pending.Enqueue(declared);
							NameElement(name, declared);
						}
					} else if (itemType == typeof(object) || itemType.IsAbstract && IsModelType(itemType))
						overrides.Add(current, property.Name, DescribeChoice(property, itemType));
					else if (IsModelType(itemType) && !itemType.IsEnum) {
						pending.Enqueue(itemType);
						var elementName = property.GetCustomAttribute<XmlElementAttribute>()?.ElementName;
						NameElement(!string.IsNullOrEmpty(elementName) ? elementName : property.PropertyType.IsArray ? ElementNameOf(itemType) : property.Name, itemType);
						var itemName = property.GetCustomAttribute<XmlArrayItemAttribute>()?.ElementName;
						if (!string.IsNullOrEmpty(itemName))
							NameElement(itemName, itemType);
					}
				}
			}
		}
		return overrides;
	}

	private void NameElement(string name, Type type) {
		// A name that two classes share says nothing about either.
		if (!_elementTypes.TryAdd(name, type) && _elementTypes[name] != type)
			_elementTypes[name] = null;
	}

	private XmlAttributes DescribeChoice(PropertyInfo property, Type itemType) {
		// Text holds strings and the inline elements; any other list holds the classes its type admits.
		var choices = itemType == typeof(object)
			? _types.Values.Where(typeof(Inline).IsAssignableFrom).ToArray()
			: _types.Values.Where(itemType.IsAssignableFrom).ToArray();
		var attributes = new XmlAttributes();
		var wrapper = property.GetCustomAttribute<XmlArrayAttribute>();
		if (wrapper != null) {
			attributes.XmlArray = new XmlArrayAttribute(wrapper.ElementName);
			foreach (var choice in choices.OrderBy(ElementNameOf, StringComparer.Ordinal))
				attributes.XmlArrayItems.Add(new XmlArrayItemAttribute(ElementNameOf(choice), choice));
			return attributes;
		}
		if (itemType == typeof(object))
			attributes.XmlText = new XmlTextAttribute(typeof(string));
		foreach (var choice in choices.OrderBy(ElementNameOf, StringComparer.Ordinal))
			attributes.XmlElements.Add(new XmlElementAttribute(ElementNameOf(choice), choice));
		return attributes;
	}

	private static bool NamesOwnElements(PropertyInfo property)
		=> property.GetCustomAttributes<XmlElementAttribute>().Any(element => element.Type != null) || property.GetCustomAttributes<XmlArrayItemAttribute>().Any(item => item.Type != null);

	private static IEnumerable<(string Name, Type Type)> DeclaredElements(PropertyInfo property)
		=> property.GetCustomAttributes<XmlElementAttribute>().Where(element => element.Type != null).Select(element => (element.ElementName, element.Type))
			.Concat(property.GetCustomAttributes<XmlArrayItemAttribute>().Where(item => item.Type != null).Select(item => (item.ElementName, item.Type)));

	// The model is the renderer's namespace and its forms.
	internal static bool IsModelType(Type type)
		=> type.Assembly == typeof(Node).Assembly && (type.Namespace == typeof(Node).Namespace || type.Namespace == typeof(EmbeddedForm).Namespace);
}
