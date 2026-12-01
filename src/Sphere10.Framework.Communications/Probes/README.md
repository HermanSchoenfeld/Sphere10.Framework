# Probes

Network probes as [data sources](../../Sphere10.Framework/DataSource/README.md): a ping, a route trace, a TCP port scan and a WHOIS lookup whose results are rows that arrive while the probe runs.

Each probe is one small source derived from `NetworkProbeDataSourceBase<TResult>`, a [SteppedDataSourceBase<TResult>](../../Sphere10.Framework/DataSource/SteppedDataSourceBase.cs) that adds the host lookup the probes share. Every refresh runs one step of the probe, such as one echo request, one hop, one batch of ports or one WHOIS server, and publishes every result found so far, so a bound grid shows results as they arrive. The steps repeat on `RefreshInterval` while the source is enabled. A derived probe overrides `RunStepAsync` and `HasMoreSteps` and takes its inputs in its constructor.

A probe is one run, and a new run is a new source. `StartAsync` runs the first step at once and admits the following ones. `Cancel` ends the run and keeps what it found. `Finished` completes when the run has ended and its last results are published, and it faults with the error of a step that failed. Reading or paging a probe never contacts anything. `Results` holds every result in the order the steps found them. Dispose the probe when its results are no longer shown.

```csharp
using Sphere10.Framework.Communications;

// Four echo requests, one a second. Results can be read or bound to a grid while the ping runs.
await using var ping = new PingDataSource("example.com", 4, TimeSpan.FromSeconds(2));
ping.Changed += () => Console.WriteLine($"{ping.Results.Length} of {ping.Count} sent");
await ping.StartAsync();
await ping.Finished;
foreach (var reply in ping.Results)
	Console.WriteLine($"{reply.Sequence}: {reply.Address} {reply.Status} {reply.RoundTripMilliseconds} ms");
```

```csharp
using Sphere10.Framework.Communications;

// Scan the well-known ports, 64 at a time, and stop after ten seconds with whatever was found.
await using var scan = new PortScanDataSource("192.0.2.10", Enumerable.Range(1, 1024).ToArray(), TimeSpan.FromSeconds(1));
await scan.StartAsync();
await Task.WhenAny(scan.Finished, Task.Delay(TimeSpan.FromSeconds(10)));
scan.Cancel();
Console.WriteLine($"{scan.OpenPorts} open of {scan.ScannedPorts} scanned");
```

`PingDataSource` sends one request every `RefreshInterval`, one second unless changed. The other probes run their steps one after another, `SteppedDataSourceBase<TResult>.MinimumStepInterval` apart. `PortScanDataSource` lists open ports, or every port when `includeUnopened` is set, and counts every port by its outcome either way. `WhoisDataSource` asks the server each answer refers to, as `Tools.Network.FindNextWhoisServer` decides, and its `AskServerAsync` hook is where a test supplies answers without a network.

The single operations the probes are built from, such as `PingAsync`, `ProbeTcpPortAsync` and `ReadWhoisAsync`, are in `Tools.Network` of the [Network](../Network/README.md) domain, with the `NetworkPortProbeResult` and `NetworkWhoisResult` records two of the probes return.

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`NetworkPingReply`](NetworkPingReply.cs) | record | What came of one echo request: its number, time, answering address, status and round trip. |
| [`NetworkProbeDataSourceBase<TResult>`](NetworkProbeDataSourceBase.cs) | abstract class | `SteppedDataSourceBase<TResult>` for a network probe, with the host lookup the probes share. |
| [`NetworkRouteHop`](NetworkRouteHop.cs) | record | One hop of a traced route: the address and name that answered, whether it is the destination, and the round trip. |
| [`PingDataSource`](PingDataSource.cs) | class | Pings a host a number of times, one echo request per step. |
| [`PortScanDataSource`](PortScanDataSource.cs) | class | Tries a host's TCP ports 64 at a time, lists the open ones and counts the rest. |
| [`TracerouteDataSource`](TracerouteDataSource.cs) | class | Traces the route to a host, one hop per step, until the destination answers. |
| [`WhoisDataSource`](WhoisDataSource.cs) | class | Looks up a WHOIS record by asking one server per step along the referrals. |
