// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>What the page of a <see cref="VisualRendererDocument"/> posted to an address below the document.</summary>
/// <param name="RelativePath">The path below <see cref="VisualRendererDocument.BaseUrl"/>, unescaped and without the query, such as <c>form-submit</c>.</param>
/// <param name="ContentType">The content type the page named with its parameters, such as the boundary of a multipart post, or null when it named none.</param>
/// <param name="Content">The bytes that were posted.</param>
public sealed record VisualRendererPost(string RelativePath, string ContentType, ReadOnlyMemory<byte> Content);
