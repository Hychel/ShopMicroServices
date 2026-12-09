namespace Shop.Consumer.Projection;

public sealed class OrderView
{
    public Guid Id { get; set; }
    public string Customer { get; set; } = "";
    public string Status { get; set; } = "Created";
    public decimal Total { get; set; }
    public string? Note { get; set; }
    public List<string> Items { get; } = new();

    public OrderView Clone()
    {
        var copy = new OrderView
        {
            Id = Id,
            Customer = Customer,
            Status = Status,
            Total = Total,
            Note = Note
        };
        copy.Items.AddRange(Items);
        return copy;
    }

    public override string ToString()
    {
        return $"[ЗАМОВЛЕННЯ {Id.ToString()[..8]}] " +
               $"{Customer} | {Status} | {Items.Count} позицій | " +
               $"{Total:0.00} грн | {string.Join(", ", Items)}";
    }
}
