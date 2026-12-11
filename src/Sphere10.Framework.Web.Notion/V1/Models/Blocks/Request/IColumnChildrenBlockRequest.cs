namespace Sphere10.Framework.Web.Notion.V1;

public interface ITemplateChildrenBlockRequest : IBlockObjectRequest {
}

public interface ISyncedBlockChildrenRequest : IBlockObjectRequest {
}

public interface IColumnChildrenBlockRequest : ITemplateChildrenBlockRequest, ISyncedBlockChildrenRequest {
}

public interface INonColumnBlockRequest : IBlockObjectRequest {
}
