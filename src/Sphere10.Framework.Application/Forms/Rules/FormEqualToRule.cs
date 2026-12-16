// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Application;

/// <summary>Requires a value to equal the value of another field, as a repeated email address or password does.</summary>
public class FormEqualToRule : FormRule {

	/// <summary>The identifier of the field whose value this one has to equal.</summary>
	[XmlAttribute("field")]
	[JsonProperty("field", NullValueHandling = NullValueHandling.Ignore)]
	public string Field { get; set; }

	/// <inheritdoc />
	public override bool AppliesToEmpty => true;

	/// <inheritdoc />
	public override bool IsSatisfiedBy(FormRuleContext context)
		=> context.Value == (context.Form.GetAllFields().FirstOrDefault(field => field.ID == Field)?.Value ?? string.Empty);

	/// <inheritdoc />
	public override string GetDefaultMessage(FormMessages messages) => messages.EqualTo;

	/// <inheritdoc />
	public override string ResolveToken(string token, FormRuleContext context)
		=> token == FormMessages.OtherToken ? context.Form.GetAllFields().FirstOrDefault(field => field.ID == Field)?.Label ?? Field : null;

	/// <inheritdoc />
	public override string GetDefinitionError() => string.IsNullOrWhiteSpace(Field) ? "An EqualTo rule names no field" : null;
}
