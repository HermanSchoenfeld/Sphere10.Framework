using System;
using System.Threading;
using System.Threading.Tasks;
using static Sphere10.Framework.Web.Notion.V1.ApiEndpoints;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class DatabasesClient : IDatabasesClient {
	private readonly IRestClient _client;

	public DatabasesClient(IRestClient client) => _client = client;

	public async Task<Database> RetrieveAsync(string databaseId, CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNullOrWhitespace(databaseId, nameof(databaseId));
		return await _client.GetAsync<Database>(DatabasesApiUrls.Retrieve(databaseId), cancellationToken: cancellationToken);
	}
}
