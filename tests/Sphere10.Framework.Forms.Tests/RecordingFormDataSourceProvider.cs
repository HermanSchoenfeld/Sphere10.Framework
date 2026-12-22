// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Sphere10.Framework.Forms;
using Sphere10.Framework.Web.VisualRenderer;
using Sphere10.Framework.Web.VisualRenderer.Forms;
using File = System.IO.File;
using Section = Sphere10.Framework.Web.VisualRenderer.Forms.Section;

namespace Sphere10.Framework.Forms.Tests;

/// <summary>A data source provider that answers every declaration with the same rows and keeps what it was asked.</summary>
internal sealed class RecordingFormDataSourceProvider : IFormDataSourceProvider {
	private readonly Option[] _rows;

	/// <summary>Creates the provider.</summary>
	/// <param name="rows">The rows every source of the provider has.</param>
	public RecordingFormDataSourceProvider(params Option[] rows) => _rows = rows;

	/// <summary>The declarations the provider was asked for, in order.</summary>
	public List<DataSource> Declarations { get; } = new();

	/// <summary>A copy of the values that came with each request, in order.</summary>
	public List<FormValues> Values { get; } = new();

	/// <summary>Records the request and answers with the rows.</summary>
	/// <param name="declaration">The declaration asked for.</param>
	/// <param name="values">The values of the form being bound.</param>
	public IDataSource<Option> CreateDataSource(DataSource declaration, FormValues values) {
		// Copy the values, because the binder goes on using its own.
		Declarations.Add(declaration);
		Values.Add(new FormValues(values));
		return new ListDataSource<Option>(_rows);
	}
}
