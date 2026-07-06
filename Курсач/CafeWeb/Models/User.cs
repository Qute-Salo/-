using System;
using System.Collections.Generic;

namespace CafeWeb.Models;

public partial class User
{
    public int Id { get; set; }

    public string FullName { get; set; } = null!;

    public string Role { get; set; } = null!;

    public string ContactInfo { get; set; } = null!;

    public decimal? Balance { get; set; }

    public string Password { get; set; } = null!;

    public bool IsApproved { get; set; }

    public bool IsBlocked { get; set; }

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}
