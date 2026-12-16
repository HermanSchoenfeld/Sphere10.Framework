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

namespace Sphere10.Framework.Application;

/// <summary>
/// Pairs the objects of a graph that .NET's XML serializer read with the elements of the document they were read from, so that a
/// problem with an object can be shown at its line. It follows the serialization attributes of the objects' own types, which are
/// what the serializer reads a document by, and so holds no element or attribute name of its own.
/// </summary>
/// <remarks>
/// What no member claims is collected as unread. That is an element or an attribute the types do not know, a single
/// element or a list written a second time, and text where none is read. The serializer passes over each of these without a word.
/// An attribute in a namespace, such as a schema location, is left alone.
/// </remarks>
internal sealed class FormDefinitionXmlMap : FormDefinitionMapBase {

	/// <summary>Maps an object graph to the document it was read from.</summary>
	/// <param name="root">The object the serializer returned.</param>
	/// <param name="element">The root element of the document, parsed with its line information.</param>
	public FormDefinitionXmlMap(object root, XElement element) {
		Guard.ArgumentNotNull(root, nameof(root));
		Guard.ArgumentNotNull(element, nameof(element));
		Map(root, element);
	}

	/// <summary>Pairs an object with its element and the objects of its members with the elements inside, and collects what no member reads.</summary>
	/// <param name="value">The object.</param>
	/// <param name="element">The element it was read from.</param>
	private void Map(object value, XElement element) {
		// The object was read from this element, and whatever is found below stands inside it.
		using var scope = EnterObject(value, GetPlace(element));
		var attributes = new HashSet<string>(StringComparer.Ordinal);
		var claimed = new HashSet<XElement>();
		var readsText = false;

		// Each member the serializer reads claims the attribute, the text or the elements it is read from.
		foreach (var property in value.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)) {
			if (property.GetMethod is not { IsPublic: true } || property.SetMethod is not { IsPublic: true } || property.GetIndexParameters().Length > 0)
				continue;
			if (property.IsDefined(typeof(XmlIgnoreAttribute), true))
				continue;
			if (property.GetCustomAttribute<XmlAttributeAttribute>(true) is { } attribute) {
				attributes.Add(string.IsNullOrEmpty(attribute.AttributeName) ? property.Name : attribute.AttributeName);
				continue;
			}
			if (property.IsDefined(typeof(XmlTextAttribute), true)) {
				readsText = true;
				continue;
			}

			// A list may stand inside an element of its own. The serializer keeps the last such element and drops one written before it.
			var holder = element;
			var list = property.GetCustomAttribute<XmlArrayAttribute>(true);
			if (list != null) {
				var holders = element.Elements(string.IsNullOrEmpty(list.ElementName) ? property.Name : list.ElementName).ToArray();
				claimed.UnionWith(holders);
				foreach (var dropped in holders.SkipLast(1))
					AddUnread($"The element '{dropped.Name.LocalName}' is written more than once inside '{element.Name.LocalName}', and only the last is read", GetPlace(dropped));
				if (holders.Length == 0)
					continue;
				holder = holders[^1];
			}

			// The member's attributes name the elements it is read from and the type each becomes. Without any it is its own name.
			var itemType = property.PropertyType.IsArray ? property.PropertyType.GetElementType() : property.PropertyType;
			var declared = list != null
				? property.GetCustomAttributes<XmlArrayItemAttribute>(true).Select(item => (Name: item.ElementName, Type: item.Type ?? itemType))
				: property.GetCustomAttributes<XmlElementAttribute>(true).Select(item => (Name: item.ElementName, Type: item.Type ?? itemType));
			var kinds = declared.DefaultIfEmpty((Name: string.Empty, Type: itemType)).ToDictionary(
				kind => !string.IsNullOrEmpty(kind.Name) ? kind.Name : list != null ? kind.Type.Name : property.Name,
				kind => kind.Type,
				StringComparer.Ordinal
			);
			var written = holder.Elements().Where(child => child.Name.Namespace == XNamespace.None && kinds.ContainsKey(child.Name.LocalName)).ToArray();

			// Inside a list's own element anything else is unknown. A member that is no list is read from the first element alone.
			claimed.UnionWith(written);
			if (list != null)
				foreach (var unknown in holder.Elements().Except(written))
					AddUnread($"The element '{unknown.Name.LocalName}' is not known inside '{holder.Name.LocalName}' and is not read", GetPlace(unknown));
			if (!property.PropertyType.IsArray && written.Length > 1) {
				foreach (var repeated in written.Skip(1))
					AddUnread($"The element '{repeated.Name.LocalName}' is written more than once inside '{element.Name.LocalName}', and only the first is read", GetPlace(repeated));
				written = [written[0]];
			}

			// The objects of the member pair with the elements in their order, as long as both agree on how many there are and on each kind.
			object[] values = property.GetValue(value) switch {
				Array items => items.Cast<object>().ToArray(),
				null => [],
				var single => [single]
			};
			if (values.Length != written.Length)
				continue;
			for (var index = 0; index < values.Length; index++)
				if (values[index] is { } item and not string && item.GetType().IsClass && item.GetType() == kinds[written[index].Name.LocalName])
					Map(item, written[index]);
		}

		// What is left belongs to no member, so the serializer passed over it.
		var plain = element.Attributes().Where(node => !node.IsNamespaceDeclaration && node.Name.Namespace == XNamespace.None);
		foreach (var unknown in plain.Where(node => !attributes.Contains(node.Name.LocalName)))
			AddUnread($"The attribute '{unknown.Name.LocalName}' is not known on '{element.Name.LocalName}' and is not read", GetPlace(unknown));
		foreach (var unknown in element.Elements().Where(child => !claimed.Contains(child)))
			AddUnread($"The element '{unknown.Name.LocalName}' is not known inside '{element.Name.LocalName}' and is not read", GetPlace(unknown));
		if (!readsText)
			foreach (var text in element.Nodes().OfType<XText>().Where(node => !string.IsNullOrWhiteSpace(node.Value)))
				AddUnread($"The text inside '{element.Name.LocalName}' is not read", GetPlace(text));
	}

	/// <summary>The place of a node of the document, counted from one, or zeros when the document was parsed without line information.</summary>
	/// <param name="node">The element, the attribute or the text.</param>
	private static (int Line, int Column) GetPlace(XObject node) {
		// A parser places an element at its name, which stands one after its opening bracket.
		IXmlLineInfo place = node;
		return !place.HasLineInfo() ? (0, 0) : (place.LineNumber, node is XElement ? place.LinePosition - 1 : place.LinePosition);
	}
}
