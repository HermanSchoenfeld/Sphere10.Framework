// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>
/// The pieces of form markup <see cref="FormMarkupEditor"/> offers for insertion: one field of each kind the forms library draws, as the
/// smallest element that reads without a problem inside a section. The author then gives the field its own identifier and label.
/// </summary>
/// <remarks>A captcha and a signature are set up by a host and not written field by field, so they have no snippet.</remarks>
public static class FormMarkupSnippets {

	/// <summary>
	/// A snippet per kind of field, named after its element in words and in the order an Insert menu lists them. A text of several lines
	/// breaks its lines with a line feed and indents by two spaces. Each has a symbol of its own for the menu. Each call returns an
	/// array of its own, which the caller may change.
	/// </summary>
	public static MarkupEditorSnippet[] All => [
		new("Text Box", "<TextBox id=\"Text\" label=\"Text\" />") { Symbol = '\uE8AC' },
		new("Email Box", "<EmailBox id=\"Email\" label=\"Email\" />") { Symbol = '\uE715' },
		new("Phone Box", "<PhoneBox id=\"Phone\" label=\"Phone\" />") { Symbol = '\uE717' },
		new("Url Box", "<UrlBox id=\"Website\" label=\"Website\" />") { Symbol = '\uE71B' },
		new("Number Box", "<NumberBox id=\"Number\" label=\"Number\" />") { Symbol = '\uE8EF' },
		new("Date Box", "<DateBox id=\"Date\" label=\"Date\" />") { Symbol = '\uE787' },
		new("Time Box", "<TimeBox id=\"Time\" label=\"Time\" />") { Symbol = '\uE823' },
		new("Date Time Box", "<DateTimeBox id=\"DateAndTime\" label=\"Date and time\" />") { Symbol = '\uEC92' },
		new("Check Box", "<CheckBox id=\"Confirmed\" label=\"Confirmed\" />") { Symbol = '\uE73A' },
		CreateChoice("Check List", "CheckList", "Items", '\uE9D5'),
		CreateChoice("Radio List", "RadioList", "Choice", '\uECCB'),
		CreateChoice("Drop Down List", "DropDownList", "Selection", '\uE8C4'),
		new("Attachment Box", "<AttachmentBox id=\"Attachment\" label=\"Attachment\" />") { Symbol = '\uE723' },
		new("Photo Box", "<PhotoBox id=\"Photo\" label=\"Photo\" />") { Symbol = '\uE722' },
		new("Video Box", "<VideoBox id=\"Video\" label=\"Video\" />") { Symbol = '\uE714' },
		new("Hidden Field", "<HiddenField id=\"Reference\" value=\"\" />") { Symbol = '\uE72E' }
	];

	// A field that offers choices, with two options to start from.
	private static MarkupEditorSnippet CreateChoice(string name, string element, string id, char symbol)
		=> new(name, $"<{element} id=\"{id}\" label=\"{id}\">\n  <Option value=\"first\">First</Option>\n  <Option value=\"second\">Second</Option>\n</{element}>") { Symbol = symbol };
}
