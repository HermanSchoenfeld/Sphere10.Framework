// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>What a <see cref="Rule"/> is checked against, which is one field of a bound form with its value.</summary>
public class FormRuleContext {

	/// <summary>Creates the context of one field.</summary>
	/// <param name="form">The bound form the field belongs to.</param>
	/// <param name="field">The field the rule is checked for.</param>
	/// <param name="messages">The host's message texts.</param>
	/// <param name="services">The host's services, through which a custom rule finds its evaluator, or null for none.</param>
	/// <param name="upload">The file uploaded for the field with this submission, or null for none.</param>
	public FormRuleContext(Form form, Field field, FormMessages messages, IServiceProvider services = null, FormFileUpload upload = null) {
		Guard.ArgumentNotNull(form, nameof(form));
		Guard.ArgumentNotNull(field, nameof(field));
		Guard.ArgumentNotNull(messages, nameof(messages));
		Form = form;
		Field = field;
		Messages = messages;
		Services = services;
		Upload = upload;
	}

	/// <summary>The bound form the field belongs to.</summary>
	public Form Form { get; }

	/// <summary>The field the rule is checked for.</summary>
	public Field Field { get; }

	/// <summary>The field's value, which is empty and never null.</summary>
	public string Value => Field.Value ?? string.Empty;

	/// <summary>The host's message texts.</summary>
	public FormMessages Messages { get; }

	/// <summary>The host's services, or null for none.</summary>
	public IServiceProvider Services { get; }

	/// <summary>The file uploaded for the field with this submission, or null for none.</summary>
	public FormFileUpload Upload { get; }
}
