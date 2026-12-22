// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>A validation message for one field of a form, as the visitor reads it under that field.</summary>
/// <param name="Field">The identifier of the field the message concerns.</param>
/// <param name="Message">The message, with every token resolved.</param>
public record FormFieldMessage(string Field, string Message);
