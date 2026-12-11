// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Diagnostics.CodeAnalysis;

namespace Sphere10.Framework.Communications;

/// <summary>
/// Names the subtype that <see cref="JsonSubTypeConverter"/> reads a JSON object as when its discriminator is missing or has a value
/// that no <see cref="JsonSubTypeAttribute"/> lists, so that a value added to an API later does not fail the read.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface, Inherited = false)]
public sealed class JsonFallbackSubTypeAttribute : Attribute {

	/// <summary>Declares the fallback subtype.</summary>
	/// <param name="subType">The type an object with an unlisted discriminator is read as.</param>
	public JsonFallbackSubTypeAttribute(
		[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] Type subType)
		=> SubType = subType;

	/// <summary>The type an object with an unlisted discriminator is read as.</summary>
	[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)]
	public Type SubType { get; }
}
