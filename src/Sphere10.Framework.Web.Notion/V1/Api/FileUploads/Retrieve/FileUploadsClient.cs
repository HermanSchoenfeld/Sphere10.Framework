using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class FileUploadsClient {
	public async Task<FileUpload> RetrieveAsync(
		RetrieveFileUploadRequest request,
		CancellationToken cancellationToken = default) {
		IRetrieveFileUploadPathParameters pathParameters = request;
		Guard.ArgumentNotNull(pathParameters, nameof(request));
		Guard.ArgumentNotNullOrWhitespace(pathParameters.FileUploadId, nameof(pathParameters.FileUploadId), "FileUploadId cannot be null or empty.");
		var endpoint = ApiEndpoints.FileUploadsApiUrls.Retrieve(pathParameters);
		return await _restClient.GetAsync<FileUpload>(
			endpoint,
			cancellationToken: cancellationToken
		);
	}
}
