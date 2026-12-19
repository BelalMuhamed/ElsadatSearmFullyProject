using Domain.Entities.Users;

namespace Domain.Entities;

/// <summary>A user who keeps a warehouse (D150). A warehouse has any number of keepers, all with the same rights; a user may keep several.</summary>
public class WarehouseKeeper
{
    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
}
