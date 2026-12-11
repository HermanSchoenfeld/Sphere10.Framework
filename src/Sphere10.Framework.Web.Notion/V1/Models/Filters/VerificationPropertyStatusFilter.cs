// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class VerificationPropertyStatusFilter : SinglePropertyFilter {
	public VerificationPropertyStatusFilter(
		string propertyName,
		Condition verificationStatus) {
		Property = propertyName;
		VerificationStatus = verificationStatus;
	}

	/// <summary>
	/// Gets or sets the verification status condition.
	/// </summary>
	[JsonProperty("verification_status")]
	public Condition VerificationStatus { get; set; }

	public class Condition {
		public Condition(VerificationStatus status) => Status = status;

		/// <summary>
		/// Gets or sets the verification status.
		/// </summary>
		[JsonProperty("status")]
		public VerificationStatus Status { get; set; }
	}
}
