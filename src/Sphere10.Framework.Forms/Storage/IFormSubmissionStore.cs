// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>
/// Where accepted submissions are kept by their identity. Single submissions are read and written through the repository members,
/// and listing goes through a data source, because a repository has no query of its own.
/// </summary>
public interface IFormSubmissionStore : IRepository<FormSubmission, Guid> {

	/// <summary>A data source over the submissions of one form that the store holds when it is called.</summary>
	/// <param name="formName">The name of the form's definition.</param>
	IDataSource<FormSubmission> GetSubmissions(string formName);
}
