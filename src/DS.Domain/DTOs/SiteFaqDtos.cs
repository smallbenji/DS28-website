namespace DS.Domain.DTOs
{
    public class SiteFaqItemDto
    {
        public int Id { get; set; }
        public string Question { get; set; }
        public string AnswerHtml { get; set; }
        public int SortOrder { get; set; }
        public bool IsPublished { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class SiteFaqItemUpsertDto
    {
        public string Question { get; set; }
        public string AnswerHtml { get; set; }
        public bool IsPublished { get; set; }
    }

    public class SiteFaqOrderDto
    {
        public List<int> Ids { get; set; } = [];
    }

    public class PublishedSiteFaqItemDto
    {
        public int Id { get; set; }
        public string Question { get; set; }
        public string AnswerHtml { get; set; }
    }
}
