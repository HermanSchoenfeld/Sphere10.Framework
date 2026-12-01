// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Net;

namespace Sphere10.Framework.Communications;

/// <summary>The host name, aliases and addresses that <c>Tools.Network.ResolveHostAsync</c> returns for a host.</summary>
public sealed record NetworkDnsResult(string HostName, string[] Aliases, IPAddress[] Addresses);
