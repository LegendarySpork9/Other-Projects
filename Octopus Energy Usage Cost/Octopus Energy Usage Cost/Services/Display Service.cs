// Copyright © - 01/12/2026 - Toby Hunter
using OctopusEnergyUsageCost.Models;

namespace OctopusEnergyUsageCost.Services
{
    internal static class DisplayService
    {
        /// <summary>
        /// Displays a summary of the loaded CSV data.
        /// </summary>
        public static void DisplayLoadingSummary(
            int fileCount,
            int recordCount,
            int duplicatesRemoved,
            int gapsDetected,
            string energyType,
            DateTimeOffset earliest,
            DateTimeOffset latest)
        {
            Console.WriteLine();
            Console.WriteLine(
                "Energy Type: {0}",
                energyType);
            Console.WriteLine(
                "Files Loaded: {0}",
                fileCount);
            Console.WriteLine(
                "Total Records: {0:N0}",
                recordCount);

            if (duplicatesRemoved > 0)
            {
                Console.WriteLine(
                    "Duplicates Removed: {0:N0}",
                    duplicatesRemoved);
            }

            if (gapsDetected > 0)
            {
                Console.WriteLine(
                    "Missing Readings: {0:N0} (gaps in smart meter data)",
                    gapsDetected);
            }

            Console.WriteLine(
                "Date Range: {0} - {1}",
                earliest.LocalDateTime.ToString("dd/MM/yyyy"),
                latest.LocalDateTime.ToString("dd/MM/yyyy"));
        }

        /// <summary>
        /// Displays a tariff definition summary.
        /// </summary>
        public static void DisplayTariffSummary(TariffModel tariff)
        {
            Console.WriteLine();
            Console.WriteLine(
                "  {0}:",
                tariff.Name);

            foreach (RateSlotModel slot in tariff.Slots)
            {
                Console.WriteLine(
                    "    {0}: {1} - {2} at {3}p/kWh",
                    slot.Name,
                    slot.StartTime.ToString("HH:mm"),
                    slot.EndTime.ToString("HH:mm"),
                    slot.PencePerKWh);
            }

            Console.WriteLine(
                "    Standard: all other hours at {0}p/kWh",
                tariff.DefaultRate);
        }

        /// <summary>
        /// Displays the results for a single tariff.
        /// </summary>
        public static void DisplayTariffResult(TariffResultModel result)
        {
            bool hasStandingCharges = result.TotalStandingCharge > 0;

            Console.WriteLine();
            Console.WriteLine(result.TariffName);
            Console.WriteLine(new string(
                '=',
                result.TariffName.Length));

            foreach (MonthlySlotBreakdownModel month in result.MonthlySlotBreakdowns)
            {
                Console.WriteLine();
                Console.WriteLine(month.Period);
                Console.WriteLine(new string(
                    '-',
                    month.Period.Length));

                if (hasStandingCharges)
                {
                    Console.WriteLine(
                        "{0,-24}{1,-16}{2,-16}{3}",
                        "Slot",
                        "Usage (kWh)",
                        "Usage Cost",
                        "Standing Charge");

                    foreach (string slotName in month.CostBySlot.Keys)
                    {
                        Console.WriteLine(
                            "{0,-24}{1,-16:N2}{2,-16}{3}",
                            slotName,
                            month.KWhBySlot[slotName],
                            FormatCost(month.CostBySlot[slotName]),
                            FormatCost(month.StandingChargeBySlot[slotName]));
                    }

                    Console.WriteLine(
                        "{0,-24}{1,-16:N2}{2,-16}{3}",
                        "Total",
                        month.TotalKWh,
                        FormatCost(month.TotalCost),
                        FormatCost(month.TotalStandingCharge));
                }

                else
                {
                    Console.WriteLine(
                        "{0,-24}{1,-16}{2}",
                        "Slot",
                        "Usage (kWh)",
                        "Cost");

                    foreach (string slotName in month.CostBySlot.Keys)
                    {
                        Console.WriteLine(
                            "{0,-24}{1,-16:N2}{2}",
                            slotName,
                            month.KWhBySlot[slotName],
                            FormatCost(month.CostBySlot[slotName]));
                    }

                    Console.WriteLine(
                        "{0,-24}{1,-16:N2}{2}",
                        "Total",
                        month.TotalKWh,
                        FormatCost(month.TotalCost));
                }
            }

            Console.WriteLine();
            Console.WriteLine("Overall");
            Console.WriteLine("=======");

            Console.WriteLine(
                "{0,-24}{1,-16}{2}",
                "Slot",
                "Usage (kWh)",
                "Cost");

            foreach (string slotName in result.CostBySlot.Keys)
            {
                Console.WriteLine(
                    "{0,-24}{1,-16:N2}{2}",
                    slotName,
                    result.KWhBySlot[slotName],
                    FormatCost(result.CostBySlot[slotName]));
            }

            Console.WriteLine();
            Console.WriteLine(
                "Total Usage:            {0:N2} kWh",
                result.TotalKWh);
            Console.WriteLine(
                "Total Usage Cost:       {0}",
                FormatCost(result.TotalUsageCost));

            if (hasStandingCharges)
            {
                Console.WriteLine(
                    "Total Standing Charge:  {0}",
                    FormatCost(result.TotalStandingCharge));
                Console.WriteLine(
                    "Grand Total:            {0}",
                    FormatCost(result.GrandTotal));
            }
        }

        /// <summary>
        /// Displays a comparison summary between multiple tariffs.
        /// </summary>
        public static void DisplayComparison(List<TariffResultModel> results)
        {
            if (results.Count < 2)
            {
                return;
            }

            Console.WriteLine();
            Console.WriteLine("Tariff Comparison");
            Console.WriteLine("=================");
            Console.WriteLine();

            Console.WriteLine(
                "{0,-24}{1}",
                "",
                string.Join(
                    "",
                    results.Select(r => string.Format(
                        "{0,-20}",
                        r.TariffName))));

            Console.WriteLine(
                "{0,-24}{1}",
                "Usage Cost",
                string.Join(
                    "",
                    results.Select(r => string.Format(
                        "{0,-20}",
                        FormatCost(r.TotalUsageCost)))));

            if (results.Any(r => r.TotalStandingCharge > 0))
            {
                Console.WriteLine(
                    "{0,-24}{1}",
                    "Standing Charge",
                    string.Join(
                        "",
                        results.Select(r => string.Format(
                            "{0,-20}",
                            FormatCost(r.TotalStandingCharge)))));
            }

            Console.WriteLine(
                "{0,-24}{1}",
                "Grand Total",
                string.Join(
                    "",
                    results.Select(r => string.Format(
                        "{0,-20}",
                        FormatCost(r.GrandTotal)))));

            TariffResultModel cheapest = results.OrderBy(r => r.GrandTotal)
                .First();
            TariffResultModel mostExpensive = results.OrderByDescending(r => r.GrandTotal)
                .First();
            decimal saving = mostExpensive.GrandTotal - cheapest.GrandTotal;

            if (saving > 0)
            {
                Console.WriteLine();
                Console.WriteLine(
                    "'{0}' saves {1} compared to '{2}'.",
                    cheapest.TariffName,
                    FormatCost(saving),
                    mostExpensive.TariffName);
            }
        }

        /// <summary>
        /// Formats a cost value in pounds.
        /// </summary>
        private static string FormatCost(decimal cost) => string.Format(
            "£{0:N2}",
            cost);
    }
}
