using System.ComponentModel.DataAnnotations;

namespace Dwar.MasterData.Api.Modules.LookupManagement.Dtos;

public sealed class LookupTypeUpdateDto
{
    [Required, MaxLength(100)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}
