// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Xml.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;

namespace Sphere10.Framework.Application;

/// <summary>
/// A rule of the product's own, checked on the server by the <see cref="IFormRuleEvaluator"/> the host registered under the rule's
/// name. A page does not know the rule, so its message arrives with the server's answer.
/// </summary>
public class FormCustomRule : FormRule {

	/// <summary>The name the host registered the evaluator under.</summary>
	[XmlAttribute("name")]
	[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
	public string Name { get; set; }

	/// <summary>A parameter for the evaluator, whose meaning is the evaluator's own.</summary>
	[XmlAttribute("argument")]
	[JsonProperty("argument", NullValueHandling = NullValueHandling.Ignore)]
	public string Argument { get; set; }

	/// <inheritdoc />
	public override bool IsSatisfiedBy(FormRuleContext context) {
		// The evaluator is the host's, so a name that finds none is a fault of the host's composition and not of the visitor's value.
		var evaluator = context.Services?.GetNamedService<IFormRuleEvaluator>(Name);
		if (evaluator == null)
			throw new InvalidOperationException($"The custom form rule '{Name}' has no evaluator registered under that name");
		return evaluator.IsSatisfiedBy(this, context);
	}

	/// <inheritdoc />
	public override string GetDefaultMessage(FormMessages messages) => messages.Invalid;

	/// <inheritdoc />
	public override string GetDefinitionError() => string.IsNullOrWhiteSpace(Name) ? "A Custom rule has no name" : null;
}
