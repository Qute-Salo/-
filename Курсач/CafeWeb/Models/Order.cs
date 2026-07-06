using System;
using System.Collections.Generic;

namespace CafeWeb.Models;

public partial class Order
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public int TableNumber { get; set; }

    public string Status { get; set; } = null!;

    public decimal TotalCost { get; set; }

    public string PaymentStatus { get; set; } = null!;

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual User User { get; set; } = null!;
}
