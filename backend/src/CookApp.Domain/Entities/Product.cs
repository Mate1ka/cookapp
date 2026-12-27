namespace CookApp.Domain.Entities;

public enum BaseUnit
{
    Gram,
    Milliliter,
    Piece
}

public enum ApprovalStatus
{
    Pending,
    Approved
}

public sealed class Product
{
    private Product(string name, BaseUnit baseUnit, Guid? proposedById)
    {
        if (!Enum.IsDefined(baseUnit))
        {
            throw new ArgumentOutOfRangeException(nameof(baseUnit));
        }

        Name = Guard.Required(name, 120);
        NormalizedName = Name.ToUpperInvariant();
        BaseUnit = baseUnit;
        ProposedById = proposedById;
        ApprovalStatus = proposedById.HasValue ? ApprovalStatus.Pending : ApprovalStatus.Approved;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; }
    public string NormalizedName { get; private set; }
    public BaseUnit BaseUnit { get; private set; }
    public Guid? ProposedById { get; private set; }
    public ApprovalStatus ApprovalStatus { get; private set; }
    public bool IsArchived { get; private set; }

    public static Product Propose(string name, BaseUnit baseUnit, Guid proposedById) =>
        new(name, baseUnit, Guard.Id(proposedById));

    public static Product CreateApproved(string name, BaseUnit baseUnit) => new(name, baseUnit, null);

    public void Approve() => ApprovalStatus = ApprovalStatus.Approved;

    public void Archive() => IsArchived = true;

    public void Restore() => IsArchived = false;
}
