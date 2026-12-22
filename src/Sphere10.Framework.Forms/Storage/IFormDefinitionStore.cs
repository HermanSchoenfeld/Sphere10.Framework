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
/// Where form definitions are kept by name. Single definitions are read and written through the repository members, and listing
/// goes through a data source, because a repository has no query of its own. A host chooses the implementation, which is memory
/// for tests, a folder of files for a small host, or the product's database.
/// </summary>
public interface IFormDefinitionStore : IRepository<Form, string> {

	/// <summary>A data source over the definitions the store holds when it is called.</summary>
	IDataSource<Form> GetDefinitions();
}
