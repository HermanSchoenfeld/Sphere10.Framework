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
/// Names one subtype of a base class or interface that <see cref="JsonSubTypeConverter"/> reads, and the value of the discriminator
/// member that selects it. Put one on the base type for each subtype.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface, AllowMultiple = true, Inherited = false)]
public sealed class JsonSubTypeAttribute : Attribute {

	/// <summary>Declares a subtype.</summary>
	/// <param name="subType">The type a JSON object is read as when its discriminator has the value.</param>
	/// <param name="discriminatorValue">The value that selects the subtype, a string or an enumeration value.</param>
	public JsonSubTypeAttribute(
		[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] Type subType,
		object discriminatorValue) {
		SubType = subType;
		DiscriminatorValue = discriminatorValue;
	}

	/// <summary>The type a JSON object is read as when its discriminator has the value.</summary>
	[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)]
	public Type SubType { get; }

	/// <summary>The value that selects the subtype, a string or an enumeration value.</summary>
	public object DiscriminatorValue { get; }
}
