// Copyright © - 01/12/2026 - Toby Hunter

namespace OctopusEnergyUsageCost.Services
{
    /// <summary>
    /// Converts gas consumption from cubic metres to kilowatt hours.
    /// </summary>
    internal class GasConversionService
    {
        private const decimal VolumeCorrection = 1.02264m;
        private const decimal DefaultCalorificValue = 39.5m;

        private readonly decimal _CalorificValue;

        // Set's the class's global variables.
        public GasConversionService(decimal calorificValue = 0)
        {
            _CalorificValue = calorificValue > 0 ? calorificValue : DefaultCalorificValue;
        }

        /// <summary>
        /// Converts a cubic metre value to kilowatt hours.
        /// </summary>
        public decimal ConvertToKWh(decimal cubicMetres) => cubicMetres * VolumeCorrection *_CalorificValue / 3.6m;
    }
}
