// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Microsoft.Extensions.DependencyInjection;

namespace Sphere10.Framework.Application;

public class ProductUsageInformationTokenResolver : ITokenResolver {

	public ProductUsageInformationTokenResolver() {
		// Since implementations of IProductUsageServices depend on token resolvers, we resort
		// to service locator pattern here. Exceptional case.
		ProductUsageServices =
			Tools.Values.Future.LazyLoad(
				() => Sphere10Framework.Instance.ServiceProvider.GetService<IProductUsageServices>()
			);
	}

	protected IFuture<IProductUsageServices> ProductUsageServices { get; }

	private static bool InfiniteResolveDefectProtectionGadget = false;
	public bool TryResolve(string token, out object value) {
		// Only the usage tokens read the record, so the product's other tokens never open the encrypted usage settings.
		var normalizedToken = token.ToUpperInvariant();
		if (normalizedToken is not ("FIRSTUSEDDATEBYSYSTEMUTC" or "DAYSUSEDBYSYSTEM" or "NUMBEROFUSESBYSYSTEM" or "FIRSTUSEDDATEBYUSERUTC" or "DAYSUSEDBYUSER" or "NUMBEROFUSESBYUSER")) {
			value = default;
			return false;
		}

		if (InfiniteResolveDefectProtectionGadget) {
			// Extremely ugly hack to prevent infinite recursion. The ISettingsProvider pattern with GlobalSettings
			// and UserSettings are fundamentally broken and can lead to infinite recursion when ITokenResolver are
			// needed to resolve a settings path, but those resolvers need settings to fill their tokens. This
			// occurs mainly with ProductInformationProvider here. This needs to be fixed with a considered
			// refactoring of the Settings pattern.
			InfiniteResolveDefectProtectionGadget = false;
			value = default;
			return false;
		}
		ProductUsageInformation info;
		try {
			InfiniteResolveDefectProtectionGadget = true;
			info = ProductUsageServices.Value?.ProductUsageInformation;
		} finally {
			InfiniteResolveDefectProtectionGadget = false;
		}

		// A process whose usage record was taken away again leaves the tokens as written.
		if (info == null) {
			value = default;
			return false;
		}
		value = normalizedToken switch {
			"FIRSTUSEDDATEBYSYSTEMUTC" => string.Format("{0:yyyy-MM-dd}", info.FirstUsedDateBySystemUTC),
			"DAYSUSEDBYSYSTEM" => info.DaysUsedBySystem.ToString(),
			"NUMBEROFUSESBYSYSTEM" => info.NumberOfUsesBySystem.ToString(),
			"FIRSTUSEDDATEBYUSERUTC" => string.Format("{0:yyyy-MM-dd}", info.FirstUsedDateByUserUTC),
			"DAYSUSEDBYUSER" => info.DaysUsedByUser.ToString(),
			"NUMBEROFUSESBYUSER" => info.NumberOfUsesByUser.ToString(),

			// System specific stuff

			_ => null
		};
		return value != null;
	}
}

