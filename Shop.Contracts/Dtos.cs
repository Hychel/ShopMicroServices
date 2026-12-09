namespace Shop.Contracts;

// DTO для синхронних (REST) викликів між сервісами — "класичний" варіант.
public sealed record ProductDto(int Id, string Name, decimal Price);

public sealed record ReserveRequest(Guid OrderId, int ProductId, int Quantity);
public sealed record ReserveResponse(bool Success, string? Reason);

public sealed record ChargeRequest(Guid OrderId, decimal Amount, bool SimulateFailure);
public sealed record ChargeResponse(bool Success, string? Reason);
