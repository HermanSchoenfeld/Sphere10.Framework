// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Application;

/// <summary>The <c>list</c> provider, whose rows are the options written inside the declaration of the source.</summary>
public class ListFormDataSourceProvider : IFormDataSourceProvider {

	/// <inheritdoc />
	public IDataSource<FormOption> CreateDataSource(FormDataSource declaration, FormValues values) => new ListDataSource<FormOption>(declaration.Options);
}
