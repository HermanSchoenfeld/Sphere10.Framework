// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace Sphere10.Framework;

/// <summary>
/// A JSON-over-HTTP client whose calls are relative to a base URL. Each call sends one request, with the query parameters and headers
/// it is given, and reads the reply as the requested type.
/// </summary>
/// <remarks>A query parameter may repeat its name, and one without a value is left out of the address.</remarks>
public interface IRestClient {

	/// <summary>Sends a GET request and reads the reply.</summary>
	/// <typeparam name="T">The type the reply is read as.</typeparam>
	/// <param name="uri">The address, relative to the base URL.</param>
	/// <param name="queryParams">The query parameters, or null for none.</param>
	/// <param name="headers">The headers of this request, or null for none.</param>
	/// <param name="serializerSettings">The settings the reply is read with, or null for the defaults.</param>
	/// <param name="cancellationToken">Cancels the request.</param>
	Task<T> GetAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] T>(
		string uri,
		IEnumerable<KeyValuePair<string, string>> queryParams = null,
		IDictionary<string, string> headers = null,
		JsonSerializerSettings serializerSettings = null,
		CancellationToken cancellationToken = default);

	/// <summary>Sends a POST request and reads the reply.</summary>
	/// <typeparam name="T">The type the reply is read as.</typeparam>
	/// <param name="uri">The address, relative to the base URL.</param>
	/// <param name="body">The object sent as JSON, HTTP content sent as it is, or null for a request without a body.</param>
	/// <param name="queryParams">The query parameters, or null for none.</param>
	/// <param name="headers">The headers of this request, or null for none.</param>
	/// <param name="responseSerializerSettings">The settings the reply is read with, or null for the defaults.</param>
	/// <param name="cancellationToken">Cancels the request.</param>
	Task<T> PostAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] T>(
		string uri,
		object body,
		IEnumerable<KeyValuePair<string, string>> queryParams = null,
		IDictionary<string, string> headers = null,
		JsonSerializerSettings responseSerializerSettings = null,
		CancellationToken cancellationToken = default);

	/// <summary>Sends a PATCH request and reads the reply.</summary>
	/// <typeparam name="T">The type the reply is read as.</typeparam>
	/// <param name="uri">The address, relative to the base URL.</param>
	/// <param name="body">The object sent as JSON, HTTP content sent as it is, or null for a request without a body.</param>
	/// <param name="queryParams">The query parameters, or null for none.</param>
	/// <param name="headers">The headers of this request, or null for none.</param>
	/// <param name="responseSerializerSettings">The settings the reply is read with, or null for the defaults.</param>
	/// <param name="cancellationToken">Cancels the request.</param>
	Task<T> PatchAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] T>(
		string uri,
		object body,
		IEnumerable<KeyValuePair<string, string>> queryParams = null,
		IDictionary<string, string> headers = null,
		JsonSerializerSettings responseSerializerSettings = null,
		CancellationToken cancellationToken = default);

	/// <summary>Sends a DELETE request and ignores what the reply holds.</summary>
	/// <param name="uri">The address, relative to the base URL.</param>
	/// <param name="queryParams">The query parameters, or null for none.</param>
	/// <param name="headers">The headers of this request, or null for none.</param>
	/// <param name="responseSerializerSettings">Not used, because the reply is not read.</param>
	/// <param name="cancellationToken">Cancels the request.</param>
	Task DeleteAsync(
		string uri,
		IEnumerable<KeyValuePair<string, string>> queryParams = null,
		IDictionary<string, string> headers = null,
		JsonSerializerSettings responseSerializerSettings = null,
		CancellationToken cancellationToken = default);

	/// <summary>Sends a DELETE request and reads the reply.</summary>
	/// <typeparam name="T">The type the reply is read as.</typeparam>
	/// <param name="uri">The address, relative to the base URL.</param>
	/// <param name="queryParams">The query parameters, or null for none.</param>
	/// <param name="headers">The headers of this request, or null for none.</param>
	/// <param name="responseSerializerSettings">The settings the reply is read with, or null for the defaults.</param>
	/// <param name="cancellationToken">Cancels the request.</param>
	Task<T> DeleteAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] T>(
		string uri,
		IEnumerable<KeyValuePair<string, string>> queryParams = null,
		IDictionary<string, string> headers = null,
		JsonSerializerSettings responseSerializerSettings = null,
		CancellationToken cancellationToken = default);
}
