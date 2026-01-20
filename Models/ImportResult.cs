namespace Plustek.Dashboard.Models {
    public class ImportResult {
        public bool Success { get; set; }
        public int RecordsImported { get; set; }
        public int RecordsSkipped { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;

        public string GetSummary() {
            if (!Success) {
                return $"Import failed: {ErrorMessage}";
            }

            return $"Successfully imported {RecordsImported} records (Skipped: {RecordsSkipped})";
        }
    }
}