// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.ObjectModel;
using Microsoft.AspNetCore.Http;

namespace Sphere10.Framework.Web.AspNetCore;

public static class HttpContextExtensions {
	public const string UserMessagesKey = "UserMessages_449E67E9-F455-454a-86A7-1E49CB8F7A9B";

	// Guards the check and creation of a request's user messages, which concurrent work of one request may ask for at once
	private static readonly SynchronizedObject _userMessagesLock = new();

	public static Collection<UserMessage> GetUserMessages(this HttpContext context) {
		if (context == null) {
			throw new ArgumentNullException("context");
		}

		// if context doesn't have the user messages collection, lazily create it
		using (_userMessagesLock.EnterWriteScope()) {
			if (!context.Items.TryGetValue(UserMessagesKey, out var messages) || messages?.GetType() != typeof(Collection<UserMessage>))
				context.Items[UserMessagesKey] = messages = new Collection<UserMessage>();
			return (Collection<UserMessage>)messages;
		}
	}
}

