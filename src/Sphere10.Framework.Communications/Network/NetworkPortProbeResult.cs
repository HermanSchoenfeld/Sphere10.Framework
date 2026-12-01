// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>The result of one TCP connection attempt.</summary>
/// <param name="Port">The port that was tried.</param>
/// <param name="State">Whether the port accepted, refused or did not answer.</param>
/// <param name="ElapsedMilliseconds">How long the attempt took.</param>
/// <param name="Detail">The network error when the attempt neither connected nor was refused, and empty otherwise.</param>
public sealed record NetworkPortProbeResult(int Port, NetworkPortState State, double ElapsedMilliseconds, string Detail);
