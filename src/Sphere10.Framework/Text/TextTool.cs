// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
// Original CommandLineParser code: Copyright (c) 2005-2015 Giacomo Stelluti Scala & Contributors.
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.IO;
using System.Text.RegularExpressions;
using Sphere10.Framework;

// ReSharper disable CheckNamespace
namespace Tools;

public static class Text {
	public static readonly Regex AsciiLetterRegex = new("[a-zA-Z]");

	public static string ToCasing(TextCasing style, string text, FirstCharacterPolicy firstCharacterPolicy = FirstCharacterPolicy.Anything, string prefixIfPolicyInvalid = null) {
		const string DefaultFirstChar = "_";
		const string DefaultLetterOnlyFirstChar = "v";
		const string DefaultDigitOnlyFirstChar = "0";

		if (firstCharacterPolicy != FirstCharacterPolicy.Anything && prefixIfPolicyInvalid == null) {
			if (firstCharacterPolicy.HasFlag(FirstCharacterPolicy.AllowUnderscore))
				prefixIfPolicyInvalid = DefaultFirstChar;
			else if (firstCharacterPolicy.HasFlag(FirstCharacterPolicy.AllowAsciiLetters))
				prefixIfPolicyInvalid = DefaultLetterOnlyFirstChar;
			else if (firstCharacterPolicy.HasFlag(FirstCharacterPolicy.AllowDigits))
				prefixIfPolicyInvalid = DefaultDigitOnlyFirstChar;
			else throw new ArgumentException("Unable to determine default first variable character based on policy", nameof(firstCharacterPolicy));
		}

		var separator = style switch {
			TextCasing.PascalCase => string.Empty,
			TextCasing.CamelCase => string.Empty,
			TextCasing.SnakeCase => "_",
			TextCasing.KebabCase => "-",
			_ => throw new NotSupportedException(style.ToString())
		};

		text = Regex
			.Replace(text,
				// (Match any non punctuation) & then ignore any punctuation
				@"([^(\p{P}\s)]+)[\p{P}\s]*",
				match => {
					var word = match.Groups[1].Value;
					if (string.IsNullOrEmpty(word))
						return string.Empty;

					var firstChar = style switch {
						TextCasing.PascalCase => char.ToUpperInvariant(word[0]),
						TextCasing.CamelCase => char.ToLowerInvariant(word[0]),
						TextCasing.SnakeCase => char.ToUpperInvariant(word[0]),
						TextCasing.KebabCase => char.ToLowerInvariant(word[0]),
						_ => throw new NotSupportedException(style.ToString())
					};

					// Flip to PascalCase after first match in CamelCase
					if (style == TextCasing.CamelCase)
						style = TextCasing.PascalCase;

					var rest = word.Substring(1);
					if (!string.IsNullOrEmpty(rest)) {
						rest = style switch {
							TextCasing.PascalCase => PascalizeTail(firstChar, rest),
							TextCasing.CamelCase => PascalizeTail(firstChar, rest),
							TextCasing.SnakeCase => rest.ToUpperInvariant(),
							TextCasing.KebabCase => rest.ToLowerInvariant(),
							_ => throw new NotSupportedException(style.ToString())
						};
					}

					return $"{separator}{firstChar}{rest}";
				})
			.TrimStart(separator.ToCharArray());

		// apply first char policy
		if (text.Length > 0 && firstCharacterPolicy != FirstCharacterPolicy.Anything) {
			var firstLetter = text[0];
			var isAsciiLetter = IsAsciiLetter(firstLetter);
			var isDigit = char.IsDigit(firstLetter);
			var isUnderscore = firstLetter == '_';

			if ((!isUnderscore || !firstCharacterPolicy.HasFlag(FirstCharacterPolicy.AllowUnderscore)) &&
			    (!isAsciiLetter || !firstCharacterPolicy.HasFlag(FirstCharacterPolicy.AllowAsciiLetters)) &&
			    (!isDigit || !firstCharacterPolicy.HasFlag(FirstCharacterPolicy.AllowDigits)))
				text = prefixIfPolicyInvalid + text;
		}

		return text;

		string PascalizeTail(char startChar, string value) {
			// This processes the tail section of a string (same for Pascal or Camel case)
			// This starts as lower
			var sb = new StringBuilder();
			var inUpperCase = char.IsUpper(startChar);
			for (var i = 0; i < value.Length; i++) {
				var ch = value[i];
				switch (inUpperCase) {
					case false:
						if (char.IsUpper(ch))
							inUpperCase = true;
						else if (i == 0 && char.IsDigit(startChar) || i > 0 && char.IsDigit(value[i - 1]))
							ch = char.ToUpperInvariant(ch);

						sb.Append(ch);
						break;
					case true:
						if (char.IsLower(ch)) {
							inUpperCase = false;
						} else {
							ch = char.ToLowerInvariant(ch);
						}
						sb.Append(ch);
						break;
				}
			}
			return sb.ToString();
		}

	}

	/// <summary>
	/// Splits an identifier, such as an enum member or property name, into Title Case words for display: "ApplyTemplate" gives
	/// "Apply Template", "Last30Days" "Last 30 Days" and "lastMonth" "Last Month". Underscores, hyphens and spaces separate words.
	/// </summary>
	/// <remarks>
	/// Acronyms stay whole: an upper-case run followed by a capitalised word ends before that word's capital ("IPAddress" gives
	/// "IP Address"), unless only one lower-case letter follows, as in "IPv4" or "URLs". A number is a word of its own when it stands
	/// between a lower-case letter and a capitalised word ("Last30Days"); otherwise it stays with its letters ("SHA256",
	/// "SECP256k1", "Tier1"). Each word's first letter is capitalised and the other letters keep their case.
	/// </remarks>
	public static string ToTitleCaseWords(string identifier) {
		Guard.ArgumentNotNull(identifier, nameof(identifier));
		var words = new List<string>();
		foreach (var part in identifier.Split(new[] { '_', '-', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)) {
			var start = 0;
			for (var index = 1; index < part.Length; index++) {
				if (StartsWord(part, index)) {
					words.Add(part.Substring(start, index - start));
					start = index;
				}
			}
			words.Add(part.Substring(start));
		}
		return string.Join(" ", words.Select(word => char.ToUpperInvariant(word[0]) + word.Substring(1)));

		// Whether a new word starts at the index within one separator-free part.
		static bool StartsWord(string part, int index) {
			var previous = part[index - 1];
			var current = part[index];
			if (char.IsUpper(current))
				return char.IsLower(previous) || (char.IsUpper(previous) || char.IsDigit(previous)) && StartsCapitalisedWord(part, index);
			// A number between a lower-case letter and a capitalised word stands alone: "Last30Days".
			if (char.IsDigit(current) && char.IsLower(previous)) {
				var end = index;
				while (end < part.Length && char.IsDigit(part[end]))
					end++;
				return end < part.Length && StartsCapitalisedWord(part, end);
			}
			return false;
		}

		// Whether a capital at the index begins a word of at least two lower-case letters, so "IPAddress" splits and "IPv4" does not.
		static bool StartsCapitalisedWord(string part, int index)
			=> index + 2 < part.Length && char.IsUpper(part[index]) && char.IsLower(part[index + 1]) && char.IsLower(part[index + 2]);
	}

	public static bool IsAsciiLetter(char c) => AsciiLetterRegex.IsMatch(c.ToString());

	/// <summary>
	/// Wraps text to a column width without breaking words: "a string for wrapping" at width 10 gives the lines "a string", "for" and
	/// "wrapping". A word longer than the width is split at the column end.
	/// </summary>
	/// <remarks>
	/// Existing line breaks are kept. Every line wrapped from an indented line repeats that indentation, which counts towards the
	/// width but always leaves one column for text. A width below one is treated as one. Lines are joined with
	/// <see cref="System.Environment.NewLine"/>.
	/// </remarks>
	public static string WordWrap(string text, int columnWidth) {
		Guard.ArgumentNotNull(text, nameof(text));
		columnWidth = Math.Max(1, columnWidth);
		return string.Join(System.Environment.NewLine, SplitLines(text).SelectMany(line => WrapLine(line, columnWidth)));

		// Wraps one line, repeating its leading indentation on every line it produces.
		static IEnumerable<string> WrapLine(string line, int width) {
			// Reserve at least one column for text beside the indentation.
			var unindented = line.TrimStart();
			var indent = Math.Min(line.Length - unindented.Length, width - 1);
			width -= indent;

			// Append each word to the current line, or start a new line when it does not fit. Empty words are kept, because they
			// carry the extra spaces within a line.
			var wrapped = new List<StringBuilder>();
			foreach (var word in unindented.Split(' ')) {
				if (wrapped.Count > 0 && (word.Length == 0 || wrapped[^1].Length + word.Length <= width)) {
					wrapped[^1].Append(word).Append(' ');
					continue;
				}
				// A word wider than the column continues on further lines. An empty first word still starts the line.
				var remaining = word;
				do {
					var taken = Math.Min(width, remaining.Length);
					wrapped.Add(new StringBuilder(remaining[..taken]).Append(' '));
					remaining = remaining[taken..];
				} while (remaining.Length > 0);
			}
			return wrapped.Select(wrappedLine => new string(' ', indent) + wrappedLine.ToString().TrimEnd());
		}
	}

	/// <summary>Indents every line of the text by the given number of spaces. Lines are joined with <see cref="System.Environment.NewLine"/>.</summary>
	public static string Indent(string text, int spaces) {
		Guard.ArgumentNotNull(text, nameof(text));
		Guard.ArgumentGTE(spaces, 0, nameof(spaces));
		var indentation = new string(' ', spaces);
		return string.Join(System.Environment.NewLine, SplitLines(text).Select(line => indentation + line));
	}

	/// <summary>
	/// Wraps text to a column width with <see cref="WordWrap"/> and then indents every line with <see cref="Indent"/>. The width is that
	/// of the text block and excludes the indentation.
	/// </summary>
	public static string WrapAndIndent(string text, int spaces, int columnWidth) => Indent(WordWrap(text, columnWidth), spaces);

	public static IEnumerable<string> FindSentencesWithText(string paragraph, string text) {
		/*
			From: https://stackoverflow.com/questions/27592440/extract-sentence-containing-a-word-from-text

			string text = @"Stack Overflow is a question and answer site for professional and enthusiast programmers. 
							It's built and run by you as part of the Stack Exchange network of Q&A sites.
							With your help, we're working together to build a library of detailed answers to 
							every question about programming.";

			Output: Stack Overflow is a question and answer site for professional and enthusiast programmers.

		 */
		var regex = new Regex($"[^.!?;]*({text})[^.?!;]*[.?!;]");

		var results = regex.Matches(paragraph);

		for (var i = 0; i < results.Count; i++)
			yield return results[i].Value.Trim();
	}


	public static IEnumerable<string> EnumerateSentences(string paragraph) {
		var regex = new Regex($"[^.!?;]*[.?!;]");

		var results = regex.Matches(paragraph);

		if (results.Count > 0) {
			for (var i = 0; i < results.Count; i++)
				yield return results[i].Value.Trim();
		} else {
			yield return paragraph;
		}

	}

	public static string FormatEx(string formatString, params object[] formatArgs)
		=> StringFormatter.FormatEx(formatString, formatArgs);

	public static string FormatEx(string formatString, Func<string, string> userTokenResolver, params object[] formatArgs)
		=> StringFormatter.FormatEx(formatString, userTokenResolver, true, formatArgs);

	public static string FormatWithDictionary(string formatString, IDictionary<string, string> userTokenResolver, bool recursive, params object[] formatArgs)
		=> FormatWithDictionary(formatString, userTokenResolver.ToDictionary(x => x.Key, x => x.Value as object), recursive, formatArgs);

	public static string FormatWithDictionary(string formatString, IDictionary<string, object> userTokenResolver, bool recursive, params object[] formatArgs)
		=> StringFormatter.FormatWithDictionary(formatString, userTokenResolver, recursive, formatArgs);

	public static bool HasNoLettersOrDigits(string value) {
		return value == null || value.All(c => !Char.IsLetterOrDigit(c));
	}


	/// <summary>
	/// Return a random string of the given length with the default character set of a-Z, 0-9
	/// </summary>
	public static string GenerateRandomString(int length) {
		return GenerateRandomString("abcdefghjkmnpqrtuvwxyzABCDEFGHJKMNPQRTUVWXYZ2346789", length);
	}

	/// <summary>
	/// Return a random string of the given length with the specified character set
	/// </summary>
	public static string GenerateRandomString(string characterSet, int length) {
		var random = Tools.Maths.RNG;
		StringBuilder sBuilder = new StringBuilder();
		for (int i = 0; i < length; i++)
			sBuilder.Append(characterSet[random.Next(0, characterSet.Length)]);

		return sBuilder.ToString();
	}

	public static string ToBase62(byte[] bytes) {
		return Base62Encoding.ToBase62String(bytes);
	}

	public static byte[] FromBase62(string text) {
		return Base62Encoding.FromBase62String(text);
	}

	public static string ToBase32(string text) {
		return Base32Encoding.Encode(text);
	}

	public static byte[] FromBase32(string text) {
		return Base32Encoding.Decode(text);
	}

	public static string AsciiToString(byte[] bytes) {
		StringBuilder sb = new StringBuilder(bytes.Length);
		foreach (byte b in bytes) {
			sb.Append(b <= 0x7f ? (char)b : '?');
		}
		return sb.ToString();
	}

	/// <summary>
	/// Converts a string to byte array
	/// </summary>
	/// <param name="input">The string</param>
	/// <returns>The byte array</returns>
	public static byte[] ConvertToByteArray(string input) {
		return input.Select(Convert.ToByte).ToArray();
	}

	/// <summary>
	/// Converts a byte array to a string
	/// </summary>
	/// <param name="bytes">the byte array</param>
	/// <returns>The string</returns>
	public static string ConvertToString(byte[] bytes) {
		return new string(bytes.Select(Convert.ToChar).ToArray());
	}

	public static byte[] CompressText(string text, string sharedSecret = null)
		=> CompressText(text, sharedSecret, (source, destination) => Streams.Encrypt(source, destination, sharedSecret));

	public static string DecompressText(byte[] bytes, string sharedSecret = null)
		=> DecompressText(bytes, sharedSecret, (source, destination) => Streams.Decrypt(source, destination, sharedSecret));

	public static byte[] CompressText<TSymmetricAlgorithm>(string text, string password = null, PaddingMode paddingMode = PaddingMode.PKCS7, CipherMode cipherMode = CipherMode.CBC) where TSymmetricAlgorithm : SymmetricAlgorithm, new()
		=> CompressText(text, password, (source, destination) => Streams.Encrypt<TSymmetricAlgorithm>(source, destination, password, null, paddingMode, cipherMode));

	public static string DecompressText<TSymmetricAlgorithm>(byte[] bytes, string password = null, PaddingMode paddingMode = PaddingMode.PKCS7, CipherMode cipherMode = CipherMode.CBC) where TSymmetricAlgorithm : SymmetricAlgorithm, new()
		=> DecompressText(bytes, password, (source, destination) => Streams.Decrypt<TSymmetricAlgorithm>(source, destination, password, null, paddingMode, cipherMode));

	private static byte[] CompressText(string text, string password, Action<Stream, Stream> encrypt) {
		var hasPassword = !String.IsNullOrEmpty(password);
		Action<Stream, Stream> compress = Streams.GZipCompress;
		Action<Stream, Stream> copy = (source, destination) => Streams.RouteStream(source, destination);
		using var sourceStream = new MemoryStream(ConvertToByteArray(text));
		using var destStream = new MemoryStream();
		using var pipeline = new StreamPipeline(compress, hasPassword ? encrypt : copy);
		pipeline.Run(sourceStream, destStream);
		return destStream.ToArray();
	}

	private static string DecompressText(byte[] bytes, string password, Action<Stream, Stream> decrypt) {
		var hasPassword = !String.IsNullOrEmpty(password);
		Action<Stream, Stream> decompress = Streams.GZipDecompress;
		Action<Stream, Stream> copy = (source, destination) => Streams.RouteStream(source, destination);
		using var sourceStream = new MemoryStream(bytes);
		using var destStream = new MemoryStream();
		using var pipeline = new StreamPipeline(hasPassword ? decrypt : copy, decompress);
		pipeline.Run(sourceStream, destStream);
		return ConvertToString(destStream.ToArray());
	}

	// Splits text at line breaks of either style. A trailing line break yields a final empty line.
	private static string[] SplitLines(string text) => text.Replace("\r", string.Empty).Split('\n');

}

