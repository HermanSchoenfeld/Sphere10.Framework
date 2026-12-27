// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
using Sphere10.Framework.Web.VisualRenderer;

namespace Sphere10.Framework.Forms;

/// <summary>
/// Pairs the objects of a form that the markup reader read with the elements they were read from, so that a problem with an object can be
/// shown at its line. It follows the serialization attributes of the objects' types and, for a list of blocks or inline elements, the classes
/// of the vocabulary, which is how the reader reads markup. What the markup holds that is not read the reader reports itself.
/// </summary>
internal sealed class FormXmlMap : FormMapBase {
	private readonly VisualMarkupVocabulary _vocabulary;
	private readonly XElement _root;
	private readonly Dictionary<XElement, object> _objects = new(ReferenceEqualityComparer.Instance);

	/// <summary>Maps a form to the markup it was read from.</summary>
	/// <param name="root">The form as it was read, with its old shapes kept.</param>
	/// <param name="element">The form's element, parsed with its line information.</param>
	/// <param name="vocabulary">The vocabulary it was read with.</param>
	public FormXmlMap(object root, XElement element, VisualMarkupVocabulary vocabulary) {
		Guard.ArgumentNotNull(root, nameof(root));
		Guard.ArgumentNotNull(element, nameof(element));
		Guard.ArgumentNotNull(vocabulary, nameof(vocabulary));
		_vocabulary = vocabulary;
		_root = element;
		Map(root, element);
	}

	private void Map(object value, XElement element) {
		// The object was read from this element, and whatever is found below stands inside it.
		using var scope = EnterObject(value, GetPlace(element));
		_objects[element] = value;
		var properties = value.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
			.Where(property => property.GetMethod is { IsPublic: true } && property.SetMethod is { IsPublic: true } && property.GetIndexParameters().Length == 0)
			.Where(property => !property.IsDefined(typeof(XmlIgnoreAttribute), true) && !property.IsDefined(typeof(XmlAttributeAttribute), true) && !property.IsDefined(typeof(XmlTextAttribute), true))
			.Where(property => IsMapped(ItemType(property)))
			.Select(property => (Property: property, Value: property.GetValue(value), Elements: FindElements(property, element)))
			.ToArray();

		foreach (var (property, held, own) in properties) {
			// A member that reads as nothing adds what an old shape wrote to a list of the same items, which pairs its elements instead.
			if (held == null)
				continue;
			var itemType = ItemType(property);
			var children = own
				.Concat(properties.Where(other => other.Value == null && other.Property != property && ItemType(other.Property) == itemType).SelectMany(other => other.Elements))
				.ToArray();
			if (!property.PropertyType.IsArray)
				children = children.Take(1).ToArray();

			// The objects of the member pair with the elements in their order, as long as both agree on how many there are and on each kind.
			var values = held is Array items ? items.Cast<object>().ToArray() : [held];
			if (values.Length != children.Length)
				continue;
			for (var index = 0; index < values.Length; index++)
				if (values[index] is { } item && children[index].Types.Contains(item.GetType()))
					Map(item, children[index].Element);
		}
	}

	// The elements a member is read from, each with the types it may become, in the order of the document. The member's attributes name
	// them; a list of an abstract kind takes the classes of the vocabulary that it admits, by their names. A list may stand inside an element
	// of its own, of which the serializer keeps the last.
	private (XElement Element, HashSet<Type> Types)[] FindElements(PropertyInfo property, XElement element) {
		var holder = element;
		var list = property.GetCustomAttribute<XmlArrayAttribute>(true);
		if (list != null) {
			holder = element.Elements(string.IsNullOrEmpty(list.ElementName) ? property.Name : list.ElementName).LastOrDefault();
			if (holder == null)
				return [];
		}
		var itemType = ItemType(property);
		var declared = (list != null
				? property.GetCustomAttributes<XmlArrayItemAttribute>(true).Select(item => (Name: item.ElementName, Type: item.Type ?? itemType))
				: property.GetCustomAttributes<XmlElementAttribute>(true).Select(item => (Name: item.ElementName, Type: item.Type ?? itemType)))
			.Select(kind => (Name: !string.IsNullOrEmpty(kind.Name) ? kind.Name : list != null ? kind.Type.Name : property.Name, kind.Type))
			.ToArray();
		var kinds = (declared.Length > 0
				? declared
				: itemType.IsAbstract
					? _vocabulary.Types.Where(itemType.IsAssignableFrom).Select(type => (type.Name, Type: type)).ToArray()
					: [(property.PropertyType.IsArray ? itemType.Name : property.Name, itemType)])
			.GroupBy(kind => kind.Name, StringComparer.Ordinal)
			.ToDictionary(group => group.Key, group => group.Select(kind => kind.Type).ToHashSet(), StringComparer.Ordinal);
		return holder.Elements()
			.Where(child => child.Name.Namespace == XNamespace.None && kinds.ContainsKey(child.Name.LocalName))
			.Select(child => (child, kinds[child.Name.LocalName]))
			.ToArray();
	}

	/// <inheritdoc />
	public override object[] OwnersAt((int Line, int Column) place) {
		// An unknown element stands inside its parent; an attribute or text inside the element that has it.
		var nodes = _root.DescendantsAndSelf().ToArray();
		var start = nodes.FirstOrDefault(node => NameAt(node) == place)?.Parent
			?? nodes.FirstOrDefault(node => node.Attributes().Any(attribute => NameAt(attribute) == place))
			?? _root.DescendantNodes().OfType<XText>().FirstOrDefault(text => NameAt(text) == place)?.Parent;
		return start?.AncestorsAndSelf().Select(node => _objects.GetValueOrDefault(node)).Where(owner => owner != null).ToArray() ?? [];
	}

	// The place a parser gives a node: an element's or attribute's name, or the start of text.
	private static (int Line, int Column) NameAt(XObject node) => node is IXmlLineInfo place && place.HasLineInfo() ? (place.LineNumber, place.LinePosition) : (0, 0);

	private static Type ItemType(PropertyInfo property) => property.PropertyType.IsArray ? property.PropertyType.GetElementType() : property.PropertyType;

	// Only the objects of the form are mapped: text, numbers, flags and the mixed content of text are not.
	private static bool IsMapped(Type type) => type.IsClass && type != typeof(string) && type != typeof(object);
	/// <summary>The place of a node of the document, counted from one, or zeros when the document was parsed without line information.</summary>
	/// <param name="node">The element.</param>
	private static (int Line, int Column) GetPlace(XObject node) {
		// A parser places an element at its name, which stands one after its opening bracket.
		IXmlLineInfo place = node;
		return !place.HasLineInfo() ? (0, 0) : (place.LineNumber, node is XElement ? place.LinePosition - 1 : place.LinePosition);
	}
}
