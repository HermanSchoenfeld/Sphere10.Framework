// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>
/// A text box that holds a number: it writes its <see cref="Value"/> as text with <see cref="ToText"/>, reads typed text back with
/// <see cref="DoParse"/> and refuses text that is no number. A box writes and reads in one culture, <see cref="NumberCulture"/>,
/// so that it always reads back what it wrote.
/// </summary>
[ToolboxItem(false)]
public abstract class NumericBoxBase<T> : TextBoxEx
	where T : struct {
	public event EventHandler ValueChanged {
		add {
			this.Events.AddHandler(_valueChangedEventKey, value);
		}
		remove {
			this.Events.RemoveHandler(_valueChangedEventKey, value);
		}
	}

	private const string _defaultFormatString = "G";
	private const string _defaultNullText = "";
	private T? _value;
	private static readonly object _valueChangedEventKey = new object();
	private int _eventActive = 0;
	private string _lastValidText = string.Empty;
	private int _lastValidSelectionStart = 0;
	private int _lastValidSelectionLength = 0;

	public NumericBoxBase() {
		this.NullText = _defaultNullText;
		this.FormatString = _defaultFormatString;
	}

	/// <summary>
	/// The culture a box writes its value in and reads its text in: the regional format of the thread, which decides the currency
	/// symbol, the separators and the negative sign. The display language can differ from it and plays no part.
	/// </summary>
	protected static CultureInfo NumberCulture => CultureInfo.CurrentCulture;

	[DefaultValue(null)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
	[Category("Appearance")]
	[Bindable(BindableSupport.Yes)]
	public new T? Value {
		get => this._value;
		set {
			var previousText = Text;
			this._value = value;
			this.Text = value.HasValue ? this.ToText(value.Value) : this.NullText;
			// A normal text change already publishes the parsed value; unchanged or suppressed text still needs the setter event.
			if (Text == previousText || _eventActive > 0)
				this.OnValueChanged(EventArgs.Empty);
		}
	}

	[Browsable(false)]
	public override string Text {
		get => base.Text;
		set => base.Text = value;
	}

	[DefaultValue(_defaultNullText)]
	[Category("Appearance")]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
	public virtual string NullText {
		get; set;
	}

	[DefaultValue(_defaultFormatString)]
	[Category("Appearance")]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
	public virtual string FormatString {
		get; set;
	}

	protected override void OnTextChanged(EventArgs e) {
		if (_eventActive > 0)
			return;

		try {
			this._eventActive++;
			// See if new value is a valid Money value
			if (!IsValid(this.Text)) {
				this.GoToLastValidText();
				return;
			}

			base.OnTextChanged(e);

			if (!IsValid(this.Text)) {
				this.GoToLastValidText();
				return;
			} else
				StoreAsValidText();

			Debug.Print("Text   : {0}", this.Text);
			this.OnValueChanged(e);
		} finally {
			this._eventActive--;
		}
	}

	public void OnValueChanged(EventArgs e) {
		var handler = base.Events[_valueChangedEventKey] as EventHandler;
		if (handler != null)
			handler(this, e);

		Debug.Print("New value: {0}", this.Value);
	}

	protected override void OnLostFocus(EventArgs e) {
		base.OnLostFocus(e);
		if (this._eventActive > 0)
			return;

		try {
			this._eventActive++;

			this.Text = this.Value.HasValue ? this.ToText(this.Value.Value) : this.NullText;
			this.StoreAsValidText();
		} finally {
			this._eventActive--;
		}
	}

	protected override void OnKeyUp(System.Windows.Forms.KeyEventArgs e) {
		if (this._eventActive > 0)
			return;

		try {
			this._eventActive++;
			if (this.IsValid(this.Text))
				this.StoreAsValidText();
			else
				this.GoToLastValidText();
		} finally {
			this._eventActive--;
		}
	}

	/// <summary>Whether a text is one the box accepts: its <see cref="NullText"/>, or a number in <see cref="NumberCulture"/>.</summary>
	public bool IsValid(string text) => text == this.NullText || this.CanParse(text);

	/// <summary>Writes a value as the box shows it, in <see cref="NumberCulture"/>.</summary>
	protected abstract string ToText(T value);

	private void GoToLastValidText() {
		this.Text = this._lastValidText;
		this.SelectionStart = this._lastValidSelectionStart;
		this.SelectionLength = this._lastValidSelectionLength;
	}

	private void StoreAsValidText() {
		this._value = this.CanParse(this.Text)
			? this.DoParse(this.Text)
			: null;

		this._lastValidText = this.Text;
		this._lastValidSelectionStart = this.SelectionStart;
		this._lastValidSelectionLength = this.SelectionLength;
	}

	/// <summary>Whether a text reads as a value in <see cref="NumberCulture"/>.</summary>
	protected abstract bool CanParse(string text);

	/// <summary>Reads a text as a value in <see cref="NumberCulture"/>, or answers null when it is none.</summary>
	protected abstract T? DoParse(string text);
}
