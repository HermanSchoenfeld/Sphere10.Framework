// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Sphere10.Framework.Application;

// The named registrations are in Sphere10.Framework.Data, with their namespaces unchanged, so that the forms module there can use them. An
// assembly built against an earlier Sphere10.Framework.Application finds them through these forwards.
[assembly: TypeForwardedTo(typeof(INamedLookup<>))]
[assembly: TypeForwardedTo(typeof(NamedLookup<>))]
[assembly: TypeForwardedTo(typeof(NamedLookupInfo))]
[assembly: TypeForwardedTo(typeof(IServiceCollectionNamedRegistrationsExtensions))]
[assembly: TypeForwardedTo(typeof(IServiceProviderNamedRegistrationsExtensions))]
