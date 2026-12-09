using Microsoft.AspNetCore.Mvc;

namespace FinanceProcessor.API.Models;

/// <summary>The form of the upload endpoint.</summary>
/// <param name="File">The CNAB file, in the form field <c>file</c>.</param>
public sealed record UploadFileFormRequest(
    [property: FromForm(Name = "file")] IFormFile File);
