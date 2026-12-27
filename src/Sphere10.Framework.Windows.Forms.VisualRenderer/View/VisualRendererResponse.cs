// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>What a <see cref="VisualRendererDocument"/> answers to a request of the browser: the status, and the content with its type when there is any.</summary>
/// <param name="StatusCode">The HTTP status, which is 200 when the content was found.</param>
/// <param name="ReasonPhrase">The words of the status, such as <c>OK</c> or <c>Not Found</c>.</param>
/// <param name="ContentType">The content type the browser is told, or null when there is no content.</param>
/// <param name="Content">The bytes, which are empty when there is no content.</param>
public sealed record VisualRendererResponse(int StatusCode, string ReasonPhrase, string ContentType, ReadOnlyMemory<byte> Content) {

	/// <summary>Whether the content was found.</summary>
	public bool IsSuccess => StatusCode == 200;
}
