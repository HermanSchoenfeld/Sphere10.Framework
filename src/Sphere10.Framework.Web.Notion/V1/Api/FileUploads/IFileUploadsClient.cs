// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// The file uploads of the integration, which bring a file into the workspace. An upload is created, its content is sent in one part
/// or in several, and an upload in several parts is then completed.
/// </summary>
public interface IFileUploadsClient {

	/// <summary>Starts the upload of a file to the workspace.</summary>
	/// <param name="fileUploadObjectRequest">How the file is sent, and the name, type, number of parts or public address that this way of sending needs.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The new upload, whose ID the later calls name.</returns>
	Task<FileUpload> CreateAsync(CreateFileUploadRequest fileUploadObjectRequest, CancellationToken cancellationToken = default);

	/// <summary>Sends the content of a file, or one part of it, to an upload that <see cref="CreateAsync"/> started.</summary>
	/// <param name="sendFileUploadRequest">The upload, the file and, for an upload in several parts, the number of the part.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The upload after the content was received.</returns>
	Task<FileUpload> SendAsync(SendFileUploadRequest sendFileUploadRequest, CancellationToken cancellationToken = default);

	/// <summary>Completes an upload in several parts after all of its parts were sent.</summary>
	/// <param name="completeFileUploadRequest">The upload to complete.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The completed upload.</returns>
	Task<FileUpload> CompleteAsync(CompleteFileUploadRequest completeFileUploadRequest, CancellationToken cancellationToken = default);

	/// <summary>Lists the uploads of the integration, the most recent first, a page at a time.</summary>
	/// <param name="request">The status to list, where the page starts and how many uploads it holds.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>A page of uploads.</returns>
	Task<ListFileUploadsResponse> ListAsync(ListFileUploadsRequest request, CancellationToken cancellationToken = default);

	/// <summary>Fetches one upload.</summary>
	/// <param name="request">The upload to fetch.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The upload with its status.</returns>
	Task<FileUpload> RetrieveAsync(RetrieveFileUploadRequest request, CancellationToken cancellationToken = default);
}
