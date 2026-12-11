using System.Collections.Generic;

namespace Sphere10.Framework.Web.Notion.V1;

public class PagesCreateParameters : IPagesCreateBodyParameters, IPagesCreateQueryParameters {
	public IParentOfPageRequest Parent { get; set; }

	public IDictionary<string, PropertyValue> Properties { get; set; }

	public IList<IBlock> Children { get; set; }

	public IPageIconRequest Icon { get; set; }

	public IPageCoverRequest Cover { get; set; }

	public string Markdown { get; set; }

	public PageTemplate Template { get; set; }

	public PagePosition Position { get; set; }
}
