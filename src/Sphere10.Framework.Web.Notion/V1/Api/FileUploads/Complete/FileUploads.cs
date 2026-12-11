using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class FileUploadsClient {
	public async Task<FileUpload> CompleteAsync(
		CompleteFileUploadRequest completeFileUploadRequest,
		CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(completeFileUploadRequest, nameof(completeFileUploadRequest));
		Guard.ArgumentNotNullOrEmpty(completeFileUploadRequest.FileUploadId, nameof(completeFileUploadRequest.FileUploadId), "FileUploadId cannot be null or empty.");
		var path = ApiEndpoints.FileUploadsApiUrls.Complete(completeFileUploadRequest.FileUploadId);
		return await _restClient.PostAsync<FileUpload>(
			path,
			body: null,
			cancellationToken: cancellationToken
		);
	}
}
