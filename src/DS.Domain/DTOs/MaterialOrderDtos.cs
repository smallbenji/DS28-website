using System.Text.Json.Serialization;

namespace DS.Domain.DTOs
{
    [JsonConverter(typeof(JsonStringEnumConverter<MaterialOrderState>))]
    public enum MaterialOrderState
    {
        Draft,
        Placed,
        Cancelled,
    }

    public class MaterialOrderDto
    {
        public int Id { get; set; }
        public string ActivityName { get; set; }
        public int? MaterialId { get; set; }
        public string MaterialName { get; set; }
        public string Unit { get; set; }
        public int Quantity { get; set; }
        public decimal? UnitPriceDkk { get; set; }
        public decimal? AmountDkk { get; set; }
        public decimal ReservedDkk { get; set; }
        public int? FinanceEntryId { get; set; }
        public string FinanceEntryName { get; set; }
        public MaterialOrderState State { get; set; }
        public bool CanChange { get; set; }
        public string CancelReason { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatedByName { get; set; }
        public DateTime? StatusChangedAt { get; set; }
        public string StatusChangedByName { get; set; }
    }

    public class MaterialOrderCreateDto
    {
        public int ActivityId { get; set; }
        public int MaterialId { get; set; }
        public int Quantity { get; set; }
        public int? FinanceEntryId { get; set; }
    }

    public class MaterialOrderUpdateDto
    {
        public int Quantity { get; set; }
        public int? FinanceEntryId { get; set; }
    }

    public class MaterialOrderCancelDto
    {
        public string Reason { get; set; }
    }

    public class MaterialOrderOptionsDto
    {
        public IReadOnlyList<MaterialOrderActivityDto> Activities { get; set; } = [];
        public IReadOnlyList<MaterialOrderMaterialDto> Materials { get; set; } = [];
        public IReadOnlyList<MaterialOrderEntryDto> Entries { get; set; } = [];
    }

    public class MaterialOrderActivityDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class MaterialOrderMaterialDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Unit { get; set; }
        public decimal PriceDkk { get; set; }
    }

    public class MaterialOrderEntryDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal? AvailableDkk { get; set; }
    }
}
