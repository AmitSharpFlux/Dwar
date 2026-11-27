using Dwar.MasterData.Api.Common;

namespace Dwar.MasterData.Api.Modules.Departments.Entities;

public sealed class Department : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}
