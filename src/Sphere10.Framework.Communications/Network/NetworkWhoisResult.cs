// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>The server, query and response text of one WHOIS lookup. <paramref name="IsLimited"/> says that the response was cut short.</summary>
public sealed record NetworkWhoisResult(string Server, string Query, string Response, bool IsLimited);
