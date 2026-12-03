// Copyright © - 01/12/2026 - Toby Hunter

namespace OctopusEnergyUsageCost.Models
{
    /// <summary>
    /// Stores per-slot usage, cost and standing charge data for a single month.
    /// </summary>
    internal class MonthlySlotBreakdownModel
    {
        public required string Period { get; set; }

        public required Dictionary<string, decimal> KWhBySlot { get; set; }

        public required Dictionary<string, decimal> CostBySlot { get; set; }

        public required Dictionary<string, decimal> StandingChargeBySlot { get; set; }

        public required decimal TotalKWh { get; set; }

        public required decimal TotalCost { get; set; }

        public required decimal TotalStandingCharge { get; set; }
    }
}
