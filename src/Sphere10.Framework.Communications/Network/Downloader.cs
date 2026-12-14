// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Sphere10.Framework;

namespace Tools.Web;

/// <summary>Downloads what an address serves into a file.</summary>
/// <remarks>
/// Only a successful answer is written. A server that answers with an error status (a storage service's 404 for a file that is gone, for
/// example) sends a body that describes the error, and writing it would store that description as the file. Such an answer throws an
/// <see cref="HttpRequestException"/> that carries the status, and the destination file is left as it was.
/// </remarks>
public static class Downloader {

	/// <summary>Downloads what <paramref name="url"/> serves into <paramref name="destPath"/>, replacing the file's content.</summary>
	/// <exception cref="HttpRequestException">The server answered with a status that is not a success.</exception>
	public static void DownloadFile(string url, string destPath, out string mimeType, bool verifySSLCert = true)
		=> mimeType = Task.ExecuteSyncOverAsync(() => DownloadFileAsync(url, destPath, verifySSLCert));

	/// <summary>Downloads what <paramref name="url"/> serves into <paramref name="destPath"/>, replacing the file's content.</summary>
	/// <returns>The media type of the content, or null when the server named none.</returns>
	/// <exception cref="HttpRequestException">The server answered with a status that is not a success.</exception>
	public static async Task<string> DownloadFileAsync(string url, string destPath, bool verifySSLCert = true, CancellationToken cancellationToken = default) {
		using var httpClientHandler = new HttpClientHandler();
		if (!verifySSLCert)
			httpClientHandler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true;
		using var client = new HttpClient(httpClientHandler);
		client.DefaultRequestHeaders.Clear();
		client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "none");
		using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
		if (!response.IsSuccessStatusCode)
			throw new HttpRequestException($"The server answered {(int)response.StatusCode} ({response.ReasonPhrase}) instead of the file.", null, response.StatusCode);
		var mimeType = response.Content.Headers.ContentType?.MediaType;
		await using var stream = await response.Content.ReadAsStreamAsync().WithCancellationToken(cancellationToken);
		await using var fileStream = new FileStream(destPath, FileMode.Create);
		await stream.CopyToAsync(fileStream, cancellationToken);
		return mimeType;
	}

	public static bool TryParseFilenameFromUrl(string url, out string filename) {
		if (!Uri.TryCreate(url, UriKind.RelativeOrAbsolute, out var uri)) {
			filename = default;
			return false;
		}

		filename = Path.GetFileName(uri.LocalPath);
		return true;
	}

	public static string ParseFilenameFromUrl(string url) {
		if (!TryParseFilenameFromUrl(url, out var filename))
			throw new FormatException($"Url did not have a detectable filename. Url: {url}");
		return filename;
	}
}

