// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Xml.Serialization;

namespace Sphere10.Framework.Data.Forms;

/// <summary>Struck-through text, the element <c>&lt;Strikethrough&gt;</c>.</summary>
[XmlRoot("Strikethrough")]
public sealed record FormStrikethrough : FormInlineContainer;
