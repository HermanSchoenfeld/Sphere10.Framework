// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Data.Workflow;

/// <summary>
/// Stands in for the state class of an instance whose file is opened for its record alone. The class of the state is known only once the
/// record has been read, and the state object in the file is neither read nor changed through this class.
/// </summary>
internal sealed class UnreadState {
}
