// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace Sphere10.Framework.Data.Forms;

/// <summary>
/// The options an address returns as a JSON array of objects. Two named members of each object become the option's value and
/// text, and every member becomes a column of the row that a repeater's template may use.
/// </summary>
public class UrlFormOptionDataSource : AsyncListDataSource<Option> {

	// One client for every source, so that fetching options holds no sockets open after the call, whose connections are renewed, so that a
	// host that runs for long follows a change of address.
	private static readonly HttpClient Client = new(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) });

	/// <summary>The member read as an option's value when the declaration names none.</summary>
	public const string DefaultValueField = "value";

	/// <summary>The member read as an option's text when the declaration names none.</summary>
	public const string DefaultTextField = "text";

	/// <summary>Creates the source.</summary>
	/// <param name="address">The address that returns the array.</param>
	/// <param name="valueField">The member that holds an option's value, or null for <see cref="DefaultValueField"/>.</param>
	/// <param name="textField">The member that holds an option's text, or null for <see cref="DefaultTextField"/>.</param>
	public UrlFormOptionDataSource(string address, string valueField = null, string textField = null) {
		Guard.ArgumentNotNullOrWhitespace(address, nameof(address));
		Address = address;
		ValueField = string.IsNullOrWhiteSpace(valueField) ? DefaultValueField : valueField;
		TextField = string.IsNullOrWhiteSpace(textField) ? DefaultTextField : textField;
	}

	/// <summary>The address that returns the array.</summary>
	public string Address { get; }

	/// <summary>The member of a row that holds an option's value.</summary>
	public string ValueField { get; }

	/// <summary>The member of a row that holds an option's text.</summary>
	public string TextField { get; }

	/// <summary>Downloads the rows and reads each as an option.</summary>
	/// <param name="cancellationToken">Cancels the download.</param>
	protected override async Task<IEnumerable<Option>> FetchAsync(CancellationToken cancellationToken) {
		// Anything in the array that is not an object is not a row.
		var rows = await DownloadAsync(cancellationToken);
		return rows
			.OfType<JObject>()
			.Select(row => new Option((string)row[ValueField], (string)row[TextField]) {
				Data = row.Properties().ToDictionary(member => member.Name, member => member.Value.Type == JTokenType.Null ? null : member.Value.ToString())
			})
			.ToArray();
	}

	/// <summary>Downloads the JSON array from the address.</summary>
	/// <param name="cancellationToken">Cancels the download.</param>
	/// <exception cref="HttpRequestException">The address cannot be reached or does not answer with success.</exception>
	protected virtual async Task<JArray> DownloadAsync(CancellationToken cancellationToken) {
		// The address is complete, so the call adds nothing to it.
		using var response = await Client.GetAsync(Address, cancellationToken);
		response.EnsureSuccessStatusCode();
		return JArray.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
	}
}
