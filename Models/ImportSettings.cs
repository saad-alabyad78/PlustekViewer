using System;

namespace Plustek.Dashboard.Models {
    public class ImportSettings {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public bool UniqueOnly { get; set; } = true;
        public string ZipFilePath { get; set; } = string.Empty;

        public bool IsValid() {
            if (!FromDate.HasValue || !ToDate.HasValue) {
                return true; // No date filter
            }

            return FromDate.Value <= ToDate.Value;
        }
    }
}