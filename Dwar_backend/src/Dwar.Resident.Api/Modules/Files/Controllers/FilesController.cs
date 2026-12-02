using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Common.Authorization;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Files.Services;
using Dwar.Resident.Api.Modules.Residents.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;

namespace Dwar.Resident.Api.Modules.Files.Controllers;

public sealed class UploadForm
{
    [Required]
    public IFormFile? File { get; set; }

    /// <summary>VISITOR_PHOTO, DAILY_HELP_PHOTO, PROFILE_PHOTO or RESIDENT_DOCUMENT.</summary>
    [Required, StringLength(30)]
    public string Purpose { get; set; } = string.Empty;
}

public sealed class PhotoRequest
{
    [Required]
    public Guid? FileId { get; set; }
}

public sealed class DocumentRequest
{
    [Required]
    public Guid? FileId { get; set; }

    /// <summary>ID_PROOF, ADDRESS_PROOF, AGREEMENT or OTHER.</summary>
    [Required, StringLength(30)]
    public string DocumentType { get; set; } = "OTHER";
}

/// <summary>
/// Upload first (POST api/files, multipart), then pass the returned id when saving a visit, daily help, document or
/// profile photo. Files are shown through the signed links in those records.
/// </summary>
[ApiController, Route("api/files")]
public sealed class FilesController(FileService files, FileLinks links, IFileStorage storage, ResidentDbContext db) : ControllerBase
{
    // Multipart overhead on top of the largest accepted file.
    private const long RequestLimit = 11 * 1024 * 1024;

    [HttpPost, Authorize, RequestSizeLimit(RequestLimit), RequestFormLimits(MultipartBodyLengthLimit = RequestLimit)]
    public async Task<IActionResult> Upload([FromForm] UploadForm form, CancellationToken ct)
    {
        await using var content = form.File!.OpenReadStream();
        var (file, error) = await files.UploadAsync(content, form.File.Length, form.File.FileName, form.Purpose, UserId(), ct);
        return file is null
            ? BadRequest(ApiResponse<UploadedFileDto>.Fail(error!))
            : StatusCode(201, ApiResponse<UploadedFileDto>.Ok(file, "File uploaded."));
    }

    /// <summary>The file itself, for a signed link. No sign-in needed: the signature is the permission.</summary>
    [HttpGet("{id:guid}/content"), AllowAnonymous]
    public async Task<IActionResult> Content(Guid id, [FromQuery] long exp, [FromQuery] string? sig, [FromQuery] bool download, CancellationToken ct)
    {
        if (!links.IsValid(id, exp, sig))
            return StatusCode(403, ApiResponse<object>.Fail("This link has expired. Refresh the page."));
        var file = await db.StoredFiles.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.IsActive, ct);
        if (file is null)
            return NotFound(ApiResponse<object>.Fail("File not found."));
        var age = links.SecondsLeft(exp);
        // S3 later: send the browser straight to the storage.
        if (await storage.DirectReadUrlAsync(file.StorageKey, file.FileName, file.ContentType, TimeSpan.FromSeconds(age), ct) is { } direct)
            return Redirect(direct);
        var stream = await storage.OpenReadAsync(file.StorageKey, ct);
        if (stream is null)
            return NotFound(ApiResponse<object>.Fail("File not found."));
        Response.Headers.CacheControl = $"private, max-age={age}";
        Response.Headers.XContentTypeOptions = "nosniff";
        // Files are only shown, never run: no scripts, even inside a PDF viewer.
        Response.Headers.ContentSecurityPolicy = "default-src 'none'; img-src 'self'; style-src 'unsafe-inline'; sandbox";
        var disposition = new ContentDispositionHeaderValue(download ? "attachment" : "inline");
        disposition.SetHttpFileName(file.FileName);
        Response.Headers.ContentDisposition = disposition.ToString();
        return File(stream, file.ContentType, enableRangeProcessing: true);
    }

    private Guid UserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
}

/// <summary>The signed-in user's profile photo and resident documents.</summary>
[ApiController, Route("api/me"), Authorize]
public sealed class MyFilesController(FileService files, ResidentDbContext db) : ControllerBase
{
    [HttpGet("photo")]
    public async Task<IActionResult> Photo(CancellationToken ct) =>
        Ok(ApiResponse<object>.Ok(new { photoUrl = await files.ProfilePhotoUrlAsync(UserId(), ct) }));

    [HttpPut("photo")]
    public async Task<IActionResult> SetPhoto(PhotoRequest r, CancellationToken ct)
    {
        var (url, error) = await files.SetProfilePhotoAsync(UserId(), r.FileId, ct);
        return error is null
            ? Ok(ApiResponse<object>.Ok(new { photoUrl = url }, "Profile photo updated."))
            : BadRequest(ApiResponse<object>.Fail(error));
    }

    [HttpDelete("photo")]
    public async Task<IActionResult> RemovePhoto(CancellationToken ct)
    {
        await files.SetProfilePhotoAsync(UserId(), null, ct);
        return Ok(ApiResponse<object>.Ok(new { photoUrl = (string?)null }, "Profile photo removed."));
    }

    [HttpGet("documents")]
    public async Task<IActionResult> Documents(CancellationToken ct) =>
        await MyResidentId(ct) is { } resident
            ? Ok(ApiResponse<ResidentFilesDto>.Ok(await files.ResidentFilesAsync(resident, UserId(), ct)))
            : NotFound(ApiResponse<object>.Fail("Register as a resident first."));

    [HttpPost("documents")]
    public async Task<IActionResult> AddDocument(DocumentRequest r, CancellationToken ct)
    {
        if (await MyResidentId(ct) is not { } resident)
            return NotFound(ApiResponse<object>.Fail("Register as a resident first."));
        var error = await files.AddDocumentAsync(resident, r.FileId!.Value, r.DocumentType, UserId(), ct);
        return error is null
            ? StatusCode(201, ApiResponse<ResidentFilesDto>.Ok(await files.ResidentFilesAsync(resident, UserId(), ct), "Document added."))
            : BadRequest(ApiResponse<object>.Fail(error));
    }

    [HttpDelete("documents/{id:guid}")]
    public async Task<IActionResult> RemoveDocument(Guid id, CancellationToken ct) =>
        await MyResidentId(ct) is { } resident && await files.RemoveDocumentAsync(resident, id, UserId(), ct)
            ? Ok(ApiResponse<object>.Ok(new { id }, "Document removed."))
            : NotFound(ApiResponse<object>.Fail("Document not found."));

    private Task<Guid?> MyResidentId(CancellationToken ct)
    {
        var user = UserId();
        return db.Residents.Where(x => x.UserId == user && x.IsActive).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct);
    }

    private Guid UserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
}

/// <summary>A resident's photo and documents for community admins (e.g. while approving a registration).</summary>
[ApiController, Route("api/residents/{residentId:guid}/documents"), Authorize]
public sealed class ResidentDocumentsController(FileService files, IResidentService residents) : ControllerBase
{
    [HttpGet, Authorize(Policy = PermissionCodes.ResidentsView)]
    public async Task<IActionResult> List(Guid residentId, [FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct) =>
        await residents.GetAsync(residentId, organizationId, communityId, false, ct) is { } resident
            ? Ok(ApiResponse<ResidentFilesDto>.Ok(await files.ResidentFilesAsync(resident.Id, resident.UserId, ct)))
            : NotFound(ApiResponse<object>.Fail("Resident not found."));

    [HttpPost, Authorize(Policy = PermissionCodes.ResidentsUpdate)]
    public async Task<IActionResult> Add(
        Guid residentId,
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        DocumentRequest r,
        CancellationToken ct
    )
    {
        if (await residents.GetAsync(residentId, organizationId, communityId, false, ct) is not { } resident)
            return NotFound(ApiResponse<object>.Fail("Resident not found."));
        var error = await files.AddDocumentAsync(resident.Id, r.FileId!.Value, r.DocumentType, UserId(), ct);
        return error is null
            ? StatusCode(201, ApiResponse<ResidentFilesDto>.Ok(await files.ResidentFilesAsync(resident.Id, resident.UserId, ct), "Document added."))
            : BadRequest(ApiResponse<object>.Fail(error));
    }

    [HttpDelete("{documentId:guid}"), Authorize(Policy = PermissionCodes.ResidentsUpdate)]
    public async Task<IActionResult> Remove(
        Guid residentId,
        Guid documentId,
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        CancellationToken ct
    ) =>
        await residents.GetAsync(residentId, organizationId, communityId, false, ct) is { } resident
        && await files.RemoveDocumentAsync(resident.Id, documentId, UserId(), ct)
            ? Ok(ApiResponse<object>.Ok(new { id = documentId }, "Document removed."))
            : NotFound(ApiResponse<object>.Fail("Document not found."));

    private Guid UserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
}
