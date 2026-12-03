// Copyright © - 01/12/2026 - Toby Hunter

namespace OctopusEnergyUsageCost.Models
{
    /// <summary>
    /// Stores aggregated usage and cost data for a time period.
    /// </summary>
    internal class UsageSummaryModel
    {
        public required string Period { get; set; }

        public required decimal TotalKWh { get; set; }

        public required decimal Cost { get; set; }

        public decimal StandingCharge { get; set; }
    }
}
