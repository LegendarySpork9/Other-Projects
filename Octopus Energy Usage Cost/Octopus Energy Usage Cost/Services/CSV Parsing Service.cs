// Copyright © - 01/12/2026 - Toby Hunter
using CsvHelper;
using CsvHelper.Configuration;
using CsvHelper.TypeConversion;
using OctopusEnergyUsageCost.Models;
using System.Globalization;

namespace OctopusEnergyUsageCost.Services
{
    internal class CsvParsingService
    {
        private readonly GasConversionService _GasConversionService;

        // Sets the class's global variables.
        public CsvParsingService(GasConversionService gasConversionService)
        {
            _GasConversionService = gasConversionService;
        }

        /// <summary>
        /// Parses all CSV files and returns the collated usage records.
        /// </summary>
        public (List<UsageRecordModel> Records, string EnergyType, int DuplicatesRemoved, int FilesLoaded, int GapsDetected) ParseFiles(List<string> filePaths)
        {
            List<UsageRecordModel> allRecords = [];
            string? detectedType = null;
            int filesLoaded = 0;

            foreach (string filePath in filePaths)
            {
                try
                {
                    string? headerLine = FindHeaderLine(filePath);

                    if (headerLine == null)
                    {
                        Console.WriteLine(
                            "Warning: Skipping '{0}' - no recognisable header found.",
                            Path.GetFileName(filePath));

                        continue;
                    }

                    string fileType = DetectEnergyType(headerLine);

                    if (fileType == "Unknown")
                    {
                        Console.WriteLine(
                            "Warning: Skipping '{0}' - unrecognised CSV format.",
                            Path.GetFileName(filePath));

                        continue;
                    }

                    if (detectedType == null)
                    {
                        detectedType = fileType;
                    }

                    else if (detectedType != fileType)
                    {
                        Console.WriteLine("Error: Cannot mix electricity and gas files. All files must be the same energy type.");

                        return (
                            [],
                            detectedType,
                            0,
                            0,
                            0);
                    }

                    List<UsageRecordModel> records = ReadCsvFile(
                        filePath,
                        fileType);
                    allRecords.AddRange(records);
                    filesLoaded++;

                    Console.WriteLine(
                        "Loaded {0:N0} records from '{1}'.",
                        records.Count,
                        Path.GetFileName(filePath));
                }

                catch (Exception ex)
                {
                    Console.WriteLine(
                        "Warning: Could not parse '{0}': {1}",
                        Path.GetFileName(filePath),
                        ex.Message);
                }
            }

            int totalBeforeDedup = allRecords.Count;

            allRecords = [.. allRecords.GroupBy(r => r.Start.UtcDateTime)
                .Select(g => g.First())
                .OrderBy(r => r.Start)];

            int duplicatesRemoved = totalBeforeDedup - allRecords.Count;
            int gapsDetected = DetectGaps(allRecords);

            return (
                allRecords,
                detectedType ?? "Unknown",
                duplicatesRemoved,
                filesLoaded,
                gapsDetected);
        }

        /// <summary>
        /// Detects missing half-hourly readings in the sorted records.
        /// </summary>
        private static int DetectGaps(List<UsageRecordModel> records)
        {
            if (records.Count < 2)
            {
                return 0;
            }

            int gaps = 0;

            for (int i = 1; i < records.Count; i++)
            {
                TimeSpan interval = records[i].Start.UtcDateTime - records[i - 1].Start.UtcDateTime;

                if (interval > TimeSpan.FromMinutes(30))
                {
                    int missedSlots = (int)(interval.TotalMinutes / 30) - 1;
                    gaps += missedSlots;
                }
            }

            return gaps;
        }

        /// <summary>
        /// Finds the header line in a CSV file, skipping any preamble lines.
        /// </summary>
        private static string? FindHeaderLine(string filePath)
        {
            foreach (string line in File.ReadLines(filePath))
            {
                if (line.Contains(
                    "Consumption",
                    StringComparison.OrdinalIgnoreCase))
                {
                    return line;
                }
            }

            return null;
        }

        /// <summary>
        /// Counts the number of lines to skip before the header row.
        /// </summary>
        private static int CountLinesToSkip(string filePath)
        {
            int linesToSkip = 0;

            foreach (string line in File.ReadLines(filePath))
            {
                if (line.Contains(
                    "Consumption",
                    StringComparison.OrdinalIgnoreCase))
                {
                    return linesToSkip;
                }

                linesToSkip++;
            }

            return 0;
        }

        /// <summary>
        /// Detects the energy type from the CSV header row.
        /// </summary>
        private static string DetectEnergyType(string header)
        {
            if (header.Contains(
                "(kWh)",
                StringComparison.OrdinalIgnoreCase))
            {
                return "Electricity";
            }

            if (header.Contains(
                "(m³)",
                StringComparison.OrdinalIgnoreCase) || header.Contains(
                    "(m3)",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "Gas";
            }

            return "Unknown";
        }

        /// <summary>
        /// Reads a single CSV file and returns a list of usage records.
        /// </summary>
        private List<UsageRecordModel> ReadCsvFile(
            string filePath,
            string energyType)
        {
            CsvConfiguration config = new(CultureInfo.InvariantCulture)
            {
                TrimOptions = TrimOptions.Trim,
                HasHeaderRecord = true,
                MissingFieldFound = null,
                HeaderValidated = null,
                PrepareHeaderForMatch = args => args.Header.ToLower()
            };

            using StreamReader reader = new(filePath);
            using CsvReader csv = new(
                reader,
                config);

            int linesToSkip = CountLinesToSkip(filePath);

            for (int i = 0; i < linesToSkip; i++)
            {
                reader.ReadLine();
            }

            if (energyType == "Gas")
            {
                csv.Context.RegisterClassMap<GasUsageMap>();
            }

            else
            {
                csv.Context.RegisterClassMap<ElectricityUsageMap>();
            }

            List<UsageRecordModel> records = [.. csv.GetRecords<UsageRecordModel>()];

            if (energyType == "Gas")
            {
                foreach (UsageRecordModel record in records)
                {
                    record.Consumption = _GasConversionService.ConvertToKWh(record.Consumption);
                }
            }

            return records;
        }

        /// <summary>
        /// CsvHelper class map for electricity CSV files.
        /// </summary>
        private sealed class ElectricityUsageMap : ClassMap<UsageRecordModel>
        {
            public ElectricityUsageMap()
            {
                Map(m => m.Consumption).Name("consumption (kwh)")
                    .TypeConverter<ScientificDecimalConverter>();
                Map(m => m.Start).Name("start");
                Map(m => m.End).Name("end");
                Map(m => m.EstimatedCost).Name("estimated cost inc. tax (p) if applicable")
                    .TypeConverter<ScientificNullableDecimalConverter>()
                    .Optional();
                Map(m => m.StandingCharge).Name("standing charge inc. tax (p) if applicable")
                    .TypeConverter<ScientificNullableDecimalConverter>()
                    .Optional();
            }
        }

        /// <summary>
        /// CsvHelper class map for gas CSV files.
        /// </summary>
        private sealed class GasUsageMap : ClassMap<UsageRecordModel>
        {
            public GasUsageMap()
            {
                Map(m => m.Consumption).Name(
                        "consumption (m³)",
                        "consumption (m3)")
                    .TypeConverter<ScientificDecimalConverter>();
                Map(m => m.Start).Name("start");
                Map(m => m.End).Name("end");
                Map(m => m.EstimatedCost).Name("estimated cost inc. tax (p) if applicable")
                    .TypeConverter<ScientificNullableDecimalConverter>()
                    .Optional();
                Map(m => m.StandingCharge).Name("standing charge inc. tax (p) if applicable")
                    .TypeConverter<ScientificNullableDecimalConverter>()
                    .Optional();
            }
        }

        /// <summary>
        /// Handles scientific notation values like 0E+00 in decimal fields.
        /// </summary>
        private sealed class ScientificDecimalConverter : DefaultTypeConverter
        {
            public override object? ConvertFromString(
                string? text,
                IReaderRow row,
                MemberMapData memberMapData)
            {
                if (string.IsNullOrWhiteSpace(text))
                {
                    return 0m;
                }

                return decimal.Parse(
                    text.Trim(),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture);
            }
        }

        /// <summary>
        /// Handles scientific notation values in nullable decimal fields.
        /// </summary>
        private sealed class ScientificNullableDecimalConverter : DefaultTypeConverter
        {
            public override object? ConvertFromString(
                string? text,
                IReaderRow row,
                MemberMapData memberMapData)
            {
                if (string.IsNullOrWhiteSpace(text))
                {
                    return null;
                }

                return decimal.Parse(
                    text.Trim(),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture);
            }
        }
    }
}
