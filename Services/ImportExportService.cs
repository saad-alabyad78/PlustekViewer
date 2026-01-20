// File: Plustek.Dashboard/Services/ImportExportService.cs
using Plustek.Dashboard.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;

namespace Plustek.Dashboard.Services {
    public class ImportExportService {
        private readonly string _databaseDirectory;
        private readonly string _databasePath;

        public ImportExportService(string databasePath) {
            _databasePath = databasePath;
            _databaseDirectory = Path.GetDirectoryName(databasePath) ?? string.Empty;
        }

        public async Task<string> ExportDatabaseAsync(string zipPath) {
            return await Task.Run(() => {
                try {
                    Console.WriteLine($"[Export] Starting export to: {zipPath}");

                    if (!File.Exists(_databasePath)) {
                        throw new FileNotFoundException("Database file not found", _databasePath);
                    }

                    // Delete existing zip if exists
                    if (File.Exists(zipPath)) {
                        File.Delete(zipPath);
                    }

                    using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create)) {
                        // Add database file
                        archive.CreateEntryFromFile(_databasePath, Path.GetFileName(_databasePath));
                        Console.WriteLine($"[Export] Added database file");

                        // Add all folders in the database directory
                        var directories = Directory.GetDirectories(_databaseDirectory);

                        foreach (var dir in directories) {
                            var files = Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories);

                            foreach (var file in files) {
                                string relativePath = Path.GetRelativePath(_databaseDirectory, file);
                                archive.CreateEntryFromFile(file, relativePath);
                            }
                        }

                        Console.WriteLine($"[Export] Added {directories.Length} folders");
                    }

                    Console.WriteLine($"[Export] Export completed successfully");
                    return zipPath;
                }
                catch (Exception ex) {
                    Console.WriteLine($"[Export] Error: {ex.Message}");
                    throw;
                }
            });
        }

        public async Task<ImportResult> ImportDatabaseAsync(ImportSettings settings) {
            return await Task.Run(() => {
                var result = new ImportResult();
                string tempDir = Path.Combine(Path.GetTempPath(), $"PlustekImport_{Guid.NewGuid()}");

                try {
                    Console.WriteLine($"[Import] Starting import from: {settings.ZipFilePath}");

                    // Extract ZIP to temp directory
                    Directory.CreateDirectory(tempDir);
                    ZipFile.ExtractToDirectory(settings.ZipFilePath, tempDir);
                    Console.WriteLine($"[Import] Extracted to temp: {tempDir}");

                    // Find the database file in extracted content
                    string importedDbPath = Path.Combine(tempDir, "SyrianIDDatabase.xlsx");

                    if (!File.Exists(importedDbPath)) {
                        throw new FileNotFoundException("Database file not found in ZIP");
                    }

                    // Load records from imported database
                    var importedRecords = LoadRecordsFromExcel(importedDbPath);
                    Console.WriteLine($"[Import] Found {importedRecords.Count} records in imported database");

                    // Apply date filter
                    if (settings.FromDate.HasValue || settings.ToDate.HasValue) {
                        importedRecords = FilterRecordsByDate(importedRecords, settings.FromDate, settings.ToDate);
                        Console.WriteLine($"[Import] After date filter: {importedRecords.Count} records");
                    }

                    // Get unique National IDs
                    var uniqueNationalIds = settings.UniqueOnly
                        ? GetUniqueNationalIds(importedRecords)
                        : importedRecords.Select(r => r.NationalId).ToList();

                    Console.WriteLine($"[Import] Unique National IDs: {uniqueNationalIds.Count}");

                    // Copy image folders for unique IDs
                    int copiedFolders = CopyImageFolders(tempDir, _databaseDirectory, uniqueNationalIds);
                    Console.WriteLine($"[Import] Copied {copiedFolders} image folders");

                    // Merge records into existing database
                    int imported = MergeRecordsIntoDatabase(importedRecords);

                    result.Success = true;
                    result.RecordsImported = imported;
                    result.RecordsSkipped = importedRecords.Count - imported;

                    Console.WriteLine($"[Import] Import completed: {imported} imported, {result.RecordsSkipped} skipped");

                }
                catch (Exception ex) {
                    result.Success = false;
                    result.ErrorMessage = ex.Message;
                    Console.WriteLine($"[Import] Error: {ex.Message}");
                }
                finally {
                    // Clean up temp directory
                    try {
                        if (Directory.Exists(tempDir)) {
                            Directory.Delete(tempDir, true);
                        }
                    }
                    catch { }
                }

                return result;
            });
        }

        private List<DatabaseRecord> LoadRecordsFromExcel(string excelPath) {
            var records = new List<DatabaseRecord>();

            using var workbook = new XLWorkbook(excelPath);
            var worksheet = workbook.Worksheet(1);
            var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;

            for (int row = 2; row <= lastRow; row++) {
                try {
                    var record = new DatabaseRecord {
                        NationalId = worksheet.Cell(row, 1).GetString(),
                        FirstName = worksheet.Cell(row, 2).GetString(),
                        FatherName = worksheet.Cell(row, 3).GetString(),
                        LastName = worksheet.Cell(row, 4).GetString(),
                        MotherName = worksheet.Cell(row, 5).GetString(),
                        BirthInfo = worksheet.Cell(row, 6).GetString(),
                    };

                    var scannedAtStr = worksheet.Cell(row, 7).GetString();
                    if (DateTime.TryParse(scannedAtStr, out DateTime scannedAt)) {
                        record.ScannedAt = scannedAt;
                    }

                    records.Add(record);
                }
                catch { }
            }

            return records;
        }

        private List<DatabaseRecord> FilterRecordsByDate(List<DatabaseRecord> records, DateTime? fromDate, DateTime? toDate) {
            return records.Where(r => {
                if (fromDate.HasValue && r.ScannedAt < fromDate.Value) {
                    return false;
                }
                if (toDate.HasValue && r.ScannedAt > toDate.Value.AddDays(1).AddSeconds(-1)) {
                    return false;
                }
                return true;
            }).ToList();
        }

        private List<string> GetUniqueNationalIds(List<DatabaseRecord> records) {
            return records
                .GroupBy(r => r.NationalId)
                .Select(g => g.OrderByDescending(r => r.ScannedAt).First().NationalId)
                .ToList();
        }

        private int CopyImageFolders(string sourceDir, string destinationDir, List<string> nationalIds) {
            int copiedCount = 0;

            foreach (var nationalId in nationalIds) {
                string sourceFolderPath = Path.Combine(sourceDir, nationalId);
                string destFolderPath = Path.Combine(destinationDir, nationalId);

                if (Directory.Exists(sourceFolderPath)) {
                    try {
                        // Create destination folder if it doesn't exist
                        Directory.CreateDirectory(destFolderPath);

                        // Copy all files
                        foreach (var file in Directory.GetFiles(sourceFolderPath)) {
                            string destFile = Path.Combine(destFolderPath, Path.GetFileName(file));
                            File.Copy(file, destFile, overwrite: true);
                        }

                        copiedCount++;
                    }
                    catch (Exception ex) {
                        Console.WriteLine($"[Import] Error copying folder {nationalId}: {ex.Message}");
                    }
                }
            }

            return copiedCount;
        }

        private int MergeRecordsIntoDatabase(List<DatabaseRecord> records) {
            int importedCount = 0;

            try {
                IXLWorkbook workbook;
                IXLWorksheet worksheet;

                // Check if database exists
                if (!System.IO.File.Exists(_databasePath)) {
                    // Create new database
                    Console.WriteLine($"[Import] Database doesn't exist, creating new one");
                    workbook = new XLWorkbook();
                    worksheet = workbook.Worksheets.Add("Syrian IDs");

                    // Create headers
                    worksheet.Cell(1, 1).Value = "National ID";
                    worksheet.Cell(1, 2).Value = "First Name";
                    worksheet.Cell(1, 3).Value = "Father Name";
                    worksheet.Cell(1, 4).Value = "Last Name";
                    worksheet.Cell(1, 5).Value = "Mother Name";
                    worksheet.Cell(1, 6).Value = "Birth Info";
                    worksheet.Cell(1, 7).Value = "Scanned At";

                    // Style headers
                    var headerRange = worksheet.Range(1, 1, 1, 7);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;
                    headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                } else {
                    // Open existing database
                    workbook = new XLWorkbook(_databasePath);
                    worksheet = workbook.Worksheet(1);
                }

                foreach (var record in records) {
                    // Check if record exists and was scanned within last 5 minutes
                    int existingRow = FindLatestRecordRow(worksheet, record.NationalId);

                    bool shouldAdd = true;

                    if (existingRow > 0) {
                        var scannedAtStr = worksheet.Cell(existingRow, 7).GetString();
                        if (DateTime.TryParse(scannedAtStr, out DateTime lastScannedAt)) {
                            if (DateTime.Now.Subtract(lastScannedAt).TotalMinutes < 5) {
                                shouldAdd = false;
                            }
                        }
                    }

                    if (shouldAdd) {
                        int newRow = worksheet.LastRowUsed().RowNumber() + 1;
                        worksheet.Cell(newRow, 1).Value = record.NationalId;
                        worksheet.Cell(newRow, 2).Value = record.FirstName;
                        worksheet.Cell(newRow, 3).Value = record.FatherName;
                        worksheet.Cell(newRow, 4).Value = record.LastName;
                        worksheet.Cell(newRow, 5).Value = record.MotherName;
                        worksheet.Cell(newRow, 6).Value = record.BirthInfo;
                        worksheet.Cell(newRow, 7).Value = record.ScannedAt.ToString("yyyy-MM-dd HH:mm:ss");

                        importedCount++;
                    }
                }

                worksheet.Columns().AdjustToContents();
                workbook.SaveAs(_databasePath);
                workbook.Dispose();

            }
            catch (Exception ex) {
                Console.WriteLine($"[Import] Error merging records: {ex.Message}");
                throw;
            }

            return importedCount;
        }

        private int FindLatestRecordRow(IXLWorksheet worksheet, string nationalId) {
            var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;
            int foundRow = 0;
            DateTime latestScannedAt = DateTime.MinValue;

            for (int row = 2; row <= lastRow; row++) {
                var cellValue = worksheet.Cell(row, 1).GetString();
                if (cellValue == nationalId) {
                    var scannedAtCell = worksheet.Cell(row, 7).GetString();

                    if (DateTime.TryParse(scannedAtCell, out DateTime scannedAt)) {
                        if (scannedAt > latestScannedAt) {
                            latestScannedAt = scannedAt;
                            foundRow = row;
                        }
                    } else {
                        if (foundRow == 0) {
                            foundRow = row;
                        }
                    }
                }
            }

            return foundRow;
        }
    }
}