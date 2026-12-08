// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Application;

/// <summary>Help that opens the product website for general and context help. An application enables it with <c>UseHelpServices</c>.</summary>
public class StandardHelpServices : IHelpServices {

	/// <summary>Opens help through the website launcher, for the product the information provider describes.</summary>
	public StandardHelpServices(IWebsiteLauncher websiteLauncher, IProductInformationProvider productInformationProvider) {
		WebsiteLauncher = websiteLauncher;
		ProductInformationProvider = productInformationProvider;
	}

	public IProductInformationProvider ProductInformationProvider { get; private set; }

	public IWebsiteLauncher WebsiteLauncher { get; set; }

	public Task ShowContextHelpAsync(IHelpableObject helpableObject, CancellationToken cancellationToken = default)
		=> ShowHelpAsync(cancellationToken);

	public Task ShowHelpAsync(CancellationToken cancellationToken = default)
		=> WebsiteLauncher.LaunchProductWebsiteAsync(cancellationToken);

	public virtual HelpType PreferredHelpProvider {
		get { return HelpType.URL; }
	}


}

