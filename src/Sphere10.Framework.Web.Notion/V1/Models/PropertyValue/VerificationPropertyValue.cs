// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
///     Verification property value.
/// </summary>
public class VerificationPropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.Verification;

	/// <summary>
	///     Object containing verification type-specific data.
	/// </summary>
	[JsonProperty("verification")]
	public Info Verification { get; set; }

	public class Info {
		/// <summary>
		///     The state of verification.
		///     Read values: <see cref="VerificationStatus.Verified"/>, <see cref="VerificationStatus.Expired"/>, <see cref="VerificationStatus.None"/>.
		///     Write values: <see cref="VerificationStatus.Verified"/>, <see cref="VerificationStatus.Unverified"/>.
		/// </summary>
		[JsonProperty("state")]
		public VerificationStatus State { get; set; }

		/// <summary>
		///     Describes the user who verified this page.
		/// </summary>
		[JsonProperty("verified_by")]
		public User VerifiedBy { get; set; }

		/// <summary>
		///     Date verification property values contain a date property value.
		/// </summary>
		[JsonProperty("date")]
		public Date Date { get; set; }
	}
}
