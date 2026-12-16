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
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Sphere10.Framework;

namespace Sphere10.Framework.Web.AspNetCore.Blazor.UI.MainFrame;

/// <summary>
/// Search box that asks a provider for the strings matching what the user types, at most once per <see cref="SearchFreqLimitMs"/>.
/// </summary>
/// <remarks>
/// Searches go through a <see cref="Sphere10.Framework.Throttle"/>. The first runs at once, and while the user keeps typing the latest term
/// is searched once per interval, so a provider never runs twice at the same time and an older term never replaces a newer one's results.
/// </remarks>
public partial class SearchInput {
	private int _configuredInterval = -1;

	/// <summary>
	/// Search provider delegate - 
	/// </summary>
	/// <param name="searchTerm"></param>
	public delegate Task<IEnumerable<string>> SearchProviderDelegate(string searchTerm);


	/// <summary>
	/// Gets or sets the search provider delegate that will facilitate searching
	/// </summary>
	[Parameter]
	public SearchProviderDelegate? SearchProvider { get; set; }

	/// <summary>
	/// Gets or sets the shortest time between two searches, in milliseconds. The default is 100.
	/// </summary>
	[Parameter]
	public int SearchFreqLimitMs { get; set; } = 100;

	/// <summary>
	/// Gets or sets the number of items to show in the results.
	/// </summary>
	[Parameter]
	public int ResultsCount { get; set; } = 10;

	/// <summary>
	/// Gets or sets the current search term result set.
	/// </summary>
	public string[] Results { get; set; } = Array.Empty<string>();

	/// <summary>
	/// Gets or sets the throttle that spaces the searches, made again when <see cref="SearchFreqLimitMs"/> changes.
	/// </summary>
	private Throttle? Throttle { get; set; }

	/// <summary>
	/// Searches the term, now or once the interval since the last search has passed. A later term that arrives meanwhile is searched instead.
	/// </summary>
	/// <param name="term">The search term. A blank term searches nothing.</param>
	/// <returns>Completes when the searches requested so far have run, with what a provider threw.</returns>
	public Task OnSearchAsync(string term) {
		// A blank term, or a component without a provider or parameters, searches nothing
		if (string.IsNullOrWhiteSpace(term) || SearchProvider is not { } provider || Throttle is not { } throttle)
			return Task.CompletedTask;

		// The throttle runs the latest request on its own schedule, and the search itself runs on the renderer's context
		return throttle.ExecuteAsync(() => InvokeAsync(async () => {
			var results = await provider(term);
			Results = results.ToArray();
			StateHasChanged();
		}));
	}

	/// <inheritdoc />
	protected override void OnParametersSet() {
		// A throttle is kept across renders, so that a burst of keys is spaced by one schedule
		base.OnParametersSet();
		if (_configuredInterval == SearchFreqLimitMs)
			return;
		_configuredInterval = SearchFreqLimitMs;
		Throttle = new Throttle(TimeSpan.FromMilliseconds(SearchFreqLimitMs));
	}
}
