// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>Where the image at the top of a card comes from.</summary>
public enum DatabaseCardCover {

	/// <summary>The card has no image.</summary>
	None,

	/// <summary>The cover of the record's page.</summary>
	PageCover,

	/// <summary>The first image in the content of the record's page.</summary>
	PageContent,

	/// <summary>The first image of a files column.</summary>
	Column
}
