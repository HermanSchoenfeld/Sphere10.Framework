// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;

namespace Sphere10.Framework.Data.Forms;

/// <summary>Finds the checker of a field's kind.</summary>
public static class FieldCheckers {
	private static readonly IFieldChecker Plain = new PlainFieldChecker();
	private static readonly Dictionary<Type, IFieldChecker> ByKind = new() {
		[typeof(EmailBox)] = new EmailBoxChecker(),
		[typeof(PhoneBox)] = new PhoneBoxChecker(),
		[typeof(UrlBox)] = new UrlBoxChecker(),
		[typeof(NumberBox)] = new NumberBoxChecker(),
		[typeof(DateBox)] = new DateBoxChecker(),
		[typeof(TimeBox)] = new TimeBoxChecker(),
		[typeof(DateTimeBox)] = new DateTimeBoxChecker(),
		[typeof(DropDownList)] = new ChoiceFieldChecker(),
		[typeof(RadioList)] = new ChoiceFieldChecker(),
		[typeof(CheckList)] = new CheckListChecker(),
		[typeof(CheckBox)] = new CheckBoxChecker(),
		[typeof(PhotoBox)] = new FileFieldChecker(),
		[typeof(VideoBox)] = new FileFieldChecker(),
		[typeof(AttachmentBox)] = new FileFieldChecker(),
		[typeof(SignatureBox)] = new SignatureBoxChecker()
	};

	/// <summary>The checker of a field's kind, or one that implies nothing for a kind without checks of its own.</summary>
	/// <param name="field">The field.</param>
	public static IFieldChecker For(Field field) {
		ArgumentNullException.ThrowIfNull(field);
		return ByKind.GetValueOrDefault(field.GetType(), Plain);
	}
}