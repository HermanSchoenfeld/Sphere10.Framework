// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Sends the file upload calls of the Notion API through a REST client.</summary>
public sealed class FileUploadsClient : IFileUploadsClient {

	private readonly IRestClient _client;

	/// <summary>Creates the client of the file upload endpoints.</summary>
	/// <param name="client">The REST client that sends the requests, usually a <see cref="NotionClient"/>.</param>
	public FileUploadsClient(IRestClient client) {
		Guard.ArgumentNotNull(client, nameof(client));
		_client = client;
	}

	/// <inheritdoc />
	public Task<FileUpload> CreateAsync(CreateFileUploadRequest fileUploadObjectRequest, CancellationToken cancellationToken = default) {
		// The request is the body.
		Guard.ArgumentNotNull(fileUploadObjectRequest, nameof(fileUploadObjectRequest));
		return _client.PostAsync<FileUpload>("/v1/file_uploads", fileUploadObjectRequest, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<FileUpload> SendAsync(SendFileUploadRequest sendFileUploadRequest, CancellationToken cancellationToken = default) {
		// The upload is named in the address, and a part number is a whole number from 1 to 1000.
		Guard.ArgumentNotNull(sendFileUploadRequest, nameof(sendFileUploadRequest));
		Guard.ArgumentNotNullOrWhitespace(sendFileUploadRequest.FileUploadId, nameof(sendFileUploadRequest.FileUploadId));
		if (sendFileUploadRequest.PartNumber != null) {
			Guard.Argument(int.TryParse(sendFileUploadRequest.PartNumber, out var partNumber), nameof(sendFileUploadRequest.PartNumber), "PartNumber must be a number.");
			Guard.ArgumentInRange(partNumber, 1, 1000, nameof(sendFileUploadRequest.PartNumber), "PartNumber must be between 1 and 1000.");
		}

		// The file travels as a form part, followed by its part number when the upload has several parts.
		var fileContent = new StreamContent(sendFileUploadRequest.File.Data);
		fileContent.Headers.ContentType = new MediaTypeHeaderValue(sendFileUploadRequest.File.ContentType);
		var form = new MultipartFormDataContent { { fileContent, "file", sendFileUploadRequest.File.FileName } };
		if (!string.IsNullOrEmpty(sendFileUploadRequest.PartNumber))
			form.Add(new StringContent(sendFileUploadRequest.PartNumber), "part_number");
		return _client.PostAsync<FileUpload>($"/v1/file_uploads/{sendFileUploadRequest.FileUploadId}/send", form, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<FileUpload> CompleteAsync(CompleteFileUploadRequest completeFileUploadRequest, CancellationToken cancellationToken = default) {
		// The upload is named in the address, and the call has no body.
		Guard.ArgumentNotNull(completeFileUploadRequest, nameof(completeFileUploadRequest));
		Guard.ArgumentNotNullOrEmpty(completeFileUploadRequest.FileUploadId, nameof(completeFileUploadRequest.FileUploadId), "FileUploadId cannot be null or empty.");
		return _client.PostAsync<FileUpload>($"/v1/file_uploads/{completeFileUploadRequest.FileUploadId}/complete", body: null, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<ListFileUploadsResponse> ListAsync(ListFileUploadsRequest request, CancellationToken cancellationToken = default) {
		// The page and the status are chosen in the query string. A parameter without a value is left out of the address.
		Guard.ArgumentNotNull(request, nameof(request));
		var query = new Dictionary<string, string> {
			["page_size"] = request.PageSize?.ToString(),
			["start_cursor"] = request.StartCursor,
			["status"] = request.Status
		};
		return _client.GetAsync<ListFileUploadsResponse>("/v1/file_uploads", query, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<FileUpload> RetrieveAsync(RetrieveFileUploadRequest request, CancellationToken cancellationToken = default) {
		// The upload is named in the address.
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrWhitespace(request.FileUploadId, nameof(request.FileUploadId), "FileUploadId cannot be null or empty.");
		return _client.GetAsync<FileUpload>($"/v1/file_uploads/{request.FileUploadId}", cancellationToken: cancellationToken);
	}
}
