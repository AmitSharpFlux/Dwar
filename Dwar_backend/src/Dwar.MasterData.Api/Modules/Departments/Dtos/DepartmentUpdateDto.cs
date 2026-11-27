using System.ComponentModel.DataAnnotations;

namespace Dwar.MasterData.Api.Modules.Departments.Dtos;

public sealed class DepartmentUpdateDto
{
    [Required, MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Range(0, 100000)]
    public int SortOrder { get; set; }
}
