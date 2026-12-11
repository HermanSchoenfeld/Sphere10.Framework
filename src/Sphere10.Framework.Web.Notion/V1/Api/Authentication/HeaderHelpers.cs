using System;
using System.Collections.Generic;
using System.Text;

namespace Sphere10.Framework.Web.Notion.V1;

internal static class HeaderHelpers {

	/// <summary>
	/// The headers of a request that an OAuth client signs with its ID and secret. Its <c>Authorization</c> header replaces the bearer
	/// token of the transport for that request.
	/// </summary>
	/// <param name="basicAuth">The client's ID and secret, or null for no headers.</param>
	public static IDictionary<string, string> CreateBasicAuthHeaders(IBasicAuthenticationParameters basicAuth)
		=> basicAuth == null
			? null
			: new Dictionary<string, string> {
				["Authorization"] = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{basicAuth.ClientId}:{basicAuth.ClientSecret}"))
			};
}
