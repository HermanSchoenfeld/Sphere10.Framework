using System;

namespace Sphere10.Framework.Web.Notion.V1;

public static class BasicAuthParamValidator {
	public static void Validate(IBasicAuthenticationParameters basicAuthParams) {
		Guard.ArgumentNotNull(basicAuthParams, nameof(basicAuthParams));
		Guard.ArgumentNotNullOrWhitespace(basicAuthParams.ClientId, nameof(basicAuthParams.ClientId), "ClientId must be provided.");
		Guard.ArgumentNotNullOrWhitespace(basicAuthParams.ClientSecret, nameof(basicAuthParams.ClientSecret), "ClientSecret must be provided.");
	}
}
