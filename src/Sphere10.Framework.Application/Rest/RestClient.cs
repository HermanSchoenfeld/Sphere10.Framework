// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Net.Http;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Sphere10.Framework.Application;

/// <summary>
/// A JSON-over-HTTP client whose typed calls are relative to a base URL. It owns one <see cref="HttpClient"/>, which it creates on first
/// use and releases when disposed. It can repeat a failed request under a <see cref="IRestRetryPolicy"/> and limit the time of each
/// attempt.
/// </summary>
/// <remarks>
/// A subclass adds what its API needs: headers on every request (<see cref="PrepareHttpRequestInternal"/>), the API's own errors
/// (<see cref="BuildExceptionAsync"/>) and another HTTP pipeline (<see cref="CreateHttpMessageHandler"/>).
/// </remarks>
public class RestClient : IRestClient, IDisposable {

	private readonly ILogger _logger;
	private readonly object _synchronization = new();
	private HttpClient _httpClient;
	private bool _disposed;

	protected readonly JsonSerializerSettings _defaultSerializerSettings;

	/// <summary>Creates a client of the API at a base URL.</summary>
	/// <param name="baseUrl">The URL every call's address is relative to.</param>
	/// <param name="defaultSerializerSettings">The settings request bodies are written with, or null for camel-case names and omitted nulls.</param>
	/// <param name="logger">Receives each request, reply and repetition at debug level, or null for no logging.</param>
	public RestClient(string baseUrl, JsonSerializerSettings defaultSerializerSettings = null, ILogger logger = null) {
		Guard.ArgumentNotNull(baseUrl, nameof(baseUrl));
		BaseUrl = baseUrl;
		_logger = logger ?? new NoOpLogger();
		_defaultSerializerSettings
			= defaultSerializerSettings ??
			  new JsonSerializerSettings {
				  NullValueHandling = NullValueHandling.Ignore,
				  ContractResolver = new DefaultContractResolver {
					  NamingStrategy = new CamelCaseNamingStrategy()
				  }
			  };
	}

	/// <summary>The URL every call's address is relative to.</summary>
	public string BaseUrl { get; }

	/// <summary>Decides which failed requests are sent again. Null, the default, sends every request once.</summary>
	public IRestRetryPolicy RetryPolicy { get; set; }

	/// <summary>
	/// How long one attempt may take before it fails with a <see cref="TimeoutException"/>. Null, the default, leaves the limit to the
	/// HTTP client, which reports it as a cancellation.
	/// </summary>
	public TimeSpan? RequestTimeout { get; set; }

	/// <inheritdoc />
	public async Task<T> GetAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] T>(
		string urlPostfix,
		IEnumerable<KeyValuePair<string, string>> queryParams = null,
		IDictionary<string, string> headers = null,
		JsonSerializerSettings serializerSettings = null,
		CancellationToken cancellationToken = default) {
		using var response = await SendAsync(Tools.Url.Combine(BaseUrl, urlPostfix), HttpMethod.Get, queryParams, headers, cancellationToken: cancellationToken);
		return await response.ParseStreamAsync<T>(serializerSettings);
	}

	/// <inheritdoc />
	public async Task<T> PostAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] T>(
		string urlPostfix,
		object body,
		IEnumerable<KeyValuePair<string, string>> queryParams = null,
		IDictionary<string, string> headers = null,
		JsonSerializerSettings responseSerializerSettings = null,
		CancellationToken cancellationToken = default) {
		using var response = await SendWithBodyAsync(Tools.Url.Combine(BaseUrl, urlPostfix), HttpMethod.Post, body, queryParams, headers, cancellationToken);
		return await response.ParseStreamAsync<T>(responseSerializerSettings);
	}

	/// <inheritdoc />
	public async Task<T> PatchAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] T>(
		string urlPostfix,
		object body,
		IEnumerable<KeyValuePair<string, string>> queryParams = null,
		IDictionary<string, string> headers = null,
		JsonSerializerSettings responseSerializerSettings = null,
		CancellationToken cancellationToken = default) {
		using var response = await SendWithBodyAsync(Tools.Url.Combine(BaseUrl, urlPostfix), HttpMethod.Patch, body, queryParams, headers, cancellationToken);
		return await response.ParseStreamAsync<T>(responseSerializerSettings);
	}

	/// <inheritdoc />
	public async Task DeleteAsync(
		string urlPostfix,
		IEnumerable<KeyValuePair<string, string>> queryParams = null,
		IDictionary<string, string> headers = null,
		JsonSerializerSettings responseSerializerSettings = null,
		CancellationToken cancellationToken = default) {
		using var response = await SendAsync(Tools.Url.Combine(BaseUrl, urlPostfix), HttpMethod.Delete, queryParams, headers, null, cancellationToken);
	}

	/// <inheritdoc />
	public async Task<T> DeleteAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] T>(
		string urlPostfix,
		IEnumerable<KeyValuePair<string, string>> queryParams = null,
		IDictionary<string, string> headers = null,
		JsonSerializerSettings responseSerializerSettings = null,
		CancellationToken cancellationToken = default) {
		using var response = await SendAsync(Tools.Url.Combine(BaseUrl, urlPostfix), HttpMethod.Delete, queryParams, headers, null, cancellationToken);
		return await response.ParseStreamAsync<T>(responseSerializerSettings);
	}

	/// <summary>
	/// Sends a request to a full URL under the client's retry policy and returns the answer, which the caller disposes. An answer that
	/// reports an error is thrown as the exception <see cref="BuildExceptionAsync"/> makes of it.
	/// </summary>
	/// <param name="url">The full address.</param>
	/// <param name="httpMethod">The HTTP method.</param>
	/// <param name="queryParams">The query parameters, or null for none.</param>
	/// <param name="headers">The headers of this request, or null for none. Each replaces a header of the same name prepared for every request.</param>
	/// <param name="attachContent">
	/// Gives the request its body, or null for none. It runs for every attempt and must create the content anew, because a request and
	/// its content are sent once.
	/// </param>
	/// <param name="cancellationToken">Cancels the request and the waits between its attempts.</param>
	public Task<HttpResponseMessage> SendAsync(
		string url,
		HttpMethod httpMethod,
		IEnumerable<KeyValuePair<string, string>> queryParams = null,
		IDictionary<string, string> headers = null,
		Action<HttpRequestMessage> attachContent = null,
		CancellationToken cancellationToken = default)
		=> SendAsync(url, httpMethod, queryParams, headers, attachContent, RetryPolicy, cancellationToken);

	/// <summary>Releases the HTTP client, which cancels the requests it has not finished. The client cannot be used afterwards.</summary>
	public void Dispose() {
		HttpClient client;
		using (Tools.Threads.EnterLockScope(_synchronization)) {
			if (_disposed)
				return;
			_disposed = true;
			client = _httpClient;
			_httpClient = null;
		}
		// HttpClient cancels outstanding requests and releases its owned handler.
		client?.Dispose();
	}

	/// <summary>Prepares every request before the headers of the call are applied, such as its authorization. The default adds nothing.</summary>
	/// <param name="httpRequest">The request about to be sent.</param>
	protected virtual void PrepareHttpRequestInternal(HttpRequestMessage httpRequest) {
	}

	/// <summary>Makes the exception thrown for an answer that reports an error. The default names the status and quotes the answer.</summary>
	/// <param name="response">The answer, which the client disposes after this call.</param>
	protected virtual async Task<Exception> BuildExceptionAsync(HttpResponseMessage response)
		=> new InvalidOperationException($"Error: {response.StatusCode}{Environment.NewLine}{await response.Content.ReadAsStringAsync()}");

	/// <summary>
	/// Creates the handler that sends the requests, which the client owns from then on. The default is a new
	/// <see cref="HttpClientHandler"/>. A subclass returns a configured handler, or one that answers without a network.
	/// </summary>
	protected virtual HttpMessageHandler CreateHttpMessageHandler()
		=> new HttpClientHandler();

	/// <summary>Sends a POST or PATCH request with its body under the retry policy the body allows.</summary>
	/// <param name="url">The full address.</param>
	/// <param name="httpMethod">The HTTP method.</param>
	/// <param name="body">The object sent as JSON, HTTP content sent as it is, or null for a request without a body.</param>
	/// <param name="queryParams">The query parameters, or null for none.</param>
	/// <param name="headers">The headers of this request, or null for none.</param>
	/// <param name="cancellationToken">Cancels the request.</param>
	private Task<HttpResponseMessage> SendWithBodyAsync(
		string url,
		HttpMethod httpMethod,
		object body,
		IEnumerable<KeyValuePair<string, string>> queryParams,
		IDictionary<string, string> headers,
		CancellationToken cancellationToken) {
		// Content the caller made is read once, so such a request is sent once whatever the policy says.
		if (body is HttpContent content)
			return SendAsync(url, httpMethod, queryParams, headers, request => request.Content = content, null, cancellationToken);

		// An object is written anew for each attempt.
		if (body == null)
			return SendAsync(url, httpMethod, queryParams, headers, null, RetryPolicy, cancellationToken);
		var json = JsonConvert.SerializeObject(body, _defaultSerializerSettings);
		return SendAsync(url, httpMethod, queryParams, headers, request => request.Content = new StringContent(json, Encoding.UTF8, "application/json"), RetryPolicy, cancellationToken);
	}

	/// <summary>Sends a request, repeating it while the given policy asks for it.</summary>
	/// <param name="url">The full address.</param>
	/// <param name="httpMethod">The HTTP method.</param>
	/// <param name="queryParams">The query parameters, or null for none.</param>
	/// <param name="headers">The headers of this request, or null for none.</param>
	/// <param name="attachContent">Gives each attempt's request its body, or null for none.</param>
	/// <param name="retryPolicy">Decides the repetitions, or null to send once.</param>
	/// <param name="cancellationToken">Cancels the request and the waits between its attempts.</param>
	private async Task<HttpResponseMessage> SendAsync(
		string url,
		HttpMethod httpMethod,
		IEnumerable<KeyValuePair<string, string>> queryParams,
		IDictionary<string, string> headers,
		Action<HttpRequestMessage> attachContent,
		IRestRetryPolicy retryPolicy,
		CancellationToken cancellationToken) {
		// The client, the address and the time limit are the same for every attempt.
		var httpClient = EnsureHttpClient();
		url = queryParams == null ? url : Tools.Url.AddQueryString(url, queryParams);
		var timeout = RequestTimeout;

		for (var attempt = 0;; attempt++) {
			// A request is sent once, so each attempt builds its own. A header of the call replaces the one prepared for every request.
			using var httpRequest = new HttpRequestMessage(httpMethod, url);
			PrepareHttpRequestInternal(httpRequest);
			if (headers != null)
				foreach (var header in headers) {
					httpRequest.Headers.Remove(header.Key);
					httpRequest.Headers.Add(header.Key, header.Value);
				}
			attachContent?.Invoke(httpRequest);

			// Send it. Only the attempt's own time limit becomes a timeout, which a caller could not tell from their own cancellation.
			using var attemptCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
			if (timeout.HasValue)
				attemptCancellation.CancelAfter(timeout.Value);
			HttpResponseMessage response = null;
			Exception error = null;
			try {
				response = await httpClient.SendAsync(httpRequest, attemptCancellation.Token);
			} catch (OperationCanceledException cancellation) when (timeout.HasValue && attemptCancellation.IsCancellationRequested && !cancellationToken.IsCancellationRequested) {
				error = new TimeoutException($"No answer to {httpMethod} {httpRequest.RequestUri} within {timeout.Value.TotalSeconds:0.###} s.", cancellation);
			} catch (HttpRequestException networkError) {
				error = networkError;
			}

			// An answer that reports success is the result.
			if (response is { IsSuccessStatusCode: true })
				return response;

			// Any other outcome ends the call, unless the policy repeats the request.
			TimeSpan delay;
			using (response) {
				var repeat = retryPolicy != null && (error != null ? retryPolicy.ShouldRetry(httpRequest, error, attempt) : retryPolicy.ShouldRetry(httpRequest, response, attempt));
				if (!repeat) {
					if (error != null)
						ExceptionDispatchInfo.Throw(error);
					throw await BuildExceptionAsync(response);
				}
				delay = error != null ? retryPolicy.GetDelay(httpRequest, error, attempt) : retryPolicy.GetDelay(httpRequest, response, attempt);
			}

			// Wait as the policy asks. The path names the request, and its query and headers stay out of the log.
			var reason = error != null ? error.GetType().Name : $"HTTP {(int)response.StatusCode}";
			_logger.Debug($"Repeating {httpMethod} {httpRequest.RequestUri?.AbsolutePath} in {delay.TotalMilliseconds:0} ms after {reason} (repetition {attempt + 1})");
			await Task.Delay(delay, cancellationToken);
		}
	}

	/// <summary>Returns the HTTP client, creating it with its logging pipeline on first use.</summary>
	private HttpClient EnsureHttpClient() {
		using var scope = Tools.Threads.EnterLockScope(_synchronization);
		ObjectDisposedException.ThrowIf(_disposed, this);
		if (_httpClient == null) {
			var pipeline = new LoggingHandler(_logger, LogLevel.Debug) { InnerHandler = CreateHttpMessageHandler() };
			_httpClient = new HttpClient(pipeline);
			_httpClient.BaseAddress = new Uri(BaseUrl);
		}

		return _httpClient;
	}

	#region Inner Types

	/// <summary>Reports each request and its outcome to the client's logger, naming the path only.</summary>
	private class LoggingHandler : DelegatingHandler {
		private readonly ILogger _logger;
		private readonly LogLevel _logLevel;

		/// <summary>Creates the handler.</summary>
		/// <param name="logger">The logger to report to.</param>
		/// <param name="logLevel">The level of the reports.</param>
		public LoggingHandler(ILogger logger, LogLevel logLevel = LogLevel.Debug) {
			_logger = logger;
			_logLevel = logLevel;
		}

		/// <inheritdoc />
		protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) {
			var description = $"{request.Method} {request.RequestUri?.AbsolutePath}";
			_logger.Log(_logLevel, $"Request: {description}");
			try {
				var response = await base.SendAsync(request, cancellationToken);
				_logger.Log(_logLevel, $"Response: {description} {(int)response.StatusCode}");
				return response;
			} catch (Exception ex) {
				_logger.Log(_logLevel, $"Request failed: {description} ({ex.GetType().Name})");
				throw;
			}
		}
	}

	#endregion
}
