// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>
/// The <c>url</c> provider, whose rows are the objects of the JSON array an address returns. The declaration's <c>valueField</c>
/// and <c>textField</c> name the two members to read. A <c>{FieldID}</c> token in the address is replaced by that field's value,
/// encoded for an address.
/// </summary>
public class UrlFormDataSourceProvider : IFormDataSourceProvider {

	/// <inheritdoc />
	public IDataSource<Option> CreateDataSource(DataSource declaration, FormValues values) {
		// Put the values into the address encoded, so that a value can never change what the address means. Only the form's values are
		// its tokens.
		var address = new StringFormatter(new ActionTokenResolver(token => values.TryGetValue(token, out var value) ? Uri.EscapeDataString(value ?? string.Empty) : null))
			.Format(declaration.Source ?? string.Empty);
		return new UrlFormOptionDataSource(address, declaration.ValueField, declaration.TextField);
	}
}
