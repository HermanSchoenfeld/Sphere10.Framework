// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Xml.Serialization;

namespace Sphere10.Framework.Data.Forms;

/// <summary>
/// A row of columns, the element <c>&lt;Columns&gt;</c>. Each <see cref="FormColumn"/> is a cell, and a block written directly in the row is a
/// cell of its own.
/// </summary>
[XmlRoot("Columns")]
public sealed record FormColumns : FormContainer;
