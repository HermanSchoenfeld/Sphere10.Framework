// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>
/// Where <see cref="FormDesignerScreen"/> keeps the forms it designs. A product implements it over its own storage, such as a table of
/// its database, and decides there what a form must satisfy to be stored.
/// </summary>
/// <remarks>The designer calls both members on a worker thread, so a store may block while it reads and writes.</remarks>
public interface IFormDesignStore {

	/// <summary>
	/// Stores a design: one without a <see cref="FormDesign.Key"/> is created, and one with a key replaces the design stored under it.
	/// </summary>
	/// <param name="design">The design as the designer holds it.</param>
	/// <param name="cancellationToken">Ends the save.</param>
	/// <returns>
	/// The design as it is now stored, with its key and with whatever the store changed, such as a trimmed name. A design the store refuses
	/// is an error result that says every reason, and nothing is stored.
	/// </returns>
	Task<Result<FormDesign>> SaveAsync(FormDesign design, CancellationToken cancellationToken);

	/// <summary>Reads a stored design again, for the designer's Revert command.</summary>
	/// <param name="design">The design as the designer last saved or read it, which has a <see cref="FormDesign.Key"/>.</param>
	/// <param name="cancellationToken">Ends the read.</param>
	/// <returns>The design as it is stored now, or null when it is no longer stored.</returns>
	Task<FormDesign> FetchAsync(FormDesign design, CancellationToken cancellationToken);
}
