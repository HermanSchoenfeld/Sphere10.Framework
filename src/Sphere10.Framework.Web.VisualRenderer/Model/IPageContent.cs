// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Xml.Serialization;

namespace Sphere10.Framework.Web.VisualRenderer;
/// <summary>
/// The content of one Notion page as a theme's <c>page_content</c> template draws it: its title, icon and cover above its blocks. A
/// <see cref="Page"/> has it, and so does each <see cref="PagePart"/> of a website, which is a Notion page of its own.
/// </summary>
public interface IPageContent {

	string Id { get; }

	string SourceId { get; }

	string Title { get; }

	string Name { get; }

	string Description { get; }

	string Icon { get; }

	string Cover { get; }

	double CoverPosition { get; }

	bool TitleOnCover { get; }

	bool ShowTitle { get; }

	PageFont Font { get; }

	PageWidth Width { get; }

	bool SmallText { get; }

	bool HideEmbeddedPages { get; }

	DateTimeOffset Created { get; }

	DateTimeOffset Updated { get; }

	RichText Subtitle { get; }

	Block[] Children { get; }
}