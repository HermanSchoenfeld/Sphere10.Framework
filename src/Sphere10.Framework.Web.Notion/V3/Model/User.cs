// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>A user of a workspace as the private API returns it.</summary>
public class User {

	/// <summary>The ID of the user.</summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	/// <summary>The number of changes made to the record.</summary>
	[JsonProperty("version")]
	public long Version { get; set; }

	/// <summary>The e-mail address of the user.</summary>
	[JsonProperty("email")]
	public string Email { get; set; }

	/// <summary>The first name of the user.</summary>
	[JsonProperty("given_name")]
	public string GivenName { get; set; }

	/// <summary>The last name of the user.</summary>
	[JsonProperty("family_name")]
	public string FamilyName { get; set; }

	/// <summary>The address of the user's photo.</summary>
	[JsonProperty("profile_photo")]
	public string ProfilePhoto { get; set; }

	/// <summary>The full name of the user.</summary>
	[JsonIgnore]
	public string Name => $"{GivenName} {FamilyName}".Trim();
}
