// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Sphere10.Framework;

/// <summary>
/// Formats strings with <c>{Name}</c> tokens beside the positional items of <see cref="string.Format(string, object[])"/>. An instance
/// answers tokens from the resolvers it was created with, and the static members from the resolvers the process has registered.
/// </summary>
/// <remarks>
/// <para>
/// An instance asks only its own resolvers, in the order it was given them, so what it writes depends on nothing else. Use one for text
/// whose tokens the caller decides, such as a form a stranger wrote, which must not show the process's own tokens.
/// </para>
/// <para>
/// The static members are for text the whole process formats, whose resolvers modules plug in and out while it runs. A token is answered
/// by the caller's resolver, when one is given, then, when formatting recursively, by a token name built from tokens, and then by the
/// registered <see cref="ITokenResolver"/> instances in the order they were registered, whose value is written without the token's
/// format. Without a caller's resolver the registered resolvers also answer first. The built-in resolver, registered first, answers
/// <c>CurrentDate</c>, <c>CurrentYear</c> and <c>StartPath</c>. A started Framework registers its application module's resolvers (the
/// product, company and data folders) and unregisters them when it ends.
/// </para>
/// <para>
/// The first resolver to return true decides a token, and a null value writes nothing. A caller's function returns null for a token it
/// does not know. A token that nothing answers is left as written.
/// </para>
/// </remarks>
public class StringFormatter {
	private static readonly char TokenStartChar = '{';
	private static readonly char TokenEndChar = '}';
	private static readonly char[] TokenTrimDelimitters = { TokenStartChar, TokenEndChar };

	// Answer in registration order, so that the first resolver to know a token decides it.
	private static readonly SynchronizedList<ITokenResolver> _registeredResolvers = new(new List<ITokenResolver> { new DefaultTokenResolver() });

	private readonly ITokenResolver[] _resolvers;
	private readonly ITokenResolver[] _fallbackResolvers;

	/// <summary>Creates a formatter that answers tokens from <paramref name="resolvers"/> only, and does not format a resolved value again.</summary>
	/// <param name="resolvers">The resolvers to ask, in order.</param>
	public StringFormatter(params ITokenResolver[] resolvers)
		: this(resolvers, false) {
	}

	/// <summary>Creates a formatter that answers tokens from <paramref name="resolvers"/> only.</summary>
	/// <param name="resolvers">The resolvers to ask, in order.</param>
	/// <param name="recursive">Whether a resolved value, and a token name built from tokens, is formatted again.</param>
	public StringFormatter(IEnumerable<ITokenResolver> resolvers, bool recursive = false)
		: this(resolvers, Array.Empty<ITokenResolver>(), recursive) {
	}

	// The static members ask the registered resolvers after the caller's function and a nested token name, as they always have,
	// and write their value as it is.
	private StringFormatter(IEnumerable<ITokenResolver> resolvers, ITokenResolver[] fallbackResolvers, bool recursive) {
		Guard.ArgumentNotNull(resolvers, nameof(resolvers));
		_resolvers = resolvers.ToArray();
		Guard.Argument(_resolvers.All(resolver => resolver != null), nameof(resolvers), "A resolver is null");
		_fallbackResolvers = fallbackResolvers;
		Recursive = recursive;
	}

	/// <summary>Whether a resolved value, and a token name built from tokens, is formatted again.</summary>
	public bool Recursive { get; }

	/// <summary>Replaces the tokens of <paramref name="text"/> that this formatter's resolvers know, and its positional items.</summary>
	/// <param name="text">The text, in which <c>{{</c> and <c>}}</c> write braces.</param>
	/// <param name="formatArgs">The values of the positional items, such as <c>{0}</c> and <c>{1:yyyy-MM-dd}</c>.</param>
	/// <returns>The formatted text. A token no resolver knows, and a positional item without a value, stays as written.</returns>
	public string Format(string text, params object[] formatArgs) {
		Guard.ArgumentNotNull(text, nameof(text));
		return FormatText(text, new Dictionary<string, object>(), formatArgs);
	}

	/// <summary>Adds <paramref name="resolvers"/> after those already registered. A resolver already registered keeps its place.</summary>
	public static void RegisterResolvers(IEnumerable<ITokenResolver> resolvers) {
		Guard.ArgumentNotNull(resolvers, nameof(resolvers));
		using (_registeredResolvers.EnterWriteScope()) {
			foreach (var resolver in resolvers)
				if (!_registeredResolvers.Contains(resolver))
					_registeredResolvers.Add(resolver);
		}
	}

	/// <summary>Adds <paramref name="resolver"/> after those already registered, unless it is registered already.</summary>
	public static void RegisterResolver(ITokenResolver resolver)
		=> RegisterResolvers(new[] { resolver });

	/// <summary>Removes <paramref name="resolvers"/>, so that they no longer answer tokens. A resolver that is not registered is ignored.</summary>
	public static void UnregisterResolvers(IEnumerable<ITokenResolver> resolvers) {
		Guard.ArgumentNotNull(resolvers, nameof(resolvers));
		using (_registeredResolvers.EnterWriteScope()) {
			foreach (var resolver in resolvers)
				_registeredResolvers.Remove(resolver);
		}
	}

	/// <summary>Removes <paramref name="resolver"/>, so that it no longer answers tokens.</summary>
	public static void UnregisterResolver(ITokenResolver resolver)
		=> UnregisterResolvers(new[] { resolver });

	public static string FormatEx(string formatString, params object[] formatArgs) {
		// Without a function of the caller's, the registered resolvers answer first, and again after a nested token name.
		var registered = GetRegisteredResolvers();
		return CreateRegisteredFormatter(token => TryResolveToken(registered, token, out var value) ? value : null, registered, true).Format(formatString, formatArgs);
	}

	public static string FormatWithDictionary(string formatString, IDictionary<string, object> userTokenResolver, bool recursive, params object[] formatArgs) {
		return FormatEx(
			formatString,
			(token) => {
				if (userTokenResolver.TryGetValue(token, out var value))
					return value;
				return null;
			},
			recursive,
			formatArgs
		);
	}

	public static string FormatEx(string @string, Func<string, object> userTokenResolver, bool recursive, params object[] formatArgs) {
		Guard.ArgumentNotNull(@string, nameof(@string));
		Guard.ArgumentNotNull(userTokenResolver, nameof(userTokenResolver));

		// The caller's function answers first, then a nested token name, and then the registered resolvers.
		return CreateRegisteredFormatter(userTokenResolver, GetRegisteredResolvers(), recursive).Format(@string, formatArgs);
	}

	private string FormatText(string formatString, Dictionary<string, object> alreadyResolved, object[] formatArgs) {
		Guard.ArgumentNotNull(formatString, nameof(formatString));
		var splits = new Stack<string>(formatString.SplitAndKeep(TokenTrimDelimitters, StringSplitOptions.RemoveEmptyEntries).Reverse());
		var resultBuilder = new StringBuilder();
		var currentFormatItemBuilder = new StringBuilder();
		var inFormatItem = false;
		var depth = 0;
		while (splits.Count > 0) {
			var split = splits.Pop();
			switch (split) {
				case "{":
					if (splits.Count > 0 && splits.Peek() == "{") {
						// Escaped {{
						splits.Pop();
						if (inFormatItem)
							currentFormatItemBuilder.Append("{");
						else
							resultBuilder.Append("{");
						continue;
					}
					inFormatItem = true;
					depth++;
					currentFormatItemBuilder.Append("{");
					break;
				case "}":
					if (inFormatItem) {
						currentFormatItemBuilder.Append("}");
						if (--depth == 0) {
							// Here we encountered the last }
							var potentialToken = currentFormatItemBuilder.ToString();

							// Get the contents (i.e. all text within the { })
							var potentialTokenContents = potentialToken.Chomp(TokenTrimDelimitters);

							// Attempt to resolve the potential token
							if (!TryResolveFormatItem(alreadyResolved, potentialTokenContents, out var value, formatArgs)) {
								// The potential token has not resolved to anything but could 3 cases remain:
								// (1) we're recursive mode and potential token is json-like object with actual sub-tokens inside
								// (2) we're recursive mode and potential token is json-like object without any sub-tokens
								// (3) we're not recursive and token is json-like object that may or may not have sub-tokens inside

								if (Recursive) {
									var tokenWithSubtokenResolutions = FormatText(potentialTokenContents, alreadyResolved, formatArgs);
									if (!tokenWithSubtokenResolutions.Equals(potentialTokenContents)) {
										// (1)
										value = "{" + tokenWithSubtokenResolutions + "}";
									} else {
										// (2)
										value = potentialToken;
									}
								} else {
									// (3)
									value = potentialToken;
								}
								alreadyResolved[potentialToken] = value;
							}

							// We have resolved the potential token to a value, but the resolution
							// itself may need to be recursively resolved
							if (Recursive) {
								if (!alreadyResolved.ContainsKey(potentialToken)) {
									alreadyResolved.Add(potentialToken, potentialToken); // on infinite recursive loop short circuit to token name itself
									value = FormatText(value?.ToString() ?? string.Empty, alreadyResolved, formatArgs);
									alreadyResolved[potentialToken] = value;
								} else {
									value = alreadyResolved[potentialToken];
								}
							}
							resultBuilder.Append(value);
							inFormatItem = false;
							currentFormatItemBuilder.Clear();
						}
					} else if (splits.Count > 0 && splits.Peek() == "}") {
						// Escaped }}
						splits.Pop();
						resultBuilder.Append("}");
					} else {
						resultBuilder.Append("}");
					}
					break;
				default:
					if (inFormatItem) {
						currentFormatItemBuilder.Append(split);
					} else
						resultBuilder.Append(split);
					break;
			}
		}
		if (inFormatItem)
			resultBuilder.Append(currentFormatItemBuilder.ToString());

		return resultBuilder.ToString();
	}

	private bool TryResolveFormatItem(Dictionary<string, object> alreadyVisited, string token, out object value, object[] formatArgs) {
		if (alreadyVisited.TryGetValue(token, out value))
			return true;

		var origToken = token;
		token = token.TrimWithCapture(out var trimmedStart, out var trimmedEnd);

		// This is an indexed .NET format argument (e.g. {0:yyyy-MM-dd}), so do not try to resolve this
		if (IsStandardFormatIndex(token, out var formatIndex, out var formatOptions)) {
			if (formatIndex >= formatArgs.Length)
				return false;
			value = string.Format("{0" + (formatOptions ?? string.Empty) + "}", formatArgs[formatIndex]);
			return true;
		}

		// This is a formatted item that needs to be looked up
		var tokenSplits = token.Split(':');
		var tokenIsUriLink = token.CountSubstring("://") == 1;
		if (tokenSplits.Length > 1 && !tokenIsUriLink) {
			// Note :// is used for url-looking tokens (i.e. https://www.sphere10.com);
			token = tokenSplits[0].TrimEnd();
			formatOptions = ":" + tokenSplits.Skip(1).Select(s => s.Trim()).ToDelimittedString(":");
		}

		// Lookup the token. The first resolver to know it decides it, and pass a value through string.Format with any formatting
		// options; a null value writes nothing.
		if (TryResolveToken(_resolvers, token, out value)) {
			if (value != null)
				value = string.Format("{0" + (formatOptions ?? string.Empty) + "}", value);
			return true;
		}

		// Token not found, if recursive mode is on and token name has nested tokens, try to resolve them and try again
		var indexTokenStartChar = token.IndexOf(TokenStartChar);
		var indexTokenEndChar = token.IndexOf(TokenEndChar);
		var isEmptyBracePair = indexTokenEndChar - indexTokenStartChar == 1;
		if (Recursive && indexTokenStartChar >= 0 && indexTokenStartChar < indexTokenEndChar && !isEmptyBracePair) {
			// token itself contains tokens, to recursively resolve the token name itself
			//alreadyVisited.Add(token, token); // infinite recursion short circuit
			alreadyVisited[token] = token;
			var modifiedToken = Format(token, formatArgs);
			if (!TryResolveFormatItem(alreadyVisited, modifiedToken, out value, formatArgs) || modifiedToken.Equals(value)) {
				// resolved token name didn't resolve to anything (or resolved to itself), but since token contained token names, return the resolved token name
				var snippedOutFormatArgs = !tokenIsUriLink && tokenSplits.Length > 1 ? ":" + tokenSplits.Skip(1).ToDelimittedString(":") : string.Empty;
				value = "{" + trimmedStart + modifiedToken + snippedOutFormatArgs + trimmedEnd + "}" ;
			}
			alreadyVisited[token] = value;
			return true;
		}

		// Only the static members have fallback resolvers, the registered ones, whose value is written as it is. A token no resolver
		// knows stays as written.
		return TryResolveToken(_fallbackResolvers, token, out value);
	}

	// The registered resolvers come after the caller's function, which returns null for a token it does not know.
	private static StringFormatter CreateRegisteredFormatter(Func<string, object> userTokenResolver, ITokenResolver[] registered, bool recursive)
		=> new([new ActionTokenResolver(userTokenResolver)], registered, recursive);

	// Asks the resolvers in order, so that the first to know a token decides it, even without a value.
	private static bool TryResolveToken(ITokenResolver[] resolvers, string token, out object value) {
		foreach (var resolver in resolvers)
			if (resolver.TryResolve(token, out value))
				return true;
		value = null;
		return false;
	}

	private static bool IsStandardFormatIndex(string token, out int number, out string formatOptions) {
		var numberString = new string(token.TakeWhile(Char.IsDigit).ToArray());
		if (numberString.Length > 0) {
			number = Int32.Parse(numberString);
			formatOptions = token.Substring(numberString.Length);
			return true;
		}
		number = 0;
		formatOptions = null;
		return false;
	}

	// A copy of the registrations, so that a resolver is never called while the list is locked.
	private static ITokenResolver[] GetRegisteredResolvers() {
		using (_registeredResolvers.EnterReadScope()) {
			return _registeredResolvers.ToArray();
		}
	}


	class DefaultTokenResolver : ITokenResolver {
		public bool TryResolve(string token, out object value) {
			value = token.ToUpperInvariant() switch {
				"CURRENTDATE" => $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}",
				"CURRENTYEAR" => DateTime.Now.Year.ToString(),
				"STARTPATH" => Tools.FileSystem.GetParentDirectoryPath(Tools.Runtime.GetExecutablePath()),
				_ => null
			};
			return value != null;
		}
	}
}
