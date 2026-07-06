using System;
using System.Collections.Generic;

namespace CafeWeb.Models;

public partial class Warehouse
{
    public int Id { get; set; }

    public string ProductName { get; set; } = null!;

    public decimal Quantity { get; set; }

    public string Unit { get; set; } = null!;

    public virtual ICollection<RecipeIngredient> RecipeIngredients { get; set; } = new List<RecipeIngredient>();
}
