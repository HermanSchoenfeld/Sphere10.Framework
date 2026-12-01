// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>
/// A decoded TLS ClientHello with its versions, server names, application protocols, the number of its cipher suites and its extension
/// types, as <c>Tools.Network.TryDecodeTlsClientHello</c> returns it.
/// </summary>
public sealed record TlsClientHello(ushort RecordVersion, ushort LegacyClientVersion, ushort[] SupportedVersions, string[] ServerNames,
	string[] ApplicationProtocols, int CipherSuiteCount, ushort[] ExtensionTypes);
