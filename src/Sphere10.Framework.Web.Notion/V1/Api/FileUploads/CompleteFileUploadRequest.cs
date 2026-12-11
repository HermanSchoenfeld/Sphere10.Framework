// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Names the upload in several parts that <see cref="IFileUploadsClient.CompleteAsync"/> completes.</summary>
public class CompleteFileUploadRequest {

	/// <summary>The ID of the upload.</summary>
	public string FileUploadId { get; set; }
}
