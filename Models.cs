using System;
using System.Collections.Generic;

namespace PressingAutomatique
{
    public record Customer(int Id, string Name, string? Phone, string? Email);
    public record ServiceType(int Id, string Name, double Price);

    public class OrderView
    {
        public int Id { get; init; }
        public int CustomerId { get; init; }
        public string CustomerName { get; init; } = "";
        public DateTime CreatedAt { get; init; }
        public DateTime? PickupDate { get; init; }
        public string Status { get; init; } = "";
        public string? Notes { get; init; }
        public List<GarmentView> Garments { get; init; } = new();
        public double Total()
        {
            double sum = 0;
            foreach (var g in Garments)
                foreach (var it in g.Items)
                    sum += it.Price;
            return sum;
        }
    }

    public class GarmentView
    {
        public int Id { get; init; }
        public string Description { get; init; } = "";
        public string? Color { get; init; }
        public string? Brand { get; init; }
        public List<OrderItemView> Items { get; init; } = new();
    }

    public class OrderItemView
    {
        public int Id { get; init; }
        public string ServiceName { get; init; } = "";
        public double Price { get; init; }
    }
}
