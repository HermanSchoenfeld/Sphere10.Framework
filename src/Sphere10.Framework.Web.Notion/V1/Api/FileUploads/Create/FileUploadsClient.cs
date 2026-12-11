using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class FileUploadsClient {
	public async Task<FileUpload> CreateAsync(
		CreateFileUploadRequest fileUploadObjectRequest,
		CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(fileUploadObjectRequest, nameof(fileUploadObjectRequest));
		ICreateFileUploadBodyParameters body = fileUploadObjectRequest;
		return await _restClient.PostAsync<FileUpload>(
			ApiEndpoints.FileUploadsApiUrls.Create(),
			body,
			cancellationToken: cancellationToken
		);
	}
}
