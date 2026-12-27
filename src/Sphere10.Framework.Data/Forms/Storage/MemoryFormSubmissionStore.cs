// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>A submission store that keeps its submissions in memory, for tests.</summary>
/// <remarks>It is not synchronized. A host that shares one across threads wraps it in a <c>SynchronizedRepository</c>.</remarks>
public class MemoryFormSubmissionStore : DictionaryRepositoryAdapter<FormSubmission, Guid>, IFormSubmissionStore {
	private readonly Dictionary<Guid, FormSubmission> _submissions;

	/// <summary>Creates an empty store.</summary>
	public MemoryFormSubmissionStore()
		: this(new Dictionary<Guid, FormSubmission>()) {
	}

	/// <summary>Creates the store over the dictionary it keeps, which it needs for listing.</summary>
	/// <param name="submissions">The dictionary the submissions are kept in.</param>
	private MemoryFormSubmissionStore(Dictionary<Guid, FormSubmission> submissions)
		: base(submissions, submission => submission.ID)
		=> _submissions = submissions;

	/// <inheritdoc />
	public IDataSource<FormSubmission> GetSubmissions(string formName)
		=> new ListDataSource<FormSubmission>(
			_submissions.Values.Where(submission => submission.FormName == formName).OrderBy(submission => submission.SubmittedUtc).ToArray()
		);
}
