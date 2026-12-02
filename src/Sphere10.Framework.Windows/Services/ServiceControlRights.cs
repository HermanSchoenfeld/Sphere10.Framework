// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Windows.Services;

/// <summary>What Windows lets the calling account do to one service. An elevated process does not have every right on every service, and an
/// ordinary one has some rights on some, such as the per-user services of its own session.</summary>
[Flags]
public enum ServiceControlRights {
	/// <summary>No control right.</summary>
	None = 0,

	/// <summary>The service may be started.</summary>
	Start = 1,

	/// <summary>The service may be stopped.</summary>
	Stop = 2,

	/// <summary>The service may be paused and continued.</summary>
	PauseAndContinue = 4,

	/// <summary>The service's configuration, such as its start mode, may be changed.</summary>
	ChangeConfiguration = 8
}
