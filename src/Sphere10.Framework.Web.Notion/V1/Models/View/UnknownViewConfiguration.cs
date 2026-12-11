// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The configuration of a view whose layout this library does not know. Its members are in <see cref="ViewConfiguration.AdditionalData"/>.</summary>
public class UnknownViewConfiguration : ViewConfiguration {

	/// <inheritdoc />
	public override string Type => "unknown";
}
