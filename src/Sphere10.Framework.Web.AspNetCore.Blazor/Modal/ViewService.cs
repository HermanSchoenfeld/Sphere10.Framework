// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Hamish Rose
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Sphere10.Framework.Web.AspNetCore.Blazor.Wizard;
using Sphere10.Framework.Web.AspNetCore.Blazor.UI.Dialogs;
using Sphere10.Framework.Web.AspNetCore.Blazor.UI.Dialogs.Content;
using Sphere10.Framework.Web.AspNetCore.Blazor.UI.Wizard;

namespace Sphere10.Framework.Web.AspNetCore.Blazor.Modal;

/// <summary>
/// View service - provides common services to views.
/// </summary>
public class ViewService {
	private readonly ModalService _modalService;

	public ViewService(ModalService modalService) {
		Guard.ArgumentNotNull(modalService, nameof(modalService));
		_modalService = modalService;
	}
	/// <summary>
	/// Show a wizard modal, with the supplied wizard model.
	/// </summary>
	/// <param name="wizard"> wizard</param>
	/// <param name="options"></param>
	/// <returns> modal result.</returns>
	public async Task<ModalResult> WizardDialogAsync(IBlazorWizard wizard, ModalOptions options = null) {
		Dictionary<string, object> parameters = new Dictionary<string, object> {
			{ nameof(BlazorWizardHost.Wizard), wizard }
		};

		return await _modalService.ShowAsync<BlazorWizardModal>(ParameterView.FromDictionary(parameters), options);
	}

	/// <summary>
	/// Show confirm dialog, and await user interaction result
	/// </summary>
	/// <param name="title"> dialog title</param>
	/// <param name="message"></param>
	/// <param name="confirmText"></param>
	/// <returns>a value indicating whether the user confirmed or cancelled/closed dialog.</returns>
	public Task<bool> ConfirmDialogAsync(string title, string message, string confirmText = "OK")
		=> ConfirmDialogAsync(title, message, confirmText, CancellationToken.None);

	public Task<bool> ConfirmDialogAsync(string title, string message, string confirmText, CancellationToken cancellationToken)
		=> ConfirmDialogAsync(title, message, confirmText, "Cancel", cancellationToken);

	/// <summary>
	/// Show confirm dialog whose second button is named by the caller, and await user interaction result
	/// </summary>
	/// <param name="title"> dialog title</param>
	/// <param name="message"></param>
	/// <param name="confirmText"> the button that confirms, such as "Cancel Subscription"</param>
	/// <param name="cancelText"> the button that declines, such as "Keep Subscription"; the other overloads name it "Cancel"</param>
	/// <returns>a value indicating whether the user confirmed or declined/closed dialog.</returns>
	public Task<bool> ConfirmDialogAsync(string title, string message, string confirmText, string cancelText)
		=> ConfirmDialogAsync(title, message, confirmText, cancelText, CancellationToken.None);

	public Task<bool> ConfirmDialogAsync(string title, string message, string confirmText, string cancelText, CancellationToken cancellationToken)
		=> ConfirmDialogAsync(title, message, confirmText, cancelText, ConfirmAction.Normal, cancellationToken);

	/// <summary>
	/// Show confirm dialog whose buttons are named by the caller and whose confirming button is drawn for what it does, and await user interaction result
	/// </summary>
	/// <param name="title"> dialog title</param>
	/// <param name="message"></param>
	/// <param name="confirmText"> the button that confirms, such as "Cancel Subscription"</param>
	/// <param name="cancelText"> the button that declines, such as "Keep Subscription"</param>
	/// <param name="action"> what confirming does; <see cref="ConfirmAction.Destructive"/> draws the confirming button red, <see cref="ConfirmAction.Normal"/> green as the other overloads do</param>
	/// <param name="cancellationToken">Cancels and closes the modal interaction.</param>
	/// <returns>a value indicating whether the user confirmed or declined/closed dialog.</returns>
	public async Task<bool> ConfirmDialogAsync(string title, string message, string confirmText, string cancelText, ConfirmAction action, CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNullOrWhitespace(cancelText, nameof(cancelText));
		Guard.Argument(Enum.IsDefined(action), nameof(action), "Unknown confirm action");
		Dictionary<string, object> parameters = new Dictionary<string, object> {
			{ nameof(Confirm.Title), title },
			{ nameof(Confirm.Message), message },
			{ nameof(Confirm.ConfirmMessageText), confirmText },
			{ nameof(Confirm.CancelMessageText), cancelText },
			{ nameof(Confirm.Action), action }
		};

		var result = await _modalService.ShowAsync<Confirm>(ParameterView.FromDictionary(parameters),
			new ModalOptions { Size = ModalSize.Medium }, cancellationToken);

		return result.ResultType == ModalResultType.Ok;
	}

	/// <summary>
	/// Show a dialog with content
	/// </summary>
	/// <param name="title"> dialog title</param>
	/// <param name="message"> message content</param>
	/// <param name="cancellationToken">Cancels and closes the modal interaction.</param>
	/// <returns> a task that is complete once modal is dismissed</returns>
	public async Task DialogAsync(string title, string message, CancellationToken cancellationToken = default) {
		Dictionary<string, object> parameters = new Dictionary<string, object> {
			{ nameof(Dialog.Title), title },
			{ nameof(Dialog.Message), message },
			{ nameof(Dialog.ButtonsText), new[] { "Close" } }, {
				nameof(Dialog.Body), (RenderFragment)(builder => {
					builder.OpenComponent(0, typeof(MessageContent));
					builder.CloseComponent();
				})
			}
		};

		await _modalService.ShowAsync<Dialog>(ParameterView.FromDictionary(parameters), null, cancellationToken);
	}

	public async Task<int> DialogAsync(string title, string message, params string[] buttonText) {
		Dictionary<string, object> parameters = new Dictionary<string, object> {
			{ nameof(Dialog.Title), title },
			{ nameof(Dialog.Message), message },
			{ nameof(Dialog.ButtonsText), buttonText }, {
				nameof(Dialog.Body), (RenderFragment)(builder => {
					builder.OpenComponent(0, typeof(MessageContent));
					builder.CloseComponent();
				})
			}
		};

		ModalResult result = await _modalService.ShowAsync<Dialog>(ParameterView.FromDictionary(parameters));

		return result.GetData<int>();
	}

	/// <summary>
	/// Show a dialog with custom render fragment content
	/// </summary>
	/// <param name="content"> a render fragment to be displayed in the dialog.</param>
	/// <param name="title"> dialog title</param>
	/// <param name="confirmText"> optionally set confirm button text</param>
	/// <returns> a task that is complete once modal is dismissed</returns>
	public async Task DialogAsync(RenderFragment content, string title, string confirmText = "Close") {
		Dictionary<string, object> parameters = new Dictionary<string, object> {
			{ nameof(Dialog.Title), title },
			{ nameof(Dialog.ButtonsText), new[] { confirmText } },
			{ nameof(Dialog.Body), content }
		};

		await _modalService.ShowAsync<Dialog>(ParameterView.FromDictionary(parameters));
	}

	public async Task DialogAsync(Exception exception, string title) {
		RenderFragment body = builder => {
			builder.OpenComponent<ExceptionContent>(0);
			builder.AddAttribute(0, nameof(ExceptionContent.Exception), exception);
			builder.CloseComponent();
		};

		var parameters = new Dictionary<string, object> {
			{ nameof(Dialog.Title), title },
			{ nameof(Dialog.ButtonsText), new[] { "Close" } },
			{ nameof(Dialog.Body), body }
		};

		await _modalService.ShowAsync<Dialog>(ParameterView.FromDictionary(parameters));
	}
}
