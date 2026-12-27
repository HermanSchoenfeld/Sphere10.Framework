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

namespace Sphere10.Framework.Data.Forms;

/// <summary>
/// The elements of form markup. Each element is the model class of the name its <see cref="XmlRootAttribute"/> gives, or else of the class's own
/// name. Where the model holds a list of an abstract type (a container's blocks, a text's inline elements), the list takes every class of the
/// vocabulary that the type admits.
/// </summary>
/// <remarks>
/// The vocabulary is closed: it holds the form model's classes and nothing else, so markup read with it can hold nothing a form cannot draw.
/// It builds one <see cref="System.Xml.Serialization.XmlSerializer"/> on first use and keeps it, because a serializer built with attribute overrides compiles code that is
/// never unloaded.
/// </remarks>
internal sealed class FormMarkupVocabulary {
	private static readonly Type[] FormTypes = [
		typeof(Form), typeof(FormSection), typeof(FieldRepeater), typeof(Success), typeof(TextBox), typeof(EmailBox), typeof(PhoneBox),
		typeof(UrlBox), typeof(NumberBox), typeof(HiddenField), typeof(DateBox), typeof(TimeBox), typeof(DateTimeBox), typeof(CheckBox),
		typeof(DropDownList), typeof(RadioList), typeof(CheckList), typeof(PhotoBox), typeof(VideoBox), typeof(AttachmentBox), typeof(SignatureBox),
		typeof(CaptchaBlock), typeof(Label), typeof(HtmlBox)
	];
	private static readonly Type[] ContentTypes = [
		typeof(FormParagraph), typeof(FormHeading), typeof(FormQuote), typeof(FormBulletedList), typeof(FormNumberedList), typeof(FormColumns),
		typeof(FormColumn), typeof(FormDivider), typeof(FormImage)
	];
	private static readonly Type[] InlineTypes = [
		typeof(FormBold), typeof(FormItalic), typeof(FormUnderline), typeof(FormStrikethrough), typeof(FormCode), typeof(FormHighlight), typeof(FormLink),
		typeof(FormBreak)
	];

	private readonly Dictionary<string, Type> _types;
	private readonly Dictionary<string, Type> _elementTypes = new(StringComparer.Ordinal);
	private readonly Lazy<System.Xml.Serialization.XmlSerializer> _serializer;

	private FormMarkupVocabulary(IEnumerable<Type> types) {
		_types = types.ToDictionary(ElementNameOf, type => type, StringComparer.Ordinal);
		var overrides = BuildOverrides();
		_serializer = new Lazy<System.Xml.Serialization.XmlSerializer>(() => new System.Xml.Serialization.XmlSerializer(typeof(Form), overrides));
	}

	/// <summary>The one vocabulary of form markup.</summary>
	public static FormMarkupVocabulary Instance { get; } = new(FormTypes.Concat(ContentTypes).Concat(InlineTypes));

	/// <summary>The elements that stand only inside a <see cref="Form"/>: its fields, its repeaters, its captcha and the old shapes of its text and links.</summary>
	public static IReadOnlySet<string> FormOnlyElements { get; } = FormTypes
		.Where(type => type != typeof(Form) && type != typeof(FormSection) && type != typeof(Success))
		.Select(ElementNameOf)
		.ToHashSet(StringComparer.Ordinal);

	/// <summary>The classes of the vocabulary.</summary>
	public IEnumerable<Type> Types => _types.Values;

	/// <summary>The serializer of a form.</summary>
	public System.Xml.Serialization.XmlSerializer Serializer => _serializer.Value;

	/// <summary>The name of a class's element: the element name its <see cref="XmlRootAttribute"/> gives, or else the class's own name.</summary>
	/// <param name="type">The class.</param>
	public static string ElementNameOf(Type type) {
		ArgumentNullException.ThrowIfNull(type);
		var root = type.GetCustomAttribute<XmlRootAttribute>(false)?.ElementName;
		return string.IsNullOrEmpty(root) ? type.Name : root;
	}

	/// <summary>Finds the class of an element.</summary>
	/// <param name="name">The element's name.</param>
	/// <param name="type">The class, or null.</param>
	public bool TryGetType(string name, out Type type) => _types.TryGetValue(name ?? string.Empty, out type);

	/// <summary>
	/// Finds the class of any element the vocabulary writes: its classes, and the elements named after a property, such as a caption. Null when
	/// the name is unknown or names two classes.
	/// </summary>
	/// <param name="name">The element's name.</param>
	public Type FindElementType(string name) => _elementTypes.GetValueOrDefault(name ?? string.Empty);

	/// <summary>Whether a class is of the form model, whose members markup reads and writes.</summary>
	/// <param name="type">The class.</param>
	public static bool IsModelType(Type type) => type.Assembly == typeof(Form).Assembly && type.Namespace == typeof(Form).Namespace;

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
					var isChoice = itemType == typeof(object) || itemType!.IsAbstract && IsModelType(itemType);
					if (isChoice && NamesOwnElements(property)) {
						// A list that names its own elements keeps them, such as the rules of a field.
						foreach (var (name, declared) in DeclaredElements(property)) {
							pending.Enqueue(declared);
							NameElement(name, declared);
						}
					} else if (isChoice)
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
			? _types.Values.Where(typeof(FormInline).IsAssignableFrom).ToArray()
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
}
