using System;
using System.Collections.Generic;

namespace CafeWeb.Models;

public partial class RecipeIngredient
{
    public int Id { get; set; }

    public int MenuItemId { get; set; }

    public int WarehouseId { get; set; }

    public decimal RequiredQuantity { get; set; }

    public virtual MenuItem MenuItem { get; set; } = null!;

    public virtual Warehouse Warehouse { get; set; } = null!;
}
