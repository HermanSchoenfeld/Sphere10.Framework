// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>The moment at which the rows of a form data source are fetched.</summary>
public enum FormDataSourceResolve {

	/// <summary>The binder fetches the rows and writes them into the form, so a page needs no request to draw its lists.</summary>
	Render,

	/// <summary>The page fetches the rows when it loads, because they change between two renderings of the form.</summary>
	Load
}
