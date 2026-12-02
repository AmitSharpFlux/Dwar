using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Notifications.Entities;
using Dwar.Resident.Api.Modules.Notifications.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Notifications.Controllers;

public sealed class DeviceRequest
{
    [Required, StringLength(512, MinimumLength = 20)]
    public string Token { get; set; } = string.Empty;

    [StringLength(20)]
    public string Platform { get; set; } = "android";

    /// <summary>App language: en, mr or hi. Push notifications are sent in this language.</summary>
    [StringLength(10)]
    public string Language { get; set; } = "en";
}

public sealed class DeviceTokenRequest
{
    [Required, StringLength(512)]
    public string Token { get; set; } = string.Empty;
}

/// <summary>Phones of the signed-in user that receive push notifications.</summary>
[ApiController, Route("api/me/devices"), Authorize]
public sealed class MyDevicesController(ResidentDbContext db, TimeProvider clock) : ControllerBase
{
    /// <summary>Registers this phone (or updates its language). Called after sign-in, when Firebase issues a new token and when the user changes the app language.</summary>
    [HttpPut]
    public async Task<IActionResult> Register(DeviceRequest r, CancellationToken ct)
    {
        var user = UserId();
        var now = clock.GetUtcNow();
        var token = r.Token.Trim();
        var device = await db.DeviceTokens.SingleOrDefaultAsync(x => x.Token == token, ct);
        if (device is null)
        {
            device = new DeviceToken { Token = token, CreatedBy = user };
            db.DeviceTokens.Add(device);
        }
        else
        {
            device.UpdatedAt = now;
            device.UpdatedBy = user;
        }
        // The token now belongs to whoever is signed in on this phone.
        device.UserId = user;
        device.Platform = r.Platform.Trim().ToLowerInvariant();
        device.Language = NotificationTexts.NormalizeLanguage(r.Language);
        device.LastSeenAt = now;
        device.IsActive = true;
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<object>.Ok(new { device.Id, device.Language }));
    }

    /// <summary>Stops push to this phone (called on sign-out).</summary>
    [HttpPost("unregister")]
    public async Task<IActionResult> Unregister(DeviceTokenRequest r, CancellationToken ct)
    {
        var user = UserId();
        var device = await db.DeviceTokens.SingleOrDefaultAsync(x => x.Token == r.Token.Trim() && x.UserId == user, ct);
        if (device is { IsActive: true })
        {
            device.IsActive = false;
            device.UpdatedAt = clock.GetUtcNow();
            device.UpdatedBy = user;
            await db.SaveChangesAsync(ct);
        }
        return Ok(ApiResponse<object>.Ok(new { unregistered = device is not null }));
    }

    private Guid UserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
}
