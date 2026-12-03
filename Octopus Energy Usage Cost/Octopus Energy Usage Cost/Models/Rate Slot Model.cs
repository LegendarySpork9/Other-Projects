// Copyright © - 01/12/2026 - Toby Hunter

namespace OctopusEnergyUsageCost.Models
{
    /// <summary>
    /// Stores a time-based rate slot within a tariff.
    /// </summary>
    internal class RateSlotModel
    {
        public required string Name { get; set; }

        public required TimeOnly StartTime { get; set; }

        public required TimeOnly EndTime { get; set; }

        public required decimal PencePerKWh { get; set; }

        /// <summary>
        /// Returns whether a given time falls within this slot.
        /// </summary>
        public bool ContainsTime(TimeOnly time)
        {
            if (StartTime <= EndTime)
            {
                return time >= StartTime && time < EndTime;
            }

            return time >= StartTime || time < EndTime;
        }
    }
}
