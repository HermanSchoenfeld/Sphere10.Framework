// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// The content that <see cref="IFileUploadsClient.SendAsync"/> sends to a file upload, which is a whole file or one numbered part of a
/// file that is sent in several parts. <see cref="Create"/> makes one.
/// </summary>
public class SendFileUploadRequest {

	/// <summary>Creates an empty request. Callers use <see cref="Create"/>, which fills it.</summary>
	private SendFileUploadRequest() {
	}

	/// <summary>The file, or the part of it, that is sent as binary content.</summary>
	public FileData File { get; private set; }

	/// <summary>
	/// The number of this part, for an upload in several parts that sends a file larger than 20 MB. It is a whole number from 1 to
	/// 1000 written as text. Null for an upload in a single part.
	/// </summary>
	public string PartNumber { get; private set; }

	/// <summary>The ID of the upload, as creating the upload returned it.</summary>
	public string FileUploadId { get; private set; }

	/// <summary>Makes the request that sends a file, or one part of it, to an upload.</summary>
	/// <param name="fileUploadId">The ID of the upload, as creating the upload returned it.</param>
	/// <param name="file">The file, or the part of it, to send.</param>
	/// <param name="partNumber">The number of this part from 1 to 1000 as text, or null for an upload in a single part.</param>
	/// <returns>The request.</returns>
	public static SendFileUploadRequest Create(string fileUploadId, FileData file, string partNumber = null)
		=> new SendFileUploadRequest {
			FileUploadId = fileUploadId,
			File = file,
			PartNumber = partNumber
		};
}
