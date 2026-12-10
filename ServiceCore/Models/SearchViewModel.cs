using System.Collections.Generic;

namespace ServiceCore.Models
{
    public class GlobalSearchResult
    {
        public string Type { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
    }

    public class SearchViewModel
    {
        public string Query { get; set; } = string.Empty;
        public List<GlobalSearchResult> Results { get; set; } = new List<GlobalSearchResult>();
        public int TotalResults => Results.Count;
    }
}
