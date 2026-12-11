// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The new tokens that Notion returns for a refresh token, with the bot and the workspace they are for.</summary>
public class RefreshTokenResponse {

	/// <summary>The new token that authenticates requests to the Notion API.</summary>
	[JsonProperty("access_token")]
	public string AccessToken { get; set; }

	/// <summary>The new refresh token, which refreshes the access token when it expires.</summary>
	[JsonProperty("refresh_token")]
	public string RefreshToken { get; set; }

	/// <summary>The ID of the bot that stands for the integration with this access token.</summary>
	[JsonProperty("bot_id")]
	public string BotId { get; set; }

	/// <summary>The ID of the page that was duplicated from the integration's template, or null when no template was duplicated.</summary>
	[JsonProperty("duplicated_template_id")]
	public string DuplicatedTemplateId { get; set; }

	/// <summary>The owner of the integration, which is always the workspace.</summary>
	[JsonProperty("owner")]
	public Owner Owner { get; set; }

	/// <summary>The address of the icon of the workspace, or null when the workspace has no icon.</summary>
	[JsonProperty("workspace_icon")]
	public string WorkspaceIcon { get; set; }

	/// <summary>The name of the workspace that the integration is connected to.</summary>
	[JsonProperty("workspace_name")]
	public string WorkspaceName { get; set; }

	/// <summary>The ID of the workspace that the integration is connected to.</summary>
	[JsonProperty("workspace_id")]
	public string WorkspaceId { get; set; }
}
