namespace Sphere10.Framework.Web.Notion.V1;

public interface IRetrieveFileUploadPathParameters {
	/// <summary>
	/// The ID of the File Upload to retrieve.
	/// </summary>
	string FileUploadId { get; set; }
}
