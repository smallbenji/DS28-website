using System.Text.Json.Serialization;

namespace DS.Domain.Models;

[JsonConverter(typeof(JsonStringEnumConverter<MaterialKind>))]
public enum MaterialKind
{
    Consumable = 1,
    Equipment = 2,
}

[JsonConverter(typeof(JsonStringEnumConverter<MaterialRequestStatus>))]
public enum MaterialRequestStatus
{
    Pending = 1,
    Question = 2,
    Approved = 3,
    Rejected = 4,
}

[JsonConverter(typeof(JsonStringEnumConverter<MaterialSource>))]
public enum MaterialSource
{
    Purchase = 1,
    Stock = 2,
    Loan = 3,
}

[JsonConverter(typeof(JsonStringEnumConverter<MaterialLineStatus>))]
public enum MaterialLineStatus
{
    Approved = 1,
    Procured = 2,
    Packed = 3,
}

public class Material : IAuditableEntity, ISoftDeleteable
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string Url { get; set; }
    public string Unit { get; set; } = "stk.";
    public MaterialKind Kind { get; set; } = MaterialKind.Consumable;
    public string Supplier { get; set; }
    public decimal Price { get; set; }

    public DateTime? FullyPurchasedAt { get; set; }
    public string FullyPurchasedByUserId { get; set; }
    public string BuyerUserId { get; set; }

    public List<MaterialPurchase> Purchases { get; set; } = [];
    public List<MaterialRequest> Requests { get; set; } = [];

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public class MaterialPurchase : IAuditableEntity, ISoftDeleteable
{
    public int Id { get; set; }
    public int MaterialId { get; set; }
    public Material Material { get; set; }
    public int Quantity { get; set; }
    public decimal TotalPriceDkk { get; set; }
    public string PurchasedByUserId { get; set; }
    public DateOnly PurchasedOn { get; set; }
    public string Supplier { get; set; }
    public string Note { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public class MaterialRequest : IAuditableEntity, ISoftDeleteable
{
    public int Id { get; set; }
    public int ActivityId { get; set; }
    public Activity Activity { get; set; }
    public string Title { get; set; }
    public string Url { get; set; }
    public int Quantity { get; set; }
    public string Note { get; set; }
    public decimal? SuggestedPriceDkk { get; set; }

    public MaterialRequestStatus Status { get; set; } = MaterialRequestStatus.Pending;
    public string RejectionReason { get; set; }
    public string Question { get; set; }
    public string Answer { get; set; }

    public int? MaterialId { get; set; }
    public Material Material { get; set; }
    public MaterialSource? Source { get; set; }
    public MaterialLineStatus? LineStatus { get; set; }
    public int? FinanceEntryId { get; set; }

    public List<MaterialRequestCampDay> CampDays { get; set; } = [];

    public string CreatedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string ReviewedByUserId { get; set; }
    public DateTime? QuestionAskedAt { get; set; }
    public string QuestionAskedByUserId { get; set; }
    public DateTime? AnsweredAt { get; set; }
    public string AnsweredByUserId { get; set; }
    public DateTime? StatusChangedAt { get; set; }
    public string StatusChangedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public class MaterialRequestCampDay
{
    public int MaterialRequestId { get; set; }
    public MaterialRequest MaterialRequest { get; set; }
    public int CampDayId { get; set; }
    public CampDay CampDay { get; set; }
}
