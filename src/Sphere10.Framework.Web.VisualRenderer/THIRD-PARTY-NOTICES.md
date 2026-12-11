# Sphere10.Framework.Web.VisualRenderer third-party notices

This document accompanies the Sphere10.Framework.Web.VisualRenderer binary distribution. Its
embedded browser libraries, fonts, images and separately restored dependencies
remain subject to their own licenses. The MIT License covering Sphere10.Framework.Web.VisualRenderer
does not replace those licenses, grant rights held by third parties, or restrict
rights that their licenses grant. Preserve the applicable copyright, license
and attribution notices when redistributing those components or generated
output that includes them.

Paths beginning with `Themes/` identify the embedded resource paths in the
renderer project. The same resources may be supplied through a theme CDN or
exported into a rendered site's asset directory. A component's inclusion in this
list is not a representation that every proposed use or redistribution is
licensed. This document records identified components and known provenance gaps;
it is not an exhaustive legal-clearance certificate.

## Identified components and license notices

| Component | Bundled version or identifying information | Embedded path | License and attribution source |
| --- | --- | --- | --- |
| Bootstrap, including its bundled Popper implementation | Bootstrap 5.3.3, as recorded in the JS/CSS headers; Popper revision is not separately recorded in those headers | `Themes/default/resources/bootstrap/` | MIT. Copyright (c) 2011-2024 The Bootstrap Authors. Popper: Copyright (c) 2019 Federico Zivolo. [Bootstrap license](https://github.com/twbs/bootstrap/blob/v5.3.3/LICENSE), [Popper license](https://github.com/floating-ui/floating-ui/blob/v2.11.8/LICENSE.md). |
| jQuery | 3.7.1 | `Themes/default/resources/jquery/jquery-3.7.1.min.js` | MIT. Copyright OpenJS Foundation and other contributors, https://openjsf.org/. [License](https://github.com/jquery/jquery/blob/3.7.1/LICENSE.txt). |
| DataTables and Bootstrap 5 integration | 2.0.8, as recorded in the combined-file headers | `Themes/default/resources/datatables/` | MIT. Copyright SpryMedia Ltd. Preserve the individual headers in the combined files. [License](https://datatables.net/license/mit). |
| PrismJS and included language definitions | 1.29.0 | `Themes/default/resources/prism/prism.js` and `prism.css` | MIT. Copyright (c) 2012 Lea Verou. [Versioned license](https://github.com/PrismJS/prism/blob/v1.29.0/LICENSE). |
| Mermaid | 11.12.0; the unmodified `dist/mermaid.min.js` from the official npm package, SHA-256 `07e37dfa97b337ccc85365d57eddf99b9706f09db3b59b260d0333b23b343c4b` | `Themes/.mermaid/resources/mermaid/mermaid-11.12.0.min.js` | MIT. Copyright (c) 2014-2022 Knut Sveidqvist. Complete notice retained at `Themes/.mermaid/resources/mermaid/LICENSE.txt` and packaged under `third-party/Mermaid/`. [Versioned upstream release](https://github.com/mermaid-js/mermaid/releases/tag/mermaid%4011.12.0). |
| DOMPurify bundled in Mermaid | 3.2.6, as identified in the unmodified Mermaid bundle's retained license banner | Within `Themes/.mermaid/resources/mermaid/mermaid-11.12.0.min.js` | Apache License 2.0 or Mozilla Public License 2.0. Copyright 2025 Dr.-Ing. Mario Heiderich, Cure53. Complete upstream dual-license notice retained as `DOMPurify-LICENSE.txt` beside the runtime and under `third-party/Mermaid/`. [Versioned license](https://github.com/cure53/DOMPurify/blob/3.2.6/LICENSE). |
| MathJax and its bundled resources, including fonts | 3.2.2, as recorded by the embedded MathJax version marker | `Themes/default/resources/mathjax/` | Apache License 2.0. The complete supplied license is reproduced in the package at `third-party/MathJax/LICENSE` and remains embedded at `Themes/default/resources/mathjax/LICENSE`. Preserve notices in the supplied MathJax files. [Project](https://github.com/mathjax/MathJax/tree/3.2.2). |
| FullCalendar standard bundle | 6.1.22; the unmodified `index.global.min.js` from the official `fullcalendar` npm package (package integrity `sha512-Nd5NGL2ELAQkRWMORFJIrrHJjdwlgfyw9ZXUB6O1j9biXhtDtdWZTqYS/7mk9mys10ehhNbSiwZetFZGiOC5rw==`), SHA-256 `65f927f1802cb35428b9c5e2a8d2276633880a89ee5ea5f9a7727f79892786ea` | `Themes/default/resources/fullcalendar/index.global.min.js` | MIT. Copyright (c) 2021 Adam Shaw. Complete notice retained at `Themes/default/resources/fullcalendar/LICENSE.md` and packaged under `third-party/FullCalendar/`. [Versioned upstream release](https://github.com/fullcalendar/fullcalendar/releases/tag/v6.1.22). |
| Preact bundled in FullCalendar | Revision is not separately recorded in the unmodified FullCalendar bundle, which exposes it as `FullCalendar.Preact` | Within `Themes/default/resources/fullcalendar/index.global.min.js` | MIT. Copyright (c) 2015-present Jason Miller. [License](https://github.com/preactjs/preact/blob/main/LICENSE). |
| Frappe Gantt | 1.2.2; the unmodified `dist/frappe-gantt.umd.js` and `dist/frappe-gantt.css` from the official `frappe-gantt` npm package (package integrity `sha512-1+uPNRa92LBIeKiZCVhJMiGIifJk5ONaoerXI8eBREXWRZGGoTJR5ATpMpsnAQcyBA6Gnq5wIht4eL+e4eHMBA==`), SHA-256 `f5b9de3b618b72e675dfa7f159f2091fcf2055e62826309dfc4604d7ca649e41` and `74ccfd2390849e729cda95a358439f003b79b94770ff732713217bc8045e7a69` | `Themes/default/resources/frappe-gantt/` | MIT. Copyright (c) 2024 Frappe Technologies Pvt. Ltd. Complete notice retained at `Themes/default/resources/frappe-gantt/license.txt` and packaged under `third-party/FrappeGantt/`. [Versioned upstream release](https://github.com/frappe/gantt/releases/tag/v1.2.2). |
| Chart.js | 4.6.3; the unmodified `dist/chart.umd.min.js` from the official `chart.js` npm package (package integrity `sha512-KbF9XJ3USE/eqhh5yNJh5fNIu/yDtVabYaNk2SueG86wpmN4XPAp+EAiOsTMQWdvnhUEDfvqd3RJuM37cWEKXg==`), SHA-256 `aa7281a46b2bee72d57d87f710ff7d4e085b6c44681b0eb79556dd2513c96ea8` | `Themes/default/resources/chartjs/chart.umd.min.js` | MIT. Copyright (c) 2014-2024 Chart.js Contributors. Complete notice retained at `Themes/default/resources/chartjs/LICENSE.md` and packaged under `third-party/ChartJs/`. [Versioned upstream release](https://github.com/chartjs/Chart.js/releases/tag/v4.6.3). |
| @kurkle/color bundled in Chart.js | 0.6.6, as identified in the unmodified Chart.js bundle's retained license banner | Within `Themes/default/resources/chartjs/chart.umd.min.js` | MIT. Copyright (c) Jukka Kurkela, as recorded in the retained banner. [License](https://github.com/kurkle/color/blob/main/LICENSE.md). |
| Leaflet, including its marker and layer images | 1.9.4; the unmodified `dist/leaflet.js`, `dist/leaflet.css` and `dist/images/` from the official `leaflet` npm package (package integrity `sha512-nxS1ynzJOmOlHp+iL3FyWqK89GtNL8U8rvlMOsQdTTssxZwCXh8N2NB3GDQOL+YR3XnWyZAxwQixURb+FA74PA==`), SHA-256 `db49d009c841f5ca34a888c96511ae936fd9f5533e90d8b2c4d57596f4e5641a` and `a7837102824184820dfa198d1ebcd109ff6d0ff9a2672a074b9a1b4d147d04c6` | `Themes/default/resources/leaflet/` | BSD 2-Clause. Copyright (c) 2010-2023, Volodymyr Agafonkin; Copyright (c) 2010-2011, CloudMade. The complete license, with its conditions and disclaimer, is retained at `Themes/default/resources/leaflet/LICENSE` and packaged under `third-party/Leaflet/`; keep it with redistributed copies. [Versioned upstream release](https://github.com/Leaflet/Leaflet/releases/tag/v1.9.4). |
| ES6 Promise code bundled in the X/Twitter widget script | v4.2.5+7f2b526d, as recorded in its embedded notice | Within `Themes/default/resources/x/widgets.js` | MIT for this component only. Copyright (c) 2014 Yehuda Katz, Tom Dale, Stefan Penner and contributors; conversion to ES6 API by Jake Archibald. [Versioned license](https://github.com/stefanpenner/es6-promise/blob/v4.2.5/LICENSE). This does not license the remainder of the X/Twitter bundle. |
| Microsoft.Extensions.FileProviders.Embedded | 10.0.11 is the renderer project's declared NuGet dependency; dependency resolution can supply compatible later versions | Restored as a separate NuGet dependency, not embedded theme source | MIT. Copyright (c) .NET Foundation and Contributors. All rights reserved. Preserve the Microsoft packages' own notices when bundling their binaries. [Package](https://www.nuget.org/packages/Microsoft.Extensions.FileProviders.Embedded/10.0.11), [.NET license](https://github.com/dotnet/runtime/blob/v10.0.0/LICENSE.TXT). |

The copyright notices in the table and the complete MIT permission and warranty
text below together form the MIT notices for the identified MIT components.
They apply separately to each component, with its own copyright holder, and do
not license Sphere10.Framework.Web.VisualRenderer itself, which is MIT licensed.

### MIT License

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.

## Font Awesome Pro-labeled platform icons

Files:

- `Themes/link_detect_appstores/resources/img/windows.svg`
- `Themes/link_detect_appstores/resources/img/apple.svg`
- `Themes/link_detect_appstores/resources/img/linux.svg`

The retained SVG headers identify Font Awesome Pro 6.3.0, Copyright 2023
Fonticons, Inc., and refer to a Commercial License at
[Font Awesome licensing](https://fontawesome.com/license).

Those headers have been preserved. Appropriate permission for these copies and
their redistribution must be established under the applicable third-party
terms; the Sphere10.Framework.Web.VisualRenderer license does not itself grant it. This notice
does not replace the headers with a different license or certify that a
commercial subscription covers downstream redistribution. Platform and product
names and logos remain their respective owners' trademarks.

## X/Twitter widget bundle

File: `Themes/default/resources/x/widgets.js`.

This browser bundle identifies the X/Twitter widget APIs and contains the build
marker `2615f7e52b7e0:1702314776716`. Its retained MIT notice applies to the
embedded ES6 Promise component identified above, not demonstrably to the entire
widget bundle. A complete redistribution license for the entire supplied copy
has not been established by its embedded notices.

The provider's applicable widget, developer and service terms govern their
components and services. Consult [X for Websites documentation](https://developer.x.com/en/docs/twitter-for-websites)
and the [X developer agreement and policy](https://developer.x.com/en/developer-terms/agreement-and-policy).
No permission to redistribute or relicense the complete bundle is inferred from
the MIT notice of an included dependency.

## Map tiles

No map imagery is bundled. The `default` theme's `MapTileUrl` token names the
OpenStreetMap tile server for online pages and is empty for offline pages, which
list places as text instead. Map data is copyright OpenStreetMap contributors
and available under the Open Database License; the tile server has its own
[usage policy](https://operations.osmfoundation.org/policies/tiles/). A site
with more than light traffic should set the token to a tile service it is
entitled to use and set `MapTileAttribution` to the attribution that service
requires.

## Store badges and other images with unrecorded provenance

Files:

- `Themes/link_detect_appstores/resources/img/apple-store.svg`
- `Themes/link_detect_appstores/resources/img/google-play.svg`
- `Themes/link_detect_appstores/resources/img/microsoft-store.svg`

These copies do not contain a complete license/copyright notice establishing
their provenance and redistribution rights. The application-store badge names
identify Apple, Google Play and Microsoft Store branding, respectively; that
identification does not assert who created these particular SVG copies or grant
rights in the artwork. Provider badge and trademark conditions may apply.

See the providers' [Apple marketing resources](https://developer.apple.com/app-store/marketing/guidelines/),
[Google Play badge resources](https://play.google.com/intl/en_us/badges/), and
[Microsoft Store badge guidance](https://learn.microsoft.com/en-us/windows/apps/publish/app-marketing-guidelines).
No permissive license is asserted for these files. Their provenance and any
necessary permissions must be resolved before relying on them for a particular
redistribution.

## Redistribution and generated assets

Keep this notice, the renderer license and applicable third-party license files
with redistributed binaries. If generated HTML, themes or exported asset bundles
include third-party software or artwork, preserve the notices and satisfy the
terms for those included components. Rendering user content does not transfer
ownership of that content to the third-party software authors.

Serving an asset through a CDN does not change its license or remove applicable
attribution and permission requirements. A consuming application can use other
themes and lawfully obtained assets, subject to its own licenses and the renderer
license. Additional NuGet/runtime dependencies and application-supplied assets
have their own notices; the consuming distribution must retain those as well.
