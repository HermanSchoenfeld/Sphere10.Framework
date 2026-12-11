// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Runtime.Serialization;

namespace Sphere10.Framework.Web.Notion.V1;

public static class EnumExtensions {
	public static string GetEnumMemberValue<T>(this T enumValue) where T : Enum {
		var enumType = typeof(T);
		var memInfo = enumType.GetMember(enumValue.ToString());
		var attr = memInfo.FirstOrDefault()?.GetCustomAttributes(false).OfType<EnumMemberAttribute>()
			.FirstOrDefault();
		if (attr != null)
			return attr.Value;
		return null;
	}
}
