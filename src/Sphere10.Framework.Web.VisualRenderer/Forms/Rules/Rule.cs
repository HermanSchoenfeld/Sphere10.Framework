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

namespace Sphere10.Framework.Application;

/// <summary>
/// A declarative check on the value of a field, with an optional message of its own. A rule is written inside a field, or once in
/// a named <see cref="FormValidationRules"/> that several fields share. <see cref="FormValidator"/> applies it on the server, and a
/// renderer hands the same parameters and the resolved message to the page, so both sides decide alike.
/// </summary>
/// <remarks>
/// A kind of rule implements <see cref="IsSatisfiedBy"/> and <see cref="GetDefaultMessage"/>, and overrides
/// <see cref="ResolveToken"/> for the tokens its messages may use and <see cref="GetDefinitionError"/> for its parameters.
/// </remarks>
[JsonObject(MemberSerialization.OptIn)]
[JsonConverter(typeof(JsonSubTypeConverter), "type", true)]
[JsonSubType(typeof(FormLengthRule), "length")]
[JsonSubType(typeof(FormPatternRule), "pattern")]
[JsonSubType(typeof(FormRangeRule), "range")]
[JsonSubType(typeof(FormCountRule), "count")]
[JsonSubType(typeof(FormEqualToRule), "equalTo")]
[JsonSubType(typeof(FormFileRule), "file")]
[JsonSubType(typeof(FormCustomRule), "custom")]
public abstract class FormRule {

	/// <summary>
	/// The message shown when the rule fails, which may use <c>{Label}</c> and the rule's own tokens. Null uses the host's message
	/// for the rule. In a bound form it holds the resolved text.
	/// </summary>
	[XmlAttribute("message")]
	[JsonProperty("message", Order = 50, NullValueHandling = NullValueHandling.Ignore)]
	public string Message { get; set; }

	/// <summary>Whether the rule is checked for a field without a value. Most rules are not, because an empty field is the business of <c>required</c>.</summary>
	[XmlIgnore]
	public virtual bool AppliesToEmpty => false;

	/// <summary>Whether the value in the context passes the rule.</summary>
	/// <param name="context">The field, its value and the form around it.</param>
	public abstract bool IsSatisfiedBy(FormRuleContext context);

	/// <summary>The host's message for this rule with the parameters it has, tokens unresolved.</summary>
	/// <param name="messages">The host's message texts.</param>
	public abstract string GetDefaultMessage(FormMessages messages);

	/// <summary>The value of one of the rule's own message tokens, such as <c>{Min}</c>, or null for a token it does not know.</summary>
	/// <param name="token">The token's name, without its braces.</param>
	/// <param name="context">The field, its value and the form around it.</param>
	public virtual string ResolveToken(string token, FormRuleContext context) => null;

	/// <summary>What is wrong with the rule's parameters as an author would read it, or null when they are sound.</summary>
	public virtual string GetDefinitionError() => null;

	/// <summary>The message a visitor reads when the rule fails, with every token resolved.</summary>
	/// <param name="context">The field, its value and the form around it.</param>
	public string GetMessage(FormRuleContext context)
		=> context.Messages.Resolve(string.IsNullOrEmpty(Message) ? GetDefaultMessage(context.Messages) : Message, context.Field, token => ResolveToken(token, context));
}
