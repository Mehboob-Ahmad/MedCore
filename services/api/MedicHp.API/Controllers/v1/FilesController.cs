using System;
using System.IO;
using System.Threading.Tasks;
using MedicHp.Application.Features.Files.Commands.CreateFileMetadata;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace MedicHp.Api.Controllers.v1;

[ApiController]
[Route("api/v1/files")]
public class FilesController : ControllerBase
{
    private readonly IMediator _mediator;

    public FilesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10MB max limit
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".pdf" };
    private static readonly string[] AllowedContentTypes = { "image/jpeg", "image/png", "image/webp", "application/pdf" };

    [HttpPost("upload")]
    [AllowAnonymous] // Allow anonymous for registration documents
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("AuthLimiter")]
    public async Task<IActionResult> UploadFile(IFormFile file, [FromForm] string purpose = "General")
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { success = false, message = "No file uploaded." });

        if (file.Length > MaxFileSizeBytes)
            return BadRequest(new { success = false, message = "File size exceeds the maximum limit of 10MB." });

        var rawExt = Path.GetExtension(file.FileName)?.ToLowerInvariant();
        if (string.IsNullOrEmpty(rawExt) || !System.Linq.Enumerable.Contains(AllowedExtensions, rawExt))
        {
            return BadRequest(new { success = false, message = "Invalid file type. Only JPG, PNG, WEBP, and PDF files are allowed." });
        }

        var contentType = file.ContentType.ToLowerInvariant();
        if (!System.Linq.Enumerable.Contains(AllowedContentTypes, contentType))
        {
            return BadRequest(new { success = false, message = "Only PDF and image files are allowed." });
        }

        // Magic-byte signature check to prevent disguised executables/scripts
        if (!await HasValidSignatureAsync(file, rawExt))
        {
            return BadRequest(new { success = false, message = "File content does not match the declared file type." });
        }

        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
        if (!Directory.Exists(uploadsFolder))
            Directory.CreateDirectory(uploadsFolder);

        // Mitigate path traversal and script execution: always generate an unpredictable cryptographically secure GUID name
        var safeFileName = $"{Guid.NewGuid():N}{rawExt}";
        var filePath = Path.Combine(uploadsFolder, safeFileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var sanitizedOriginalName = Path.GetFileName(file.FileName);
        var command = new CreateFileMetadataCommand
        {
            FileName = sanitizedOriginalName,
            StoragePath = $"/uploads/{safeFileName}",
            ContentType = contentType,
            FileSizeBytes = file.Length,
            Purpose = purpose
        };

        var fileId = await _mediator.Send(command);

        return Ok(new { success = true, fileId = fileId, url = command.StoragePath });
    }

    private static async Task<bool> HasValidSignatureAsync(IFormFile file, string ext)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var bytesRead = await stream.ReadAsync(header.AsMemory(0, header.Length));
        if (bytesRead < 4) return false;

        return ext switch
        {
            ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => bytesRead >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            ".webp" => bytesRead >= 12 && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                       && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
            ".pdf" => header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46,
            _ => false
        };
    }
}
