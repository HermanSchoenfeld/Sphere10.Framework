// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Globalization;

namespace Sphere10.Framework.Data;

/// <summary>
/// Resolves <c>{Member}</c> tokens to the members of one object, written by an <see cref="ObjectTextFormatter"/>.
/// </summary>
/// <remarks>
/// A token is a member's serialized name, matched without regard to case, or a dotted path through members such as
/// <c>Owner.Name</c>. The resolved value reads as a flat single line, or in the format a token's format string names
/// (<c>{Owner:Json}</c>); a formattable member takes any other format string as its own (<c>{SampledAtUtc:yyyy-MM-dd}</c>).
/// </remarks>
public sealed class ObjectTextTokenResolver : ITokenResolver {
	private readonly ObjectTextFormatter _formatter;
	private readonly object _value;

	/// <summary>Creates a resolver over the members of a value.</summary>
	/// <param name="formatter">The formatter that finds the members and writes their values.</param>
	/// <param name="value">The object whose members are the tokens.</param>
	public ObjectTextTokenResolver(ObjectTextFormatter formatter, object value) {
		// The formatter decides what a member is, as it does for every format.
		Guard.ArgumentNotNull(formatter, nameof(formatter));
		_formatter = formatter;
		_value = value;
	}

	/// <summary>Resolves a member or member path of the object to its text.</summary>
	/// <returns>False when the object has no such member, so that the token passes on to other resolvers.</returns>
	public bool TryResolve(string token, out object value) {
		// Walk the path one member at a time, from the object itself.
		value = null;
		if (string.IsNullOrWhiteSpace(token))
			return false;
		var member = _value;
		foreach (var name in token.Split('.'))
			if (!_formatter.TryGetMember(member, name.Trim(), out member))
				return false;
		value = new MemberText(_formatter, member);
		return true;
	}

	#region Inner Types

	/// <summary>A member's value, written when the format string of its token is known.</summary>
	private sealed class MemberText : IFormattable {
		private readonly ObjectTextFormatter _formatter;
		private readonly object _member;

		/// <summary>Wraps a member's value and the formatter that writes it.</summary>
		public MemberText(ObjectTextFormatter formatter, object member) {
			// The value is written only when the token's format is known.
			_formatter = formatter;
			_member = member;
		}

		/// <summary>The member as a flat single line.</summary>
		public override string ToString() => ToString(null, null);

		/// <summary>The member in the format the format string names, through its own formatting, or as a flat single line.</summary>
		public string ToString(string format, IFormatProvider formatProvider) {
			// A format's name selects it; a number such as "0" would also parse as one, so only a name counts.
			if (!string.IsNullOrWhiteSpace(format) && char.IsLetter(format.Trim()[0]) && Enum.TryParse<ObjectTextFormat>(format.Trim(), true, out var textFormat) && Enum.IsDefined(textFormat))
				return _formatter.Format(_member, textFormat).TrimEnd();

			// Any other format string belongs to the value itself.
			if (!string.IsNullOrWhiteSpace(format) && _member is IFormattable formattable)
				return formattable.ToString(format, formatProvider ?? CultureInfo.InvariantCulture);
			return _formatter.Format(_member, ObjectTextFormat.FlatSingleLine);
		}
	}

	#endregion
}
