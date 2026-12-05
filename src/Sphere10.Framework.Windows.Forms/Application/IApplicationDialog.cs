// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Threading.Tasks;
using System.Windows.Forms;

namespace Sphere10.Framework.Windows.Forms;

public interface IApplicationDialog {

	DialogResult ShowDialog();

	DialogResult ShowDialog(IWin32Window parent);

#if NET9_0_OR_GREATER
	Task<DialogResult> ShowDialogAsync();

	Task<DialogResult> ShowDialogAsync(IWin32Window owner);
#else
	// .NET 8 forms have no ShowDialogAsync, so a form implementing this interface shows itself through the Framework's equivalent.
	Task<DialogResult> ShowDialogAsync() => ShowDialogAsync(null);

	Task<DialogResult> ShowDialogAsync(IWin32Window owner) {
		Guard.Ensure(this is Form, "Only a form can show itself as a dialog.");
		return FormExtensions.ShowDialogAsync((Form)this, owner);
	}
#endif

	FormStartPosition StartPosition { get; set; }

	bool Visible { get; set; }

	void Refresh();

}

