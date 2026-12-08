// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
namespace Sphere10.Framework.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class ResultTests {


	[Test]
	public void ValueTypeCast_Bool() {
		Assert.That((bool)Result<bool>.From(true), Is.True);
		Assert.That((bool)Result<bool>.From(false), Is.False);
	}

	[Test]
	public void ValueTypeCast_Result_Bool() {
		Assert.That((Result<bool>)true, Is.EqualTo(Result<bool>.From(true)));
		Assert.That((Result<bool>)false, Is.EqualTo(Result<bool>.From(false)));
	}

	[Test]
	public void JsonSerialize_1() {
		Result expected = Result.Default;

		var json = Tools.Json.WriteToString(expected);
		var actual = Tools.Json.ReadFromString<Result<int>>(json);

		Assert.That(actual, Is.EqualTo(expected));
	}

	[Test]
	public void JsonSerialize_2() {
		Result expected = Result.Error("Hello", "World!");

		var json = Tools.Json.WriteToString(expected);
		var actual = Tools.Json.ReadFromString<Result<int>>(json);

		Assert.That(actual, Is.EqualTo(expected));
	}

	[Test]
	public void JsonSerialize_3() {
		Result<int> expected = Result<int>.Error("Hello", "World!");
		expected.Value = 11;

		var json = Tools.Json.WriteToString(expected);
		var actual = Tools.Json.ReadFromString<Result<int>>(json);

		Assert.That(actual, Is.EqualTo(expected));
	}


	[Test]
	public void JsonSerialize_4() {
		Result<int> inner = Result<int>.Error("Hello", "World!");
		inner.Value = 11;
		Result<Result<int>> expected = Result<Result<int>>.From(inner);
		expected.AddInfo("Info");

		var json = Tools.Json.WriteToString(expected);
		var actual = Tools.Json.ReadFromString<Result<Result<int>>>(json);

		Assert.That(actual, Is.EqualTo(expected));
	}

	/// <summary>
	/// A serializer creates result codes only through reflection, so trimming removed them and a Native AOT client could not read
	/// any reply ("Unable to find a constructor to use for type Result`1", 7 December 2026). Every result keeps them.
	/// </summary>
	[Test]
	public void ResultKeepsItsCodesUnderTrimming() {
		// Read what constructing a result keeps.
		var dependency = typeof(Result).GetConstructor(Type.EmptyTypes)!.GetCustomAttributes<DynamicDependencyAttribute>().SingleOrDefault(x => x.Type == typeof(Result.ResultCode));

		// The codes keep their constructors and properties.
		Assert.That(dependency, Is.Not.Null);
		Assert.That(dependency!.MemberTypes.HasFlag(DynamicallyAccessedMemberTypes.PublicConstructors), Is.True);
		Assert.That(dependency.MemberTypes.HasFlag(DynamicallyAccessedMemberTypes.PublicProperties), Is.True);
	}
}

