// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Data.Forms;

/// <summary>
/// The captcha a visitor passes before the form is sent: <c>&lt;Captcha submit="send" /&gt;</c>. One that names the form's submit button
/// stands in that button's row, and one that names none stands where it is written among the fields. A form without one shows no captcha.
/// </summary>
/// <remarks>
/// The host supplies the captcha itself, a site key or the address of a frame (<c>FormViewOptions</c> of the Visual Renderer),
/// and a form drawn without either shows nothing in its place. A form shows one captcha. In markup the element is <c>Captcha</c>, the name
/// its <see cref="XmlRootAttribute"/> gives, and in JSON its type is <c>captcha</c>.
/// </remarks>
[XmlRoot("Captcha")]
public sealed record CaptchaBlock : FormBlock {

	/// <summary>The <see cref="Forms.Submit.Name"/> of the submit button the captcha stands beside, or null for a captcha that stands where it is written.</summary>
	[XmlAttribute("submit")]
	[JsonProperty("submit", NullValueHandling = NullValueHandling.Ignore)]
	public string Submit { get; init; }
}
