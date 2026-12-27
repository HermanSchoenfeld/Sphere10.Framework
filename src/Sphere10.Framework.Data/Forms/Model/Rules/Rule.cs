// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Xml.Serialization;
using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>
/// A validation rule of a field, written in the field's <c>&lt;Rules&gt;</c> or in a shared <see cref="ValidationRules"/>. A rule is
/// plain data: the rule checkers of <c>Sphere10.Framework.Forms</c> test a value against it and write its message.
/// </summary>
[JsonObject(MemberSerialization.OptIn)]
[JsonConverter(typeof(JsonSubTypeConverter), "type", true)]
[JsonSubType(typeof(LengthRule), "length")]
[JsonSubType(typeof(PatternRule), "pattern")]
[JsonSubType(typeof(RangeRule), "range")]
[JsonSubType(typeof(CountRule), "count")]
[JsonSubType(typeof(EqualToRule), "equalTo")]
[JsonSubType(typeof(FileRule), "file")]
[JsonSubType(typeof(CustomRule), "custom")]
public abstract record Rule {

	/// <summary>The message shown when a value breaks the rule, with tokens such as <c>{Label}</c>, or null for the host's.</summary>
	[XmlAttribute("message")]
	[JsonProperty("message", Order = 50, NullValueHandling = NullValueHandling.Ignore)]
	public string Message { get; init; }
}