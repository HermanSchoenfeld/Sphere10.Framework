using System;
using System.Threading;
using System.Threading.Tasks;
using static Sphere10.Framework.Web.Notion.V1.ApiEndpoints;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed partial class DatabasesClient : IDatabasesClient {
	public async Task<Database> CreateAsync(
		DatabasesCreateRequest databasesCreateParameters,
		CancellationToken cancellationToken = default) {
		var body = (IDatabasesCreateBodyParameters)databasesCreateParameters;
		Guard.ArgumentNotNull(body.Parent, nameof(body.Parent));
		return await _client.PostAsync<Database>(
			DatabasesApiUrls.Create,
			body,
			cancellationToken: cancellationToken
		);
	}
}
