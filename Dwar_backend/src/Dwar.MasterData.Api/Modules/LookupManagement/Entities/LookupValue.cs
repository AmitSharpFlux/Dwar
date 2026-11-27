using Dwar.MasterData.Api.Common;

namespace Dwar.MasterData.Api.Modules.LookupManagement.Entities;

public sealed class LookupValue : AuditableEntity
{
    public Guid LookupTypeId { get; set; }
    public LookupType LookupType { get; set; } = null!;
    public string Code { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}
