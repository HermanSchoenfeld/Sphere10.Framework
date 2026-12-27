// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>
/// What a visitor sees once a form is sent: blocks whose text and links hold <c>{Field}</c> tokens. The receiver fills the tokens from
/// the bound answers, each as text and never as markup, and draws the blocks.
/// </summary>
/// <example>
/// <code>
/// &lt;Success&gt;
///   &lt;Heading level="2"&gt;Thanks, {FirstName}&lt;/Heading&gt;
///   &lt;Paragraph&gt;We will reply to &lt;Bold&gt;{Email}&lt;/Bold&gt; within one working day.&lt;/Paragraph&gt;
/// &lt;/Success&gt;
/// </code>
/// </example>
/// <remarks>It stands over <see cref="Submit.Message"/>, and <see cref="Submit.Redirect"/> wins over both.</remarks>
public sealed record Success : Container;
