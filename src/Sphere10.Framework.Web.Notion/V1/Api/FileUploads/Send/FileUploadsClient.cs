using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class FileUploadsClient {
	public async Task<FileUpload> SendAsync(
		SendFileUploadRequest sendFileUploadRequest,
		CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(sendFileUploadRequest, nameof(sendFileUploadRequest));
		Guard.ArgumentNotNullOrWhitespace(sendFileUploadRequest.FileUploadId, nameof(sendFileUploadRequest.FileUploadId));
		if (sendFileUploadRequest.PartNumber != null) {
			Guard.Argument(int.TryParse(sendFileUploadRequest.PartNumber, out var partNumber), nameof(sendFileUploadRequest.PartNumber), "PartNumber must be a number.");
			Guard.ArgumentInRange(partNumber, 1, 1000, nameof(sendFileUploadRequest.PartNumber), "PartNumber must be between 1 and 1000.");
		}
		var path = ApiEndpoints.FileUploadsApiUrls.Send(sendFileUploadRequest.FileUploadId);

		// The file travels as a form part, followed by its part number when the upload has several parts.
		ISendFileUploadFormDataParameters formData = sendFileUploadRequest;
		var fileContent = new StreamContent(formData.File.Data);
		fileContent.Headers.ContentType = new MediaTypeHeaderValue(formData.File.ContentType);
		var form = new MultipartFormDataContent { { fileContent, "file", formData.File.FileName } };
		if (!string.IsNullOrEmpty(formData.PartNumber))
			form.Add(new StringContent(formData.PartNumber), "part_number");
		return await _restClient.PostAsync<FileUpload>(path, form, cancellationToken: cancellationToken);
	}
}
