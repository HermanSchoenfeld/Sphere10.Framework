# Processes and Threads

Lists, opens, inspects and controls Windows processes and threads, tied to verified process and thread instances.

`Tools.Windows.Processes` is the entry point. It lists processes, opens a `WindowsProcess`, captures a `ProcessIdentity`, runs identity-checked commands, sends console signals and window messages, and creates the data source, suspension owner and worker host of this domain. A `ProcessIdentity` pairs a PID with the process start time read through an owned handle, so a reused PID is detected. `WindowsProcess` owns a process handle and reads counters, threads, modules, command line, environment block, token, job membership and mitigation policies. Its `OpenReadHandle` gives a caller an own handle with query and memory-read access after the same identity check, with `GetTargetPointerSize`, `IsReadable` and `HasSignaledExit` for code that inspects memory with it. `Tools.Windows.Threads` reads and controls one `ThreadIdentity`, including priority, priority boost, suspend and resume counts and the Wait Chain Traversal sample. `ProcessSchedulingService` reads and sets primary-group affinity and default CPU Sets on a creation-time-verified handle.

`ProcessSuspensionService` owns the suspend increments it adds and resumes only those. Register one per application, call `ReleaseAllAsync` during application shutdown, and dispose it. `WindowsProcessDataSource` is a read-only process inventory that loads once and pages the detached rows. It derives `AsyncListDataSource` from the [core data sources](../../Sphere10.Framework/DataSource/README.md).

Console signals run in an isolated child process of the application. `ProcessSignalService` starts the application again with a worker argument through `WindowsProcessWorkerHost`, so the application calls `ProcessSignalService.TryRunWorker(args, out exitCode)` (or `Tools.Windows.Processes.TryRunSignalWorker`) at the start of `Main` and exits when it returns true. `WindowsProcessWorkerSession` owns such a child with bounded stdout and stderr and asynchronous termination, and an application hosts workers of its own through the same two types.

For a persistent request/response helper, set `WindowsProcessWorkerSessionOptions.RedirectStandardInput` and use `WriteLineAsync` with `ReadLineAsync`. Writes enforce a character limit and reject embedded line breaks. The caller serializes requests and supplies its cancellation deadline. Disposal terminates the owned process and exposes `TerminationConfirmed` before a replacement is started. The [media session](../Windowing/README.md) uses this transport with its own early worker dispatch and typed protocol.

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`AttachToCommandPromptScope`](AttachToCommandPromptScope.cs) | struct | Scope that attaches the process to the foreground `cmd` or PowerShell console, or to a given shell's, and frees it on disposal, posting Enter to restore the prompt. It stays unattached, without a fault, when the console cannot be attached, and clears the prompt on the console's own screen buffer, so a redirected standard output does not affect it |
| [`ProcessCommandService`](ProcessCommandService.cs) | static class | Runs an action against a `Process` only after rechecking that the PID still has the expected start time |
| [`ProcessIdentity`](ProcessIdentity.cs) | struct | Record struct of a PID and its start time, captured through an owned handle to detect PID reuse |
| [`ProcessSchedulingService`](ProcessSchedulingService.cs) | static class | Reads and sets process affinity masks and default CPU Sets on a verified retained handle |
| [`Tools.Windows.Processes`](ProcessSignaler.cs) | static class | `Tools.Windows.Processes` entry point for process discovery, handles, identities, commands, signals, scheduling and service factories |
| [`ProcessSignalService`](ProcessSignalService.cs) | static class | Sends CTRL+C or CTRL+BREAK to a verified console process from an isolated worker process |
| [`ProcessSuspensionService`](ProcessSuspensionService.cs) | class | Application-owned suspension of verified processes that resumes only its own thread increments and releases them all at shutdown |
| [`ThreadIdentity`](ThreadIdentity.cs) | struct | Record struct of a thread ID and start time within a `ProcessIdentity` |
| [`Tools.Windows.Threads`](ThreadUtil.cs) | static class | `Tools.Windows.Threads` reads, wait chains, priority, priority boost, suspend and resume of one verified thread |
| [`WindowsCpuSet`](WindowsCpuSet.cs) | record | One system CPU Set with group, logical processor, core, efficiency class and parked and allocation flags |
| [`WindowsJobAccountingInfo`](WindowsJobAccountingInfo.cs) | record | Job object CPU times, page faults and process counts |
| [`WindowsModuleInfo`](WindowsModuleInfo.cs) | record | One loader-listed module with path, base and size, plus optional PE header details of its mapped image |
| [`WindowsProcess`](WindowsProcess.cs) | class | Disposable owner of a process handle that reads counters, threads, modules, command line, environment, token, job and mitigations, and opens identity-checked read handles |
| [`WindowsProcessCounters`](WindowsProcessCounters.cs) | record | Raw CPU time, IO bytes, memory, page faults, handles, session and priority of one process, with unavailable values as null |
| [`WindowsProcessDataSource`](WindowsProcessDataSource.cs) | class | Read-only process inventory data source with cached searchable, sortable pages |
| [`WindowsProcessEnvironmentVariable`](WindowsProcessEnvironmentVariable.cs) | record | One name and value from another process's environment block |
| [`WindowsProcessInfo`](WindowsProcessInfo.cs) | record | Toolhelp process row: PID, parent PID, executable name and thread count |
| [`WindowsProcessInventoryEntry`](WindowsProcessInventoryEntry.cs) | record | Detached inventory row with executable path, raw counters, capture times and read errors |
| [`WindowsProcessJobInfo`](WindowsProcessJobInfo.cs) | record | Whether a process is in a job, with accounting only when a job handle is available |
| [`WindowsProcessMetadata`](WindowsProcessMetadata.cs) | record | On-demand architecture, user and integrity SIDs and mitigation policies of a process |
| [`WindowsProcessMitigation`](WindowsProcessMitigation.cs) | record | One mitigation policy's native flags or the error that made it unavailable |
| [`WindowsProcessScheduling`](WindowsProcessScheduling.cs) | record | Affinity masks, default CPU Set IDs and available CPU Sets of a process, with availability text |
| [`WindowsProcessSuspension`](WindowsProcessSuspension.cs) | record | One suspension owned by `ProcessSuspensionService`, with the suspended thread identities |
| [`WindowsProcessSuspensionRelease`](WindowsProcessSuspensionRelease.cs) | record | Result of resuming an owned suspension: released count, remaining threads and errors |
| [`WindowsProcessTokenInfo`](WindowsProcessTokenInfo.cs) | record | Process token SIDs, session, elevation, groups, privileges, restriction, AppContainer and virtualization state |
| [`WindowsProcessWorkerHost`](WindowsProcessWorkerHost.cs) | class | Builds argument-safe `ProcessStartInfo` to relaunch the application, or a given host, as an isolated worker |
| [`WindowsProcessWorkerSession`](WindowsProcessWorkerSession.cs) | class | Async-disposable owner of one worker process with bounded line reads, optional line writes, captured stderr and confirmed termination |
| [`WindowsProcessWorkerSessionOptions`](WindowsProcessWorkerSessionOptions.cs) | class | Termination and stderr-drain timeouts, stderr size limit, descendant-kill setting and optional redirected input |
| [`WindowsThreadInfo`](WindowsThreadInfo.cs) | record | One thread's state, wait reason, priorities, CPU time, cycles, start time and start address |
| [`WindowsThreadWaitChain`](WindowsThreadWaitChain.cs) | record | One Wait Chain Traversal sample with nodes, cycle detection and truncation |
| [`WindowsThreadWaitChainNode`](WindowsThreadWaitChainNode.cs) | record | One wait-chain node: object type, status, name and thread details |
| [`WindowsTokenGroup`](WindowsTokenGroup.cs) | record | One token group SID with its attribute flags |
| [`WindowsTokenPrivilege`](WindowsTokenPrivilege.cs) | record | One token privilege name, LUID and attribute flags |
