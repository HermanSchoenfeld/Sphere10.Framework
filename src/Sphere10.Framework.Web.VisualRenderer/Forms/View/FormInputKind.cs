// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>The kind of a typed input of a form, which decides its control and the values it accepts.</summary>
public enum FormInputKind {
	/// <summary>A line of text.</summary>
	Text,

	/// <summary>Several lines of text.</summary>
	Multiline,

	/// <summary>An email address.</summary>
	Email,

	/// <summary>A phone number.</summary>
	Phone,

	/// <summary>A web address starting with http or https.</summary>
	Url,

	/// <summary>A number.</summary>
	Number,

	/// <summary>A date, written yyyy-MM-dd.</summary>
	Date,

	/// <summary>A time of day, written HH:mm.</summary>
	Time,

	/// <summary>A date and a time, written yyyy-MM-ddTHH:mm.</summary>
	DateTime,

	/// <summary>A value the page posts without showing it.</summary>
	Hidden
}
