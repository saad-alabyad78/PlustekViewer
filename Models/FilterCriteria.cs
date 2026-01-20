using System;

namespace Plustek.Dashboard.Models {
    public class FilterCriteria {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string SearchText { get; set; } = string.Empty;

        public bool HasActiveFilters() {
            return FromDate.HasValue || ToDate.HasValue || !string.IsNullOrWhiteSpace(SearchText);
        }

        public void Clear() {
            FromDate = null;
            ToDate = null;
            SearchText = string.Empty;
        }
    }
}
