using Dwar.MasterData.Api.Common;

namespace Dwar.MasterData.Api.Modules.LookupManagement.Entities;

public sealed class LookupType : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ICollection<LookupValue> Values { get; set; } = new List<LookupValue>();
}
