// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Runtime.Serialization;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>Where online pages load their theme files from. Offline pages always load the emitted files.</summary>
public enum ThemeHosting {

	/// <summary>The address each theme configures as its online_url. The files of a theme without one are emitted.</summary>
	[EnumMember(Value = "cdn")]
	Cdn,

	/// <summary>The emitted files, for a site that serves them itself. Each theme has one bundle, which all pages of the site share.</summary>
	[EnumMember(Value = "local")]
	Local
}
