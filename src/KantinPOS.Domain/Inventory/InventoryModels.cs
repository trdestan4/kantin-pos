namespace KantinPOS.Domain.Inventory;

public enum StockMovementType { StockIntake, Sale, Return, Adjustment, CancellationReversal }
public enum StockIntakeStatus { Draft, Confirmed, Cancelled }

public sealed class InventoryLevel
{
    private InventoryLevel() { }

    public InventoryLevel(Guid productId, DateTimeOffset now)
    {
        Id = Guid.NewGuid();
        ProductId = productId;
        Quantity = 0m;
        UpdatedAtUtc = now;
    }

    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal Quantity { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public void Increase(decimal quantity, DateTimeOffset now)
    {
        if (quantity <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity));
        }

        Quantity += quantity;
        UpdatedAtUtc = now;
    }
}

public sealed class StockMovement
{
    private StockMovement()
    {
        ReferenceType = string.Empty;
    }

    public StockMovement(
        Guid productId,
        StockMovementType movementType,
        decimal quantityDelta,
        decimal quantityBefore,
        decimal quantityAfter,
        string referenceType,
        Guid referenceId,
        string? reason,
        DateTimeOffset now)
    {
        Id = Guid.NewGuid();
        ProductId = productId;
        MovementType = movementType;
        QuantityDelta = quantityDelta;
        QuantityBefore = quantityBefore;
        QuantityAfter = quantityAfter;
        ReferenceType = referenceType;
        ReferenceId = referenceId;
        Reason = reason;
        CreatedAtUtc = now;
    }

    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public StockMovementType MovementType { get; private set; }
    public decimal QuantityDelta { get; private set; }
    public decimal QuantityBefore { get; private set; }
    public decimal QuantityAfter { get; private set; }
    public string ReferenceType { get; private set; }
    public Guid ReferenceId { get; private set; }
    public string? Reason { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public Guid? CreatedByUserId { get; private set; }
}

public sealed class StockIntake
{
    private StockIntake()
    {
        Lines = new List<StockIntakeLine>();
    }

    public StockIntake(string? referenceNumber, string? notes, DateTimeOffset now)
    {
        Id = Guid.NewGuid();
        Status = StockIntakeStatus.Draft;
        ReferenceNumber = string.IsNullOrWhiteSpace(referenceNumber) ? null : referenceNumber.Trim();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        CreatedAtUtc = now;
        Lines = new List<StockIntakeLine>();
    }

    public Guid Id { get; private set; }
    public StockIntakeStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? ConfirmedAtUtc { get; private set; }
    public DateTimeOffset? CancelledAtUtc { get; private set; }
    public string? ReferenceNumber { get; private set; }
    public string? Notes { get; private set; }
    public List<StockIntakeLine> Lines { get; private set; }

    public StockIntakeLine AddOrIncrement(Guid productId, decimal quantity)
    {
        EnsureDraft();
        if (quantity <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity));
        }

        var line = Lines.SingleOrDefault(x => x.ProductId == productId);
        if (line is null)
        {
            line = new StockIntakeLine(Id, productId, quantity);
            Lines.Add(line);
        }
        else
        {
            line.SetQuantity(line.Quantity + quantity);
        }

        return line;
    }

    public void SetLine(Guid lineId, decimal quantity)
    {
        EnsureDraft();
        Lines.Single(x => x.Id == lineId).SetQuantity(quantity);
    }

    public void RemoveLine(Guid lineId)
    {
        EnsureDraft();
        Lines.RemoveAll(x => x.Id == lineId);
    }

    public void Clear()
    {
        EnsureDraft();
        Lines.Clear();
    }

    public void Cancel(DateTimeOffset now)
    {
        EnsureDraft();
        Status = StockIntakeStatus.Cancelled;
        CancelledAtUtc = now;
    }

    public void Confirm(DateTimeOffset now)
    {
        EnsureDraft();
        if (Lines.Count == 0)
        {
            throw new InvalidOperationException("Cannot confirm an empty stock intake.");
        }

        Status = StockIntakeStatus.Confirmed;
        ConfirmedAtUtc = now;
    }

    public void EnsureDraft()
    {
        if (Status != StockIntakeStatus.Draft)
        {
            throw new InvalidOperationException($"Stock intake is {Status}.");
        }
    }
}

public sealed class StockIntakeLine
{
    private StockIntakeLine() { }

    public StockIntakeLine(Guid stockIntakeId, Guid productId, decimal quantity)
    {
        Id = Guid.NewGuid();
        StockIntakeId = stockIntakeId;
        ProductId = productId;
        SetQuantity(quantity);
    }

    public Guid Id { get; private set; }
    public Guid StockIntakeId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal Quantity { get; private set; }

    public void SetQuantity(decimal quantity)
    {
        if (quantity <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        }

        Quantity = quantity;
    }
}
