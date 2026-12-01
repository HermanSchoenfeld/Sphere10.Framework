// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Sphere10.Framework.Windows.Files;
using Sphere10.Framework.Windows;
using Sphere10.Framework;

namespace Tools;

public static partial class Windows {

	/// <summary>Windows file resource operations, including named alternate data streams.</summary>
	public static class Files {
		/// <summary>Creates a fresh on-demand inspection service without opening an inspected file.</summary>
		public static WindowsFileInspectionService CreateInspectionService() => new WindowsFileInspectionService();

		/// <summary>Reads a bounded slice without materializing the complete file. EOF returns the available suffix.</summary>
		public static Task<byte[]> ReadFileRangeAsync(string filePath, long offset, int count, CancellationToken cancellationToken = default)
			=> ReadFileRangeCoreAsync(filePath, offset, count, null, null, cancellationToken);

		/// <summary>
		/// Reads a bounded slice of a file revision the caller inspected earlier. A file whose length or last write time differs from the
		/// expected ones is rejected before any offset is interpreted.
		/// </summary>
		public static Task<byte[]> ReadFileRangeAsync(string filePath, long offset, int count, long expectedLength, DateTime expectedLastWriteUtc,
			CancellationToken cancellationToken = default) => ReadFileRangeCoreAsync(filePath, offset, count, expectedLength, expectedLastWriteUtc, cancellationToken);

		public static WindowsFileInspection Inspect(string filePath) => new WindowsFileInspectionService().Inspect(filePath);

		public static Task<WindowsFileInspection> InspectAsync(string filePath, CancellationToken cancellationToken = default)
			=> new WindowsFileInspectionService().InspectAsync(filePath, cancellationToken);

		public static WindowsAlternateStreamInfo[] GetAlternateStreams(string filePath) => WindowsFile.GetAlternateStreams(filePath);

		public static Task<WindowsAlternateStreamInfo[]> GetAlternateStreamsAsync(string filePath, CancellationToken cancellationToken = default)
			=> WindowsFile.GetAlternateStreamsAsync(filePath, cancellationToken);

		public static FileStream OpenAlternateStream(string filePath, string streamName, FileMode mode, FileAccess access)
			=> WindowsFile.OpenAlternateStream(filePath, streamName, mode, access);

		public static void DeleteAlternateStream(string filePath, string streamName) => WindowsFile.DeleteAlternateStream(filePath, streamName);

		public static Task DeleteAlternateStreamAsync(string filePath, string streamName, CancellationToken cancellationToken = default)
			=> WindowsFile.DeleteAlternateStreamAsync(filePath, streamName, cancellationToken);

		public static Task<byte[]> ReadAlternateStreamAsync(string filePath, string streamName, int maximumBytes, CancellationToken cancellationToken = default) => Task.Run(async () => {
			Debug.AssertNotMainThread();
			Guard.Argument(maximumBytes > 0, nameof(maximumBytes), "Specify a positive byte limit.");
			cancellationToken.ThrowIfCancellationRequested();
			await using var stream = OpenAlternateStream(filePath, streamName, FileMode.Open, FileAccess.Read);
			Guard.Ensure(stream.Length <= maximumBytes, "The stream is larger than the requested read limit.");
			var bytes = new byte[checked((int)stream.Length)];
			await stream.ReadExactlyAsync(bytes, cancellationToken).ConfigureAwait(false);
			return bytes;
		}, cancellationToken);

		public static Task WriteAlternateStreamAsync(string filePath, string streamName, byte[] data, bool createNew, CancellationToken cancellationToken = default) => Task.Run(async () => {
			Debug.AssertNotMainThread();
			Guard.ArgumentNotNull(data, nameof(data));
			cancellationToken.ThrowIfCancellationRequested();
			await using var stream = OpenAlternateStream(filePath, streamName, createNew ? FileMode.CreateNew : FileMode.Truncate, FileAccess.Write);
			await stream.WriteAsync(data, cancellationToken).ConfigureAwait(false);
			await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
		}, cancellationToken);

		private static Task<byte[]> ReadFileRangeCoreAsync(string filePath, long offset, int count, long? expectedLength, DateTime? expectedLastWriteUtc,
			CancellationToken cancellationToken) {
			Guard.ArgumentNotNullOrEmpty(filePath, nameof(filePath));
			Guard.ArgumentGTE(offset, 0, nameof(offset));
			Guard.ArgumentInRange(count, 1, 1048576, nameof(count));
			return Task.Run(async () => {
				Debug.AssertNotMainThread();
				await using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
				if (expectedLength.HasValue)
					Guard.Ensure(stream.Length == expectedLength.Value && File.GetLastWriteTimeUtc(filePath) == expectedLastWriteUtc,
						"The file changed after it was inspected. Refresh before reading captured offsets.");
				Guard.ArgumentLTE(offset, stream.Length, nameof(offset));
				stream.Position = offset;
				var bytes = new byte[(int)Math.Min(count, stream.Length - offset)];
				await stream.ReadExactlyAsync(bytes, cancellationToken).ConfigureAwait(false);
				return bytes;
			}, cancellationToken);
		}
	}
}
