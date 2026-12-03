// Copyright © - 01/12/2026 - Toby Hunter

namespace OctopusEnergyUsageCost.Models
{
    /// <summary>
    /// Stores an individual energy consumption reading.
    /// </summary>
    internal class UsageRecordModel
    {
        public required decimal Consumption { get; set; }

        public required DateTimeOffset Start { get; set; }

        public required DateTimeOffset End { get; set; }

        public decimal? EstimatedCost { get; set; }

        public decimal? StandingCharge { get; set; }
    }
}
