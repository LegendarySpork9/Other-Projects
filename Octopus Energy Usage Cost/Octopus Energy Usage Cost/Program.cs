// Copyright © - 01/12/2026 - Toby Hunter
using OctopusEnergyUsageCost.Models;
using OctopusEnergyUsageCost.Services;

namespace OctopusEnergyUsageCost
{
    internal class Program
    {
        /// <summary>
        /// Runs the application.
        /// </summary>
        static void Main(string[] args)
        {
            Console.WriteLine("Octopus Energy Usage Cost Calculator");
            Console.WriteLine("====================================");
            Console.WriteLine();

            List<string> filePaths = CollectFilePaths();

            if (filePaths.Count == 0)
            {
                Console.WriteLine("No valid CSV files found.");
                return;
            }

            decimal calorificValue = 0;
            string? energyType = PeekEnergyType(filePaths);

            if (energyType == "Gas")
            {
                calorificValue = PromptForCalorificValue();
            }

            GasConversionService _GasConversionService = new(calorificValue);
            CsvParsingService _CsvParsingService = new(_GasConversionService);

            (List<UsageRecordModel> Records, string EnergyType, int DuplicatesRemoved, int FilesLoaded, int GapsDetected) result = _CsvParsingService.ParseFiles(filePaths);

            if (result.Records.Count == 0)
            {
                Console.WriteLine("No records were loaded.");
                return;
            }

            DisplayService.DisplayLoadingSummary(
                result.FilesLoaded,
                result.Records.Count,
                result.DuplicatesRemoved,
                result.GapsDetected,
                result.EnergyType,
                result.Records.First().Start,
                result.Records.Last().Start);

            bool compareAgain = true;

            while (compareAgain)
            {
                List<TariffModel> tariffs = CollectTariffs();

                Console.WriteLine();
                Console.WriteLine("Tariff Definitions");
                Console.WriteLine("------------------");

                foreach (TariffModel tariff in tariffs)
                {
                    DisplayService.DisplayTariffSummary(tariff);
                }

                List<TariffResultModel> results = [];

                foreach (TariffModel tariff in tariffs)
                {
                    TariffResultModel tariffResult = CostCalculationService.CalculateTariffResult(
                        result.Records,
                        tariff);
                    results.Add(tariffResult);

                    DisplayService.DisplayTariffResult(tariffResult);
                }

                if (results.Count > 1)
                {
                    DisplayService.DisplayComparison(results);
                }

                Console.WriteLine();
                Console.Write("Compare different tariffs? (y/n): ");

                string? response = Console.ReadLine()?.Trim().ToLower();
                compareAgain = response == "y" || response == "yes";
            }
        }

        /// <summary>
        /// Collects CSV file paths from user input.
        /// </summary>
        private static List<string> CollectFilePaths()
        {
            Console.WriteLine("Enter the path to your Octopus Energy CSV files.");
            Console.WriteLine("You can enter a folder path to load all CSV files, or individual file paths.");
            Console.WriteLine("Enter each path on a new line. Press Enter on a blank line when done.");
            Console.WriteLine();

            List<string> filePaths = [];

            while (true)
            {
                Console.Write("Path: ");
                string? input = Console.ReadLine()?
                    .Trim()
                    .Trim('"');

                if (string.IsNullOrWhiteSpace(input))
                {
                    break;
                }

                if (Directory.Exists(input))
                {
                    string[] csvFiles = Directory.GetFiles(
                        input,
                        "*.csv");

                    if (csvFiles.Length == 0)
                    {
                        Console.WriteLine(
                            "No CSV files found in '{0}'.",
                            input);
                    }

                    else
                    {
                        filePaths.AddRange(csvFiles);
                        Console.WriteLine(
                            "Found {0} CSV file(s) in directory.",
                            csvFiles.Length);
                    }
                }

                else if (File.Exists(input))
                {
                    filePaths.Add(input);
                }

                else
                {
                    Console.WriteLine(
                        "Path not found: '{0}'.",
                        input);
                }
            }

            return filePaths;
        }

        /// <summary>
        /// Collects tariff definitions from the user.
        /// </summary>
        private static List<TariffModel> CollectTariffs()
        {
            Console.WriteLine();
            int tariffCount = PromptForInt("How many tariffs would you like to compare? ");

            List<TariffModel> tariffs = [];

            for (int i = 0; i < tariffCount; i++)
            {
                Console.WriteLine();
                Console.WriteLine("--- Tariff {0} ---", i + 1);

                Console.Write("Tariff name: ");
                string name = Console.ReadLine()?.Trim() ?? $"Tariff {i + 1}";

                if (string.IsNullOrWhiteSpace(name))
                {
                    name = $"Tariff {i + 1}";
                }

                decimal defaultRate = PromptForDecimal("Standard rate (p/kWh): ");

                List<RateSlotModel> slots = [];

                Console.WriteLine();
                Console.WriteLine("Define rate slots (e.g. cheap overnight, premium peak).");
                Console.WriteLine("Press Enter on a blank name when done.");

                while (true)
                {
                    Console.WriteLine();
                    Console.Write("Slot name (or blank to finish): ");
                    string? slotName = Console.ReadLine()?.Trim();

                    if (string.IsNullOrWhiteSpace(slotName))
                    {
                        break;
                    }

                    TimeOnly startTime = PromptForTime("Start time (HH:mm): ");
                    TimeOnly endTime = PromptForTime("End time (HH:mm): ");
                    decimal rate = PromptForDecimal("Rate (p/kWh): ");

                    slots.Add(new RateSlotModel
                    {
                        Name = slotName,
                        StartTime = startTime,
                        EndTime = endTime,
                        PencePerKWh = rate
                    });

                    Console.WriteLine(
                        "Added '{0}': {1} - {2} at {3}p/kWh.",
                        slotName,
                        startTime.ToString("HH:mm"),
                        endTime.ToString("HH:mm"),
                        rate);
                }

                tariffs.Add(new TariffModel
                {
                    Name = name,
                    DefaultRate = defaultRate,
                    Slots = slots
                });
            }

            return tariffs;
        }

        /// <summary>
        /// Peeks at the first file to detect the energy type before full parsing.
        /// </summary>
        private static string? PeekEnergyType(List<string> filePaths)
        {
            foreach (string filePath in filePaths)
            {
                try
                {
                    foreach (string line in File.ReadLines(filePath))
                    {
                        if (!line.Contains(
                            "Consumption",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        if (line.Contains(
                            "(m³)",
                            StringComparison.OrdinalIgnoreCase) || line.Contains(
                                "(m3)",
                                StringComparison.OrdinalIgnoreCase))
                        {
                            return "Gas";
                        }

                        if (line.Contains(
                            "(kWh)",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            return "Electricity";
                        }
                    }
                }

                catch
                {
                    continue;
                }
            }

            return null;
        }

        /// <summary>
        /// Prompts the user for the gas calorific value.
        /// </summary>
        private static decimal PromptForCalorificValue()
        {
            Console.WriteLine();
            Console.WriteLine("Gas files detected. The calorific value is needed to convert cubic metres to kWh.");
            Console.WriteLine("You can find this on your Octopus Energy gas bill.");

            while (true)
            {
                Console.Write("Enter the calorific value (press Enter for default of 39.5): ");
                string? input = Console.ReadLine()?.Trim();

                if (string.IsNullOrWhiteSpace(input))
                {
                    Console.WriteLine("Using default calorific value of 39.5.");
                    return 39.5m;
                }

                if (decimal.TryParse(
                    input,
                    out decimal value) && value > 0)
                {
                    return value;
                }

                Console.WriteLine("Please enter a valid positive number.");
            }
        }

        /// <summary>
        /// Prompts the user for a positive decimal value.
        /// </summary>
        private static decimal PromptForDecimal(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine()?.Trim();

                if (decimal.TryParse(
                    input,
                    out decimal value) && value > 0)
                {
                    return value;
                }

                Console.WriteLine("Please enter a valid positive number.");
            }
        }

        /// <summary>
        /// Prompts the user for a positive integer value.
        /// </summary>
        private static int PromptForInt(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine()?.Trim();

                if (int.TryParse(
                    input,
                    out int value) && value > 0)
                {
                    return value;
                }

                Console.WriteLine("Please enter a valid positive number.");
            }
        }

        /// <summary>
        /// Prompts the user for a time in HH:mm format.
        /// </summary>
        private static TimeOnly PromptForTime(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine()?.Trim();

                if (TimeOnly.TryParse(
                    input,
                    out TimeOnly time))
                {
                    return time;
                }

                Console.WriteLine("Please enter a valid time in HH:mm format (e.g. 02:00, 16:30).");
            }
        }
    }
}
