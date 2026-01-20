// File: Plustek.Dashboard/Services/ExcelDatabaseService.cs
using ClosedXML.Excel;
using Plustek.Dashboard.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Plustek.Dashboard.Services {
    public class ExcelDatabaseService {
        private readonly string _databasePath;

        public ExcelDatabaseService(string databasePath) {
            _databasePath = databasePath;
        }

        public async Task<List<DatabaseRecord>> LoadRecordsAsync() {
            return await Task.Run(() => {
                var records = new List<DatabaseRecord>();

                try {
                    if (!File.Exists(_databasePath)) {
                        Console.WriteLine($"[ExcelDB] Database not found: {_databasePath}");
                        return records;
                    }

                    using var workbook = new XLWorkbook(_databasePath);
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
                            } else {
                                record.ScannedAt = DateTime.MinValue;
                            }

                            records.Add(record);
                        }
                        catch (Exception ex) {
                            Console.WriteLine($"[ExcelDB] Error reading row {row}: {ex.Message}");
                        }
                    }

                    Console.WriteLine($"[ExcelDB] Loaded {records.Count} records");
                }
                catch (Exception ex) {
                    Console.WriteLine($"[ExcelDB] Error loading database: {ex.Message}");
                    throw;
                }

                return records;
            });
        }

        public async Task<int> GetRecordCountAsync() {
            return await Task.Run(() => {
                try {
                    if (!File.Exists(_databasePath)) {
                        return 0;
                    }

                    using var workbook = new XLWorkbook(_databasePath);
                    var worksheet = workbook.Worksheet(1);
                    return (worksheet.LastRowUsed()?.RowNumber() ?? 1) - 1;
                }
                catch {
                    return 0;
                }
            });
        }

        public string GetDatabasePath() => _databasePath;

        public bool ValidateDatabaseStructure() {
            try {
                if (!File.Exists(_databasePath)) {
                    return false;
                }

                using var workbook = new XLWorkbook(_databasePath);
                var worksheet = workbook.Worksheet(1);

                // Check headers
                var expectedHeaders = new[] {
                    "National ID", "First Name", "Father Name",
                    "Last Name", "Mother Name", "Birth Info", "Scanned At"
                };

                for (int i = 0; i < expectedHeaders.Length; i++) {
                    var header = worksheet.Cell(1, i + 1).GetString();
                    if (header != expectedHeaders[i]) {
                        return false;
                    }
                }

                return true;
            }
            catch {
                return false;
            }
        }
    }
}