// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using NUnit.Framework;

namespace Sphere10.Framework.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class UrlToolTests {

	/// <summary>The scheme is read as a browser reads it: past leading spaces and control characters, without tabs and line breaks, in lower case.</summary>
	[TestCase("https://example.com/a", "https")]
	[TestCase("MAILTO:someone@example.com", "mailto")]
	[TestCase("javascript:run()", "javascript")]
	[TestCase(" \u0001 JavaScript:run()", "javascript")]
	[TestCase("java\tscr\nipt\r:run()", "javascript")]
	[TestCase("web+app.v2-x:open", "web+app.v2-x")]
	[TestCase("page.html", null)]
	[TestCase("../folder/page.html?at=10:30", null)]
	[TestCase("/path:with/colon", null)]
	[TestCase("#section:one", null)]
	[TestCase("//example.com/a", null)]
	[TestCase("1http://example.com", null)]
	[TestCase(":nothing", null)]
	[TestCase("", null)]
	[TestCase(null, null)]
	public void GetSchemeReadsAUrlAsABrowserDoes(string url, string expected)
		=> Assert.That(Tools.Url.GetScheme(url), Is.EqualTo(expected));

	/// <summary>A link only navigates when its URL is relative or has a scheme that cannot run script in the linking page.</summary>
	[TestCase("https://example.com/a", true)]
	[TestCase("http://example.com/a", true)]
	[TestCase("mailto:someone@example.com", true)]
	[TestCase("tel:+61400000000", true)]
	[TestCase("file:///folder/page.html", true)]
	[TestCase("page.html", true)]
	[TestCase("../folder/page.html#part", true)]
	[TestCase("//example.com/a", true)]
	[TestCase("javascript:run()", false)]
	[TestCase(" java\tscript:run()", false)]
	[TestCase("vbscript:run", false)]
	[TestCase("data:text/html,<script>run()</script>", false)]
	[TestCase("", false)]
	[TestCase("   ", false)]
	[TestCase(null, false)]
	public void IsNavigableRefusesUrlsThatCanRunScript(string url, bool expected)
		=> Assert.That(Tools.Url.IsNavigable(url), Is.EqualTo(expected));


	[Test]
	public void ParseQueryString_WithJSON() {
		Assert.DoesNotThrow(() =>
			Tools.Url.ParseQueryString(
				"&siteContext=1&actionName=SqlSelect&actionParameters=%7B%22sql%22%3A+%22SELECT+%09%09%09%09%09%09FT.ID+AS+FormTypeID%2C+%09%09%09%09%09%09FC.Name+AS+FormCategoryName%2C+%09%09%09%09%09%09FT.Name+AS+FormTypeName%2C+%09%09%09%09%09%09FT.ImageBlobID+AS+PinBlobID+%09%09%09%09%09FROM+%09%09%09%09%09%09FormType+FT+INNER+JOIN+%09%09%09%09%09%09FormCategory+FC+ON+FT.FormCategoryID+%3D+FC.ID+%09%09%09%09%09ORDER+BY+%09%09%09%09%09%09FC.Name%2C+FT.Name%22%7D"));
	}

	[Test]
	public void TryParseTest() {
		var testUrl =
			"https://s3.us-west-2.amazonaws.com/secure.notion-static.com/d949b99c-eaae-4875-9523-dc697b03cfff/FunctionDerivative.cs?X-Amz-Algorithm=AWS4-HMAC-SHA256&X-Amz-Content-Sha256=UNSIGNED-PAYLOAD&X-Amz-Credential=AKIAT73L2G45EIPT3X45%2F20220531%2Fus-west-2%2Fs3%2Faws4_request&X-Amz-Date=20220531T232930Z&X-Amz-Expires=3600&X-Amz-Signature=a61e78f152657e28a02d10f8bc815c7a27d637d8be9563aaa555b7f955419314&X-Amz-SignedHeaders=host&x-id=GetObject";
		Assert.That(Tools.Url.TryParse(testUrl, out var protocol, out var port, out var host, out var path, out var queryString), Is.True);
		Assert.That(protocol, Is.EqualTo("https"));
		Assert.That(port, Is.Null);
		Assert.That(host, Is.EqualTo("s3.us-west-2.amazonaws.com"));
		Assert.That(path, Is.EqualTo("/secure.notion-static.com/d949b99c-eaae-4875-9523-dc697b03cfff/FunctionDerivative.cs"));
		Assert.That(queryString,
			Is.EqualTo(
				"?X-Amz-Algorithm=AWS4-HMAC-SHA256&X-Amz-Content-Sha256=UNSIGNED-PAYLOAD&X-Amz-Credential=AKIAT73L2G45EIPT3X45%2F20220531%2Fus-west-2%2Fs3%2Faws4_request&X-Amz-Date=20220531T232930Z&X-Amz-Expires=3600&X-Amz-Signature=a61e78f152657e28a02d10f8bc815c7a27d637d8be9563aaa555b7f955419314&X-Amz-SignedHeaders=host&x-id=GetObject"));
	}

	[Test]
	public void TryParseTest_WithPort() {
		var testUrl =
			"https://s3.us-west-2.amazonaws.com:443/secure.notion-static.com/d949b99c-eaae-4875-9523-dc697b03cfff/FunctionDerivative.cs?X-Amz-Algorithm=AWS4-HMAC-SHA256&X-Amz-Content-Sha256=UNSIGNED-PAYLOAD&X-Amz-Credential=AKIAT73L2G45EIPT3X45%2F20220531%2Fus-west-2%2Fs3%2Faws4_request&X-Amz-Date=20220531T232930Z&X-Amz-Expires=3600&X-Amz-Signature=a61e78f152657e28a02d10f8bc815c7a27d637d8be9563aaa555b7f955419314&X-Amz-SignedHeaders=host&x-id=GetObject";
		Assert.That(Tools.Url.TryParse(testUrl, out var protocol, out var port, out var host, out var path, out var queryString), Is.True);
		Assert.That(protocol, Is.EqualTo("https"));
		Assert.That(port, Is.EqualTo(443));
		Assert.That(host, Is.EqualTo("s3.us-west-2.amazonaws.com"));
		Assert.That(path, Is.EqualTo("/secure.notion-static.com/d949b99c-eaae-4875-9523-dc697b03cfff/FunctionDerivative.cs"));
		Assert.That(queryString,
			Is.EqualTo(
				"?X-Amz-Algorithm=AWS4-HMAC-SHA256&X-Amz-Content-Sha256=UNSIGNED-PAYLOAD&X-Amz-Credential=AKIAT73L2G45EIPT3X45%2F20220531%2Fus-west-2%2Fs3%2Faws4_request&X-Amz-Date=20220531T232930Z&X-Amz-Expires=3600&X-Amz-Signature=a61e78f152657e28a02d10f8bc815c7a27d637d8be9563aaa555b7f955419314&X-Amz-SignedHeaders=host&x-id=GetObject"));
	}

}

