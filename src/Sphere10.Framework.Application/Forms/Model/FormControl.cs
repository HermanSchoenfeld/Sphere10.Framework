// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Application;

/// <summary>
/// Anything a form definition places in a section. A control is a field that holds a value, a static element such as a label, or a
/// container such as a section, a row of columns or a repeater.
/// </summary>
/// <remarks>
/// In XML a control is an element named after its kind, and in JSON it is an object whose <c>type</c> is that name in camel case.
/// The subtype list on this class is the JSON vocabulary, and each container repeats it for XML on its own list of fields.
/// </remarks>
[JsonObject(MemberSerialization.OptIn)]
[JsonConverter(typeof(JsonSubTypeConverter), "type", true)]
[JsonSubType(typeof(FormSection), "section")]
[JsonSubType(typeof(FormColumns), "columns")]
[JsonSubType(typeof(FormColumn), "column")]
[JsonSubType(typeof(FormFieldRepeater), "fieldRepeater")]
[JsonSubType(typeof(FormLabel), "label")]
[JsonSubType(typeof(FormImage), "image")]
[JsonSubType(typeof(FormHtmlLink), "htmlBox")]
[JsonSubType(typeof(FormTextBox), "textBox")]
[JsonSubType(typeof(FormEmailBox), "emailBox")]
[JsonSubType(typeof(FormPhoneBox), "phoneBox")]
[JsonSubType(typeof(FormUrlBox), "urlBox")]
[JsonSubType(typeof(FormNumberBox), "numberBox")]
[JsonSubType(typeof(FormHiddenField), "hiddenField")]
[JsonSubType(typeof(FormDateBox), "dateBox")]
[JsonSubType(typeof(FormTimeBox), "timeBox")]
[JsonSubType(typeof(FormDateTimeBox), "dateTimeBox")]
[JsonSubType(typeof(FormCheckBox), "checkBox")]
[JsonSubType(typeof(FormDropDownList), "dropDownList")]
[JsonSubType(typeof(FormRadioList), "radioList")]
[JsonSubType(typeof(FormCheckList), "checkList")]
[JsonSubType(typeof(FormPhotoBox), "photoBox")]
[JsonSubType(typeof(FormVideoBox), "videoBox")]
[JsonSubType(typeof(FormAttachmentBox), "attachmentBox")]
public abstract class FormControl {

	/// <summary>The control's identifier, unique in its form. A field's identifier is the name its value is stored under.</summary>
	[XmlAttribute("id")]
	[JsonProperty("id", Order = -20, NullValueHandling = NullValueHandling.Ignore)]
	public string ID { get; set; }

	/// <summary>When the control is shown.</summary>
	[XmlIgnore]
	[JsonProperty("display", Order = -19, DefaultValueHandling = DefaultValueHandling.Ignore)]
	[JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy))]
	public FormDisplayPolicy DisplayPolicy { get; set; }

	/// <summary>The <c>display</c> attribute of the XML syntax, which carries <see cref="DisplayPolicy"/> as text.</summary>
	[XmlAttribute("display")]
	public string DisplayPolicyText {
		get => FormEnumText.Write(DisplayPolicy);
		set => DisplayPolicy = FormEnumText.Read<FormDisplayPolicy>(value);
	}

	/// <summary>The control followed by every control inside it, in the order a reader meets them.</summary>
	public IEnumerable<FormControl> SelfAndDescendants() {
		// Walk depth first with a stack, pushing each container's controls in reverse so that they are met in their written order.
		var pending = new Stack<FormControl>();
		pending.Push(this);
		while (pending.Count > 0) {
			var control = pending.Pop();
			yield return control;
			if (control is IFormContainer container)
				foreach (var child in Enumerable.Reverse(container.Fields).Where(child => child != null))
					pending.Push(child);
		}
	}
}
