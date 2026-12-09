namespace FinanceProcessor.Domain.Enums;

/// <summary>Where an uploaded file is in its life cycle.</summary>
public enum FileUploadStatus
{
    /// <summary>Stored and validated; waiting for the worker to import it.</summary>
    Pending = 1,

    /// <summary>The worker started importing it.</summary>
    Processing = 2,

    /// <summary>All its transactions were imported. Final state.</summary>
    Imported = 3,

    /// <summary>The import failed and was given up. Final state.</summary>
    Failed = 4
}
