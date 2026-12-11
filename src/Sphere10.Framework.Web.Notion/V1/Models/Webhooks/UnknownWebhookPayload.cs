namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// Fallback payload type for webhook events with an unrecognized "type" value.
/// The raw type string is accessible via <see cref="WebhookPayload.Type"/>.
/// </summary>
public class UnknownWebhookPayload : WebhookPayload {
}
