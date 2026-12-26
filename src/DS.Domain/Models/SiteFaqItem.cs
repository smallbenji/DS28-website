namespace DS.Domain.Models
{
    public class SiteFaqItem : IAuditableEntity
    {
        public int Id { get; set; }
        public string Question { get; set; }
        public string AnswerHtml { get; set; } = "";
        public int SortOrder { get; set; }
        public bool IsPublished { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
