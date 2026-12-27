// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>
/// Takes what the page of a <see cref="VisualRendererDocument"/> posts to an address below the document, such as a form the person
/// filled in. A document without a receiver refuses every post.
/// </summary>
/// <remarks>
/// A view asks the receiver on a thread-pool thread, and may ask for two posts at once. The page is the host's own, drawn from what the
/// host gave the renderer, but what it posts is what a person typed: the receiver checks it as it would check any input.
/// </remarks>
public interface IVisualPostReceiver {

	/// <summary>Takes one post and answers it.</summary>
	/// <param name="post">The path below the document, the content type and the bytes.</param>
	/// <param name="cancellationToken">Ends the wait when the view is going away.</param>
	/// <returns>The answer the page gets, or null for a path the receiver does not take, which the page is told is not found.</returns>
	Task<VisualRendererResponse> ReceiveAsync(VisualRendererPost post, CancellationToken cancellationToken);
}
