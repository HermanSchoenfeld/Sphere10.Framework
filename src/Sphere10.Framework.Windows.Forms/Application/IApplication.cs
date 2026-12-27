// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Threading;
using System.Threading.Tasks;
using Sphere10.Framework.Application.UI;
using SharedUI = global::Sphere10.Framework.Application.UI;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>The native application aggregate over the existing block manager and screen host.</summary>
public interface IApplication : SharedUI.IApplication<IApplicationPlugin, IApplicationScreenHost>,
	IApplicationCommandProvider<IApplicationMenu, IApplicationMenuItem> {
	IBlockManager BlockManager { get; }

	new IApplicationBlock[] Blocks { get; }

	/// <summary>
	/// Registers a screen with one of the application's blocks while the application runs, for a screen that is known only then,
	/// such as one per table of the database in use. The registration's stored settings are restored first, as startup restores
	/// those of the registrations a block declares, so Options lists it and a screen opened from it finds its settings.
	/// </summary>
	/// <remarks>
	/// Call it on the UI thread. A block that holds several registrations of one screen type needs a stable key on each: a
	/// registration that would leave its type without, and one whose key the block already holds, is refused before the block
	/// takes it. A registration whose stored settings could not be restored, because the read failed or was cancelled, is
	/// removed again, so the block holds either the whole registration or none of it. Remove one with the block's
	/// <see cref="SharedUI.IApplicationBlock.RemoveScreenDefinition"/>; its stored settings stay for when it is registered again.
	/// </remarks>
	Task AddScreenDefinitionAsync(IApplicationBlock block, SharedUI.ApplicationScreenDefinition definition, CancellationToken cancellationToken = default);

	#region Base Interface Bridges

	SharedUI.IApplicationBlock[] SharedUI.IApplication.Blocks => Blocks;

	#endregion

}
