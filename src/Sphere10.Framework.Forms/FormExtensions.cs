// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Text;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>What the processing of forms adds to a <see cref="Form"/>: its checks and its hash.</summary>
public static class FormExtensions {

	/// <summary>Checks that the form can be bound, as <see cref="FormChecker.Validate"/> does.</summary>
	/// <param name="form">The form.</param>
	public static Result Validate(this Form form) => FormChecker.Validate(form);

	/// <summary>Names every problem of the form, as <see cref="FormChecker.GetProblems"/> does.</summary>
	/// <param name="form">The form.</param>
	public static FormProblem[] GetProblems(this Form form) => FormChecker.GetProblems(form);

	/// <summary>
	/// The SHA-256 of the form's JSON, in hexadecimal, which a drawn form posts back so that a receiver can tell which version of the form
	/// a submission was filled in on.
	/// </summary>
	/// <param name="form">The form.</param>
	public static string GetHash(this Form form) {
		Guard.ArgumentNotNull(form, nameof(form));
		return Hashers.Hash(CHF.SHA2_256, Encoding.UTF8.GetBytes(FormMarkup.WriteJson(form))).ToHexString(true);
	}
}
