# REST client

A JSON-over-HTTP client with typed GET, POST, PATCH and DELETE calls relative to a base URL, which can repeat failed requests under a retry policy.

`RestClient` creates one `HttpClient` on first use and logs each request and response at debug level through the `ILogger` it is given, naming the path only. Request bodies are serialized with Newtonsoft.Json using camel-case names and omitted nulls, unless the constructor receives other settings. Responses are deserialized with the settings passed to each call, or Newtonsoft.Json defaults. A response without a success status throws `InvalidOperationException` with the status code and body. Dispose the client to release its `HttpClient`. `ParseStreamAsync<T>` in [Extension methods](../Extensions/README.md) reads the responses.

```csharp
using Sphere10.Framework.Application;

using var client = new RestClient("https://api.example.com/v1") {
	RetryPolicy = new RestRetryPolicy(maxRetries: 4),
	RequestTimeout = TimeSpan.FromSeconds(30)
};
var order = await client.GetAsync<Order>("orders/42");
```

A request is sent once unless `RetryPolicy` is set. `RestRetryPolicy` repeats a rate-limited request (HTTP 429) whatever its method, and a server fault (500, 502, 503 or 504), a network error or a timeout only for GET, HEAD, OPTIONS, PUT and DELETE. It waits twice as long before each repetition, or as long as the server asks in `Retry-After`. `RequestTimeout` limits each attempt and fails it with a `TimeoutException`. Without it the limit is the HTTP client's own, which reports it as a cancellation. A body passed as `HttpContent` is read once, so such a request is never repeated.

A subclass adapts the client to an API by overriding `PrepareHttpRequestInternal` to add headers such as authorization, `BuildExceptionAsync` to raise the API's own errors, and `CreateHttpMessageHandler` to send through another HTTP pipeline. `SendAsync` sends a request to a full URL under the same policy and returns the raw response.

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`IRestClient`](IRestClient.cs) | interface | Typed `GetAsync`, `PostAsync`, `PatchAsync` and `DeleteAsync` with query parameters, headers, serializer settings and cancellation, declared in the `Sphere10.Framework` namespace |
| [`IRestRetryPolicy`](IRestRetryPolicy.cs) | interface | Decides whether a failed request is sent again and how long the client waits first |
| [`RestClient`](RestClient.cs) | class | Disposable `IRestClient` over a lazily created `HttpClient` with request logging, a retry policy, a time limit per attempt, and overridable request preparation, error mapping and HTTP pipeline |
| [`RestRetryPolicy`](RestRetryPolicy.cs) | class | `IRestRetryPolicy` with a limited number of repetitions, doubling waits with a random part, and the server's `Retry-After` |
