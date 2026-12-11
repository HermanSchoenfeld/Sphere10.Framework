// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// Base class for all Notion webhook event payloads.
/// Discriminated on the "type" field; unknown types deserialize as <see cref="UnknownWebhookPayload"/>.
/// </summary>
[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(CommentCreatedWebhookPayload), WebhookEventType.CommentCreatedValue)]
[JsonSubType(typeof(CommentUpdatedWebhookPayload), WebhookEventType.CommentUpdatedValue)]
[JsonSubType(typeof(CommentDeletedWebhookPayload), WebhookEventType.CommentDeletedValue)]
[JsonSubType(typeof(DataSourceContentUpdatedWebhookPayload), WebhookEventType.DataSourceContentUpdatedValue)]
[JsonSubType(typeof(DataSourceCreatedWebhookPayload), WebhookEventType.DataSourceCreatedValue)]
[JsonSubType(typeof(DataSourceDeletedWebhookPayload), WebhookEventType.DataSourceDeletedValue)]
[JsonSubType(typeof(DataSourceMovedWebhookPayload), WebhookEventType.DataSourceMovedValue)]
[JsonSubType(typeof(DataSourceSchemaUpdatedWebhookPayload), WebhookEventType.DataSourceSchemaUpdatedValue)]
[JsonSubType(typeof(DataSourceUndeletedWebhookPayload), WebhookEventType.DataSourceUndeletedValue)]
[JsonSubType(typeof(DatabaseContentUpdatedWebhookPayload), WebhookEventType.DatabaseContentUpdatedValue)]
[JsonSubType(typeof(DatabaseCreatedWebhookPayload), WebhookEventType.DatabaseCreatedValue)]
[JsonSubType(typeof(DatabaseDeletedWebhookPayload), WebhookEventType.DatabaseDeletedValue)]
[JsonSubType(typeof(DatabaseMovedWebhookPayload), WebhookEventType.DatabaseMovedValue)]
[JsonSubType(typeof(DatabaseSchemaUpdatedWebhookPayload), WebhookEventType.DatabaseSchemaUpdatedValue)]
[JsonSubType(typeof(DatabaseUndeletedWebhookPayload), WebhookEventType.DatabaseUndeletedValue)]
[JsonSubType(typeof(FileUploadCompletedWebhookPayload), WebhookEventType.FileUploadCompletedValue)]
[JsonSubType(typeof(FileUploadCreatedWebhookPayload), WebhookEventType.FileUploadCreatedValue)]
[JsonSubType(typeof(FileUploadExpiredWebhookPayload), WebhookEventType.FileUploadExpiredValue)]
[JsonSubType(typeof(FileUploadUploadFailedWebhookPayload), WebhookEventType.FileUploadUploadFailedValue)]
[JsonSubType(typeof(PageContentUpdatedWebhookPayload), WebhookEventType.PageContentUpdatedValue)]
[JsonSubType(typeof(PageCreatedWebhookPayload), WebhookEventType.PageCreatedValue)]
[JsonSubType(typeof(PageDeletedWebhookPayload), WebhookEventType.PageDeletedValue)]
[JsonSubType(typeof(PageLockedWebhookPayload), WebhookEventType.PageLockedValue)]
[JsonSubType(typeof(PageMovedWebhookPayload), WebhookEventType.PageMovedValue)]
[JsonSubType(typeof(PagePropertiesUpdatedWebhookPayload), WebhookEventType.PagePropertiesUpdatedValue)]
[JsonSubType(typeof(PageTranscriptionBlockTranscriptDeletedWebhookPayload), WebhookEventType.PageTranscriptionBlockTranscriptDeletedValue)]
[JsonSubType(typeof(PageUndeletedWebhookPayload), WebhookEventType.PageUndeletedValue)]
[JsonSubType(typeof(PageUnlockedWebhookPayload), WebhookEventType.PageUnlockedValue)]
[JsonSubType(typeof(ViewCreatedWebhookPayload), WebhookEventType.ViewCreatedValue)]
[JsonSubType(typeof(ViewDeletedWebhookPayload), WebhookEventType.ViewDeletedValue)]
[JsonSubType(typeof(ViewUpdatedWebhookPayload), WebhookEventType.ViewUpdatedValue)]
[JsonFallbackSubType(typeof(UnknownWebhookPayload))]
public abstract class WebhookPayload {
	/// <summary>
	/// Unique identifier for this webhook event.
	/// </summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	/// <summary>
	/// ISO 8601 timestamp of when the event occurred.
	/// </summary>
	[JsonProperty("timestamp")]
	public string Timestamp { get; set; }

	/// <summary>
	/// The ID of the workspace where the event originated.
	/// </summary>
	[JsonProperty("workspace_id")]
	public string WorkspaceId { get; set; }

	/// <summary>
	/// The name of the workspace where the event originated.
	/// </summary>
	[JsonProperty("workspace_name")]
	public string WorkspaceName { get; set; }

	/// <summary>
	/// The ID of the webhook subscription.
	/// </summary>
	[JsonProperty("subscription_id")]
	public string SubscriptionId { get; set; }

	/// <summary>
	/// The ID of the integration the subscription is set up with.
	/// </summary>
	[JsonProperty("integration_id")]
	public string IntegrationId { get; set; }

	/// <summary>
	/// The users or bots that performed the action.
	/// </summary>
	[JsonProperty("authors")]
	public List<WebhookAuthor> Authors { get; set; }

	/// <summary>
	/// The delivery attempt number (1–8) of the current event delivery.
	/// </summary>
	[JsonProperty("attempt_number")]
	public int AttemptNumber { get; set; }

	/// <summary>
	/// The Notion API version used to render this webhook event's shape.
	/// </summary>
	[JsonProperty("api_version")]
	public string ApiVersion { get; set; }

	/// <summary>
	/// The users or bots who own the bot connection and have access to the webhook's entity.
	/// Only present for public integrations.
	/// </summary>
	[JsonProperty("accessible_by")]
	public List<WebhookAuthor> AccessibleBy { get; set; }

	/// <summary>
	/// The type of webhook event.
	/// </summary>
	[JsonProperty("type")]
	public virtual WebhookEventType Type { get; set; }
}
