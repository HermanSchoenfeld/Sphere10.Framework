// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using System.Threading;
using Newtonsoft.Json;

namespace Sphere10.Framework;

public interface IRestClient {
	Task<T> GetAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] T>(
		string uri,
		IDictionary<string, string> queryParams = null,
		IDictionary<string, string> headers = null,
		JsonSerializerSettings serializerSettings = null,
		CancellationToken cancellationToken = default);

	Task<T> PostAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] T>(
		string uri,
		object body,
		IDictionary<string, string> queryParams = null,
		IDictionary<string, string> headers = null,
		JsonSerializerSettings responseSerializerSettings = null,
		CancellationToken cancellationToken = default);

	Task<T> PatchAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] T>(
		string uri,
		object body,
		IDictionary<string, string> queryParams = null,
		IDictionary<string, string> headers = null,
		JsonSerializerSettings responseSerializerSettings = null,
		CancellationToken cancellationToken = default);

	Task DeleteAsync(
		string uri,
		IDictionary<string, string> queryParams = null,
		IDictionary<string, string> headers = null,
		JsonSerializerSettings responseSerializerSettings = null,
		CancellationToken cancellationToken = default);
}

