namespace FinanceProcessor.Contracts.FileUploads;

/// <summary>Import status of an upload, serialized by name.</summary>
public enum FileUploadStatus
{
    Pending = 1,
    Processing = 2,
    Imported = 3,
    Failed = 4
}
