# Windows process inspection

WindowsProcess owns a handle tied to one process generation. Explicit native
operations use captured PID/creation time and run on workers; synchronous cores
assert that they are not on the main thread. Stale identities are not replaced
with the current occupant of a recycled PID.

## Tokens and mitigations

GetTokenInformationAsync preserves user/owner/groups/privileges and adds
restricted SIDs, capabilities, AppContainer/LPAC, UI access, mandatory policy,
virtualization and sandbox indicators. Optional classes are queried independently;
unsupported fields stay unavailable with per-field issues.

GetMitigationsAsync exposes raw policy flags, DEP permanence and per-policy
errors. Optional process metadata reuses this implementation. These are native
flags, not a combined security score.

## Modules

GetModulesAsync keeps inexpensive loader inventory behavior.
GetModulesWithDetailsAsync explicitly reads mapped PE headers, capped at 32,768
modules, 64 KiB per image and 16 MiB aggregate reads. PEReader consumes bounded
native memory; no target assembly is loaded. Per-module failures preserve
independent rows and availability.

Additional fields describe PE machine/characteristics, CLR flags, mapping type
and native/IL/mixed classification. AnyCPU does not establish runtime architecture.
Loader inventory does not discover unlisted manual maps or data-file loads.
File trust/version remains the existing file-inspection owner's responsibility.

## An own read handle

OpenReadHandle() opens a new handle with query and memory-read access after
verifying that the PID still names the same process generation; the caller
disposes it. GetTargetPointerSize(handle) returns 4 or 8 and rejects a native
64-bit target from a 32-bit inspector. IsReadable(region) tells whether a
VirtualQueryEx region is committed and readable, and HasSignaledExit(handle)
reads liveness from the handle's signaled state. An application builds its own
memory inspection on these members; the library itself reads only the
environment block of another process.

## Page fault counter

WindowsProcessCounters.PageFaultCount is a cumulative counter,
including soft faults. Consumers should use their existing shared baseline
for rates and preserve missing/reset/PID-reuse behavior.

## Validation

WindowsProcessInspectionTests checks token/policy availability and mapped
kernel32 headers against the test process itself.

Primary references:

- [Token classes](https://learn.microsoft.com/windows/win32/api/winnt/ne-winnt-token_information_class)
- [Mitigations](https://learn.microsoft.com/windows/win32/api/processthreadsapi/nf-processthreadsapi-getprocessmitigationpolicy)
- [VirtualQueryEx](https://learn.microsoft.com/windows/win32/api/memoryapi/nf-memoryapi-virtualqueryex)
