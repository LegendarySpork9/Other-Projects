// Copyright © - 01/12/2026 - Toby Hunter
using OctopusEnergyUsageCost.Models;

namespace OctopusEnergyUsageCost.Services
{
    internal static class CostCalculationService
    {
        /// <summary>
        /// Calculates the total standing charges in pounds.
        /// </summary>
        public static decimal CalculateTotalStandingCharge(List<UsageRecordModel> records)
        {
            return records.Sum(r => r.StandingCharge ?? 0m) / 100m;
        }

        /// <summary>
        /// Calculates the full tariff result for a set of usage records.
        /// </summary>
        public static TariffResultModel CalculateTariffResult(
            List<UsageRecordModel> records,
            TariffModel tariff)
        {
            decimal totalUsageCost = 0m;
            Dictionary<string, decimal> costBySlot = [];
            Dictionary<string, decimal> kWhBySlot = [];

            foreach (UsageRecordModel record in records)
            {
                TimeOnly time = TimeOnly.FromDateTime(record.Start.LocalDateTime);
                decimal rate = tariff.GetRate(time);
                string slotName = tariff.GetSlotName(time);
                decimal recordCost = record.Consumption * rate / 100m;

                totalUsageCost += recordCost;

                if (!costBySlot.ContainsKey(slotName))
                {
                    costBySlot[slotName] = 0m;
                    kWhBySlot[slotName] = 0m;
                }

                costBySlot[slotName] += recordCost;
                kWhBySlot[slotName] += record.Consumption;
            }

            List<UsageSummaryModel> monthlySummaries = GetMonthlySummaries(
                records,
                tariff);

            List<MonthlySlotBreakdownModel> monthlySlotBreakdowns = GetMonthlySlotBreakdowns(
                records,
                tariff);

            return new TariffResultModel
            {
                TariffName = tariff.Name,
                TotalKWh = records.Sum(r => r.Consumption),
                TotalUsageCost = totalUsageCost,
                TotalStandingCharge = CalculateTotalStandingCharge(records),
                CostBySlot = costBySlot,
                KWhBySlot = kWhBySlot,
                MonthlySummaries = monthlySummaries,
                MonthlySlotBreakdowns = monthlySlotBreakdowns
            };
        }

        /// <summary>
        /// Returns usage and cost summaries grouped by month using tariff rates.
        /// </summary>
        private static List<UsageSummaryModel> GetMonthlySummaries(
            List<UsageRecordModel> records,
            TariffModel tariff)
        {
            return [.. records.GroupBy(r => new
            {
                r.Start.LocalDateTime.Year,
                r.Start.LocalDateTime.Month
            })
                .OrderBy(g => g.Key.Year)
                .ThenBy(g => g.Key.Month)
                .Select(g =>
                {
                    decimal totalKWh = g.Sum(r => r.Consumption);
                    decimal cost = g.Sum(r =>
                    {
                        TimeOnly time = TimeOnly.FromDateTime(r.Start.LocalDateTime);
                        return r.Consumption * tariff.GetRate(time) / 100m;
                    });

                    return new UsageSummaryModel
                    {
                        Period = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMMM yyyy"),
                        TotalKWh = totalKWh,
                        Cost = cost,
                        StandingCharge = g.Sum(r => r.StandingCharge ?? 0m) / 100m
                    };
                })];
        }

        /// <summary>
        /// Returns per-slot breakdowns for each month.
        /// </summary>
        private static List<MonthlySlotBreakdownModel> GetMonthlySlotBreakdowns(
            List<UsageRecordModel> records,
            TariffModel tariff)
        {
            return [.. records.GroupBy(r => new
            {
                r.Start.LocalDateTime.Year,
                r.Start.LocalDateTime.Month
            })
                .OrderBy(g => g.Key.Year)
                .ThenBy(g => g.Key.Month)
                .Select(g =>
                {
                    Dictionary<string, decimal> kWhBySlot = [];
                    Dictionary<string, decimal> costBySlot = [];
                    Dictionary<string, decimal> standingChargeBySlot = [];

                    foreach (UsageRecordModel record in g)
                    {
                        TimeOnly time = TimeOnly.FromDateTime(record.Start.LocalDateTime);
                        string slotName = tariff.GetSlotName(time);
                        decimal rate = tariff.GetRate(time);
                        decimal recordCost = record.Consumption * rate / 100m;
                        decimal standingCharge = (record.StandingCharge ?? 0m) / 100m;

                        if (!costBySlot.ContainsKey(slotName))
                        {
                            kWhBySlot[slotName] = 0m;
                            costBySlot[slotName] = 0m;
                            standingChargeBySlot[slotName] = 0m;
                        }

                        kWhBySlot[slotName] += record.Consumption;
                        costBySlot[slotName] += recordCost;
                        standingChargeBySlot[slotName] += standingCharge;
                    }

                    return new MonthlySlotBreakdownModel
                    {
                        Period = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMMM yyyy"),
                        KWhBySlot = kWhBySlot,
                        CostBySlot = costBySlot,
                        StandingChargeBySlot = standingChargeBySlot,
                        TotalKWh = g.Sum(r => r.Consumption),
                        TotalCost = costBySlot.Values.Sum(),
                        TotalStandingCharge = standingChargeBySlot.Values.Sum()
                    };
                })];
        }
    }
}
