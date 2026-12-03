// Copyright © - 01/12/2026 - Toby Hunter

namespace OctopusEnergyUsageCost.Models
{
    /// <summary>
    /// Stores the calculated cost results for a single tariff.
    /// </summary>
    internal class TariffResultModel
    {
        public required string TariffName { get; set; }

        public required decimal TotalKWh { get; set; }

        public required decimal TotalUsageCost { get; set; }

        public required decimal TotalStandingCharge { get; set; }

        public required Dictionary<string, decimal> CostBySlot { get; set; }

        public required Dictionary<string, decimal> KWhBySlot { get; set; }

        public required List<UsageSummaryModel> MonthlySummaries { get; set; }

        public required List<MonthlySlotBreakdownModel> MonthlySlotBreakdowns { get; set; }

        public decimal GrandTotal => TotalUsageCost + TotalStandingCharge;
    }
}
