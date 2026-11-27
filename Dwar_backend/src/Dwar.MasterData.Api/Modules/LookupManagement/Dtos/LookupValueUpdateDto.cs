using System.ComponentModel.DataAnnotations;

namespace Dwar.MasterData.Api.Modules.LookupManagement.Dtos;

public sealed class LookupValueUpdateDto
{
    [Required]
    public Guid LookupTypeId { get; set; }

    [Required, MaxLength(100)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Label { get; set; } = string.Empty;

    [Range(0, 100000)]
    public int SortOrder { get; set; }
}
