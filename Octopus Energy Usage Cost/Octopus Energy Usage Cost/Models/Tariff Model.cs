// Copyright © - 01/12/2026 - Toby Hunter

namespace OctopusEnergyUsageCost.Models
{
    /// <summary>
    /// Stores a tariff definition with time-based rate slots.
    /// </summary>
    internal class TariffModel
    {
        public required string Name { get; set; }

        public required decimal DefaultRate { get; set; }

        public required List<RateSlotModel> Slots { get; set; }

        /// <summary>
        /// Returns the rate in pence per kWh for a given time of day.
        /// </summary>
        public decimal GetRate(TimeOnly time)
        {
            foreach (RateSlotModel slot in Slots)
            {
                if (slot.ContainsTime(time))
                {
                    return slot.PencePerKWh;
                }
            }

            return DefaultRate;
        }

        /// <summary>
        /// Returns the slot name for a given time of day.
        /// </summary>
        public string GetSlotName(TimeOnly time)
        {
            foreach (RateSlotModel slot in Slots)
            {
                if (slot.ContainsTime(time))
                {
                    return slot.Name;
                }
            }

            return "Standard";
        }
    }
}
