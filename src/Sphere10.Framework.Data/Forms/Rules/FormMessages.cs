// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Data.Forms;

/// <summary>
/// The texts a visitor reads when a field fails validation. A host registers its own instance to reword them or to give them in
/// another language. Each text may name the field as <c>{Label}</c>, and the rule texts use the rule's own tokens.
/// </summary>
/// <remarks>
/// A message never shows a field identifier, a rule name or a regular expression, which is why a pattern rule has to bring its own.
/// </remarks>
public class FormMessages {

	/// <summary>The token for the label of the field a message concerns.</summary>
	public const string LabelToken = "Label";

	/// <summary>The token for a rule's lower limit.</summary>
	public const string MinToken = "Min";

	/// <summary>The token for a rule's upper limit.</summary>
	public const string MaxToken = "Max";

	/// <summary>The token for the label of the field an <see cref="EqualToRule"/> compares with.</summary>
	public const string OtherToken = "Other";

	/// <summary>The token for the file types a <see cref="FileRule"/> accepts.</summary>
	public const string AcceptToken = "Accept";

	/// <summary>The token for the size limit of a <see cref="FileRule"/>, written for reading, such as <c>5 MB</c>.</summary>
	public const string MaxSizeToken = "MaxSize";

	/// <summary>A required field is empty.</summary>
	public string Required { get; set; } = "{Label} is required";

	/// <summary>A value fails a rule that has no better description, such as a custom rule.</summary>
	public string Invalid { get; set; } = "{Label} is not valid";

	/// <summary>A text is shorter than a length rule's only limit.</summary>
	public string LengthMin { get; set; } = "{Label} must be at least {Min} characters";

	/// <summary>A text is longer than a length rule's only limit.</summary>
	public string LengthMax { get; set; } = "{Label} must be {Max} characters or fewer";

	/// <summary>A text is outside both limits of a length rule.</summary>
	public string LengthBetween { get; set; } = "{Label} must be between {Min} and {Max} characters";

	/// <summary>A value is below a range rule's only limit.</summary>
	public string RangeMin { get; set; } = "{Label} must be at least {Min}";

	/// <summary>A value is above a range rule's only limit.</summary>
	public string RangeMax { get; set; } = "{Label} must be no more than {Max}";

	/// <summary>A value is outside both limits of a range rule.</summary>
	public string RangeBetween { get; set; } = "{Label} must be between {Min} and {Max}";

	/// <summary>Fewer options are chosen than a count rule's only limit.</summary>
	public string CountMin { get; set; } = "{Label}: choose at least {Min}";

	/// <summary>More options are chosen than a count rule's only limit.</summary>
	public string CountMax { get; set; } = "{Label}: choose no more than {Max}";

	/// <summary>The number of chosen options is outside both limits of a count rule.</summary>
	public string CountBetween { get; set; } = "{Label}: choose between {Min} and {Max}";

	/// <summary>A value differs from the field it has to equal.</summary>
	public string EqualTo { get; set; } = "{Label} must match {Other}";

	/// <summary>A file is not of an accepted type.</summary>
	public string FileAccept { get; set; } = "{Label} must be {Accept}";

	/// <summary>A file is larger than the limit.</summary>
	public string FileMaxSize { get; set; } = "{Label} must be no larger than {MaxSize}";

	/// <summary>A file fails a rule that limits both its type and its size.</summary>
	public string FileAcceptAndMaxSize { get; set; } = "{Label} must be {Accept} no larger than {MaxSize}";

	/// <summary>A value is not an email address.</summary>
	public string InvalidEmail { get; set; } = "Enter a valid email address";

	/// <summary>A value is not a web address.</summary>
	public string InvalidUrl { get; set; } = "Enter a valid web address";

	/// <summary>A value is not a phone number.</summary>
	public string InvalidPhone { get; set; } = "Enter a valid phone number";

	/// <summary>A value is not a number.</summary>
	public string InvalidNumber { get; set; } = "Enter a valid number";

	/// <summary>A value is not a date.</summary>
	public string InvalidDate { get; set; } = "Enter a valid date";

	/// <summary>A value is not a time.</summary>
	public string InvalidTime { get; set; } = "Enter a valid time";

	/// <summary>A value is not a date with a time.</summary>
	public string InvalidDateTime { get; set; } = "Enter a valid date and time";

	/// <summary>A value is not one of the options of its field.</summary>
	public string InvalidOption { get; set; } = "Choose one of the options";

	/// <summary>A value of a file field does not name an uploaded file.</summary>
	public string InvalidFile { get; set; } = "Upload the file again";

	/// <summary>A signature is not a drawing: a blank, broken or oversized image, or a value without one.</summary>
	public string InvalidSignature { get; set; } = "Draw the signature again";

	/// <summary>Heads the summary at the top of a form whose submission failed, above the fields that need attention.</summary>
	public string NeedsAttention { get; set; } = "Please check the fields below";

	/// <summary>Replaces the form once a submission is accepted, when its definition gives no message of its own.</summary>
	public string Submitted { get; set; } = "Thank you. Your answers have been sent.";

	/// <summary>A submission did not reach the receiver, or its reply could not be read.</summary>
	public string SubmitFailed { get; set; } = "The form could not be sent. Check your connection and try again.";

	/// <summary>Replaces the tokens of a message text for one field.</summary>
	/// <param name="template">The message text with its tokens.</param>
	/// <param name="field">The field the message concerns, whose label replaces <c>{Label}</c>.</param>
	/// <param name="resolveToken">Supplies the values of further tokens and returns null for one it does not know, or null for none.</param>
	/// <remarks>
	/// A token nobody knows stays as it is written, and a replaced value is not read again for tokens. The process's own tokens, such as
	/// <c>{StartPath}</c>, are not a message's tokens.
	/// </remarks>
	public string Resolve(string template, Field field, Func<string, string> resolveToken = null)
		=> new StringFormatter(new ActionTokenResolver(token => token == LabelToken ? field.Label ?? field.Id : resolveToken?.Invoke(token))).Format(template);
}
