// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Application;

/// <summary>Owns typed settings values, default-value restoration and persistence through their attached provider.</summary>
[XmlRoot]
[Serializable]
public abstract class SettingsObject : ObjectWithDefaultValues {

	/// <summary>Signals that these settings have been successfully saved.</summary>
	[field: NonSerialized]
	public event EventHandlerEx OnChanged;

	/// <summary>The identity of this settings record within its declared type.</summary>
	[Browsable(false)]
	[JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
	public object ID { get; set; } = null;

	/// <summary>The existing provider used to load, save or delete this record.</summary>
	[Browsable(false)]
	[XmlIgnore]
	[JsonIgnore]
	public ISettingsProvider Provider { get; set; }

	/// <summary>
	/// Applies the <see cref="DefaultValueAttribute"/> defaults, then each member's chain of <see cref="MemberDefaultAttribute"/> links, such as
	/// <see cref="EnvironmentDefaultAttribute"/>, so the first link that supplies a value wins over a <see cref="DefaultValueAttribute"/> and an
	/// initializer. A link's value of another type is converted to the member's type, as a <see cref="DefaultValueAttribute"/> value is. A link
	/// that cannot supply a value passes, and so does one whose value does not convert or that the member refuses, after a warning in
	/// <see cref="SystemLog"/>. This never throws because of a link.
	/// </summary>
	public override void RestoreDefaultValues() {
		// The attribute defaults come first, so a link that supplies a value replaces them
		base.RestoreDefaultValues();
		const BindingFlags members = BindingFlags.Instance | BindingFlags.FlattenHierarchy | BindingFlags.Public | BindingFlags.NonPublic;
		foreach (var field in GetType().GetFields(members))
			ApplyMemberDefault(field, field.FieldType);
		foreach (var property in GetType().GetProperties(members))
			if (property.CanWrite && property.GetIndexParameters().Length == 0)
				ApplyMemberDefault(property, property.PropertyType);
	}

	/// <summary>Reloads this settings instance through its attached provider.</summary>
	public virtual void Load() {
		CheckProvider();
		Provider.ReloadSetting(this);
	}

	/// <summary>Saves these settings and notifies their consumers after persistence succeeds.</summary>
	public virtual void Save() {
		CheckProvider();
		Provider.SaveSetting(this);
		NotifyChanged();
	}

	/// <summary>Awaits persistence before notifying consumers of these settings.</summary>
	public virtual async Task SaveAsync(CancellationToken cancellationToken = default) {
		cancellationToken.ThrowIfCancellationRequested();
		CheckProvider();
		await Provider.SaveSettingAsync(this, cancellationToken);
		NotifyChanged();
	}

	/// <summary>Deletes this settings record through its attached provider.</summary>
	public virtual void Delete() {
		CheckProvider();
		Provider.DeleteSetting(this);
	}

	/// <summary>Checks settings-specific constraints before a caller accepts an edit.</summary>
	public virtual Result Validate() => Result.Success;

	// Publish changes on the actual shared settings instance after its provider accepts the save.
	internal void NotifyChanged() => OnChanged?.Invoke();

	// A member's links form a chain in declared order, so the first whose value the member accepts wins and the defaults already applied follow the last
	private void ApplyMemberDefault(MemberInfo member, Type type) {
		string name = null;
		foreach (var link in member.GetCustomAttributes<MemberDefaultAttribute>()) {
			name ??= $"{GetType().Name}.{member.Name}";
			if (!link.TryGetDefault(type, name, out var value))
				continue;
			try {
				// A value of another type converts as a [DefaultValue] does, and the member's setter may still refuse it
				var converted = value is null || type.IsInstanceOfType(value) ? value : Tools.Object.ChangeType(value, type);
				if (member is FieldInfo field)
					field.SetValue(this, converted);
				else
					((PropertyInfo)member).SetValue(this, converted);
				return;
			} catch (Exception exception) when (exception is not OutOfMemoryException) {
				// Neither the value nor the refusal, whose message may repeat it, reaches the log
				SystemLog.Warning(nameof(SettingsObject), nameof(RestoreDefaultValues),
					$"The {link.Source} supplies a value that '{name}' does not accept. The next default applies.");
			}
		}
	}

	// Settings values must be attached to their persistence owner before storage operations.
	private void CheckProvider() {
		if (Provider == null)
			throw new SoftwareException("Setting cannot be saved as it is not registered with a settings provider.");
	}
}
