// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Application;

/// <summary>
/// What the photo, video and attachment fields share. The value is the key of the uploaded file in the host's file store, and the
/// accepted types and the size limit are checked as a <see cref="FormFileRule"/> that the binder puts before the field's own rules.
/// </summary>
public abstract class FormFileField : FormField {

	/// <summary>
	/// The files the field accepts, written as a browser's <c>accept</c> attribute (extensions such as <c>.pdf</c> and media types
	/// such as <c>image/*</c>, separated by commas). Null uses <see cref="DefaultAccept"/>.
	/// </summary>
	[XmlAttribute("accept")]
	[JsonProperty("accept", NullValueHandling = NullValueHandling.Ignore)]
	public string Accept { get; set; }

	/// <summary>The largest file the field accepts, as a number of bytes or with a unit, such as <c>5MB</c>. Null sets no limit.</summary>
	[XmlAttribute("maxSize")]
	[JsonProperty("maxSize", NullValueHandling = NullValueHandling.Ignore)]
	public string MaxSize { get; set; }

	/// <summary>The files this kind of field accepts when <see cref="Accept"/> is not written, or null for any file.</summary>
	public virtual string DefaultAccept => null;

	/// <inheritdoc />
	public override bool IsWellFormed(string value) => Guid.TryParse(value, out _);

	/// <inheritdoc />
	public override string GetInvalidMessage(FormMessages messages) => messages.InvalidFile;
}
