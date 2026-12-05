// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>Presentation settings; content links must already be resolved by the caller.</summary>
public sealed record RenderOptions {
	public string[] Themes { get; init; } = Array.Empty<string>();
	public RenderMode Mode { get; init; } = RenderMode.ReadOnly;
	public RenderEnvironment Environment { get; init; } = RenderEnvironment.Offline;
	public string AssetBaseUrl { get; init; }

	/// <summary>Where online output loads its theme files from.</summary>
	public ThemeHosting ThemeHosting { get; init; } = ThemeHosting.Cdn;

	/// <summary>
	/// HTML that a rendered page begins with, after its document type declaration, such as a comment that names the program that wrote it.
	/// It is inserted as given. A fragment (<see cref="DocumentBlock.RenderFrame"/> false) does not get it.
	/// </summary>
	public string DocumentHeader { get; init; }

	/// <summary>
	/// HTML that a rendered page ends with, such as a comment that identifies the document it was rendered from. It is inserted as given. A
	/// fragment (<see cref="DocumentBlock.RenderFrame"/> false) does not get it.
	/// </summary>
	public string DocumentFooter { get; init; }
}
