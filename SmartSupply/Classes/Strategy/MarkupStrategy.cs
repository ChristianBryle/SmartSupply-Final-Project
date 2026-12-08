using System;

namespace SmartSupply
{
    internal sealed class MarkupStrategy : IPricingStrategy
    {
        public decimal CalculatePrice(decimal unitCost, decimal percent)
        {
            return Math.Round(unitCost * (1m + percent / 100m), 2, MidpointRounding.AwayFromZero);
        }

        public decimal CalculatePercent(decimal unitCost, decimal sellingPrice)
        {
            return (sellingPrice - unitCost) / unitCost * 100m;
        }
    }
}
