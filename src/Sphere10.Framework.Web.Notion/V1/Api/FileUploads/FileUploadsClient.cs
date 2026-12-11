namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class FileUploadsClient : IFileUploadsClient {
	private readonly IRestClient _restClient;

	public FileUploadsClient(IRestClient restClient) => _restClient = restClient;
}
