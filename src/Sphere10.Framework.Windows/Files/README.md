# Files

Provides Windows file operations beyond the BCL: alternate data streams, stream-preserving copies, bounded range reads, file inspection with signature checks and long Unicode paths.

`Tools.Windows.Files` is the entry point. It lists, opens, reads, writes and deletes named `$DATA` streams, reads bounded file ranges and creates the inspection service of this domain. `ReadFileRangeAsync` reads at most 1 MiB from an offset; its second overload takes the length and last write time that the caller recorded when it inspected the file, and rejects a file that changed since. `WindowsFileInspectionService` reads a file's size, SHA-256, version resources and embedded Authenticode signature without UI or network retrieval.

`WindowsFile` copies a file with all its streams through `CopyFileEx` with progress and cancellation, and `WindowsVolume` reads and relabels a volume. `UnicodeNamedFile`, `UnicodeNamedDirectory` and `UnicodePath` are older static helpers that use `\\?\` paths to pass the `MAX_PATH` limit. Drive and disk inventories are in the [Storage](../Storage/README.md) domain.

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`Tools.Windows.Files`](FileUtil.cs) | static class | `Tools.Windows.Files` facade for alternate data streams, bounded range reads and file inspection |
| [`SafeFileHandle`](SafeFileHandle.cs) | class | Safe handle that closes a Win32 file handle with `CloseHandle` |
| [`SafeFindHandle`](SafeFindHandle.cs) | class | Safe handle that closes a `FindFirstFile` search handle with `FindClose` |
| [`UnicodeNamedDirectory`](UnicodeNamedDirectory.cs) | class | Static create, delete, exists and listing operations on directories through `\\?\` long paths |
| [`UnicodeNamedFile`](UnicodeNamedFile.cs) | class | Static create, delete, copy and exists operations on files through `\\?\` long paths |
| [`UnicodePath`](UnicodePath.cs) | class | Static full-path resolution and existence check for long Unicode paths |
| [`WindowsAlternateStreamInfo`](WindowsAlternateStreamInfo.cs) | record | One named `$DATA` stream of a file with its length |
| [`WindowsFile`](WindowsFile.cs) | static class | Copies a file with all its streams, with progress and cancellation, and lists, opens and deletes alternate streams |
| [`WindowsFileCopyProgress`](WindowsFileCopyProgress.cs) | struct | Record struct with total and transferred bytes across all streams of a copy |
| [`WindowsFileInspection`](WindowsFileInspection.cs) | class | Result of a file inspection: size, write time, SHA-256, version resources, trust status and signer certificate details |
| [`WindowsFileInspectionService`](WindowsFileInspectionService.cs) | class | Inspects a local file's hash, version information and embedded Authenticode signature |
| [`WindowsVolume`](WindowsVolume.cs) | static class | Reads a volume's type, format, label and capacity and changes its label after checking the expected current label |
| [`WindowsVolumeInfo`](WindowsVolumeInfo.cs) | record | Volume root, drive type, ready state, format, label and capacity |

### AlternateDataStreams

`AlternateDataStreamDataSource` is a [`PollingDataSource`](../../Sphere10.Framework/DataSource/README.md) over the named streams of one file, with create, update, delete, preview and export. Call `LoadFileAsync` to select the file, and the previous inventory stays readable until the new one is listed. Native stream operations go through `Tools.Windows.Files`. A subclass can route them elsewhere by overriding the protected `GetAlternateStreamsAsync`, `OpenAlternateStream`, `ReadAlternateStreamAsync`, `WriteAlternateStreamAsync` and `DeleteAlternateStreamAsync` hooks. Override `Logger` to record committed changes.

| Type | Kind | Purpose |
|---|---|---|
| [`AlternateDataStreamContent`](AlternateDataStreams/AlternateDataStreamContent.cs) | static class | Decodes and encodes stream text with BOM detection and renders bounded text or hex previews of stream bytes |
| [`AlternateDataStreamDataSource`](AlternateDataStreams/AlternateDataStreamDataSource.cs) | class | CRUD data source over one file's named streams, with byte reads, previews and export to a regular file |
| [`AlternateDataStreamEntry`](AlternateDataStreams/AlternateDataStreamEntry.cs) | class | Editable stream row with name, length, text or raw bytes and the baseline bytes that writes verify |
