using Microsoft.AspNetCore.Mvc;

namespace FinanceProcessor.API.Models;

public class UploadFileFormRequest
{
    [FromForm(Name = "file")]
    public required IFormFile File { get; set; }
}
