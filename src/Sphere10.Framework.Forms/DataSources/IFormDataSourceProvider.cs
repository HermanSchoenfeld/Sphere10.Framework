// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>
/// Supplies the rows of the form data sources that name it as their provider. A provider is registered under its name
/// (<c>services.AddNamedSingleton&lt;IFormDataSourceProvider&gt;("notion", ...)</c>), so a product adds a way of fetching options
/// without touching the forms module. The rows come as a data source, which already has both a synchronous and an asynchronous way
/// of being read.
/// </summary>
public interface IFormDataSourceProvider {

	/// <summary>The data source that reads the rows of one declared source.</summary>
	/// <param name="declaration">The declaration, with the locator, the member names and the inline options as the form writes them.</param>
	/// <param name="values">The values of the form being bound, for a locator that names fields. A provider passes them on as parameters or encodes them.</param>
	IDataSource<Option> CreateDataSource(DataSource declaration, FormValues values);
}
