using System;
using System.Threading;
using System.Threading.Tasks;
using static Sphere10.Framework.Web.Notion.V1.ApiEndpoints;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class DatabasesClient {
	public async Task<Database> UpdateAsync(DatabasesUpdateRequest databasesUpdateRequest, CancellationToken cancellationToken = default) {
		IDatabasesUpdateBodyParameters body = databasesUpdateRequest;
		Guard.ArgumentNotNull(body, nameof(databasesUpdateRequest));
		Guard.ArgumentNotNullOrEmpty(databasesUpdateRequest.DatabaseId, nameof(databasesUpdateRequest.DatabaseId));
		var path = DatabasesApiUrls.Update(databasesUpdateRequest.DatabaseId);
		return await _client.PatchAsync<Database>(
			path,
			body,
			cancellationToken: cancellationToken
		);
	}
}
