using System;

namespace SmartSupply
{
    internal sealed class PriceCalculator
    {
        private IPricingStrategy strategy;

        public PriceCalculator(IPricingStrategy strategy)
        {
            SetStrategy(strategy);
        }

        public void SetStrategy(IPricingStrategy newStrategy)
        {
            strategy = newStrategy ?? throw new ArgumentNullException(nameof(newStrategy));
            Reset();
        }

        public bool PriceWasLastEdited { get; set; }
        public bool CalculationValid { get; set; }
        public decimal? LastValidPrice { get; private set; }

        public decimal? PriceToRestore => LastValidPrice;

        public static decimal UnitCost(decimal totalCost, decimal quantity)
        {
            return totalCost / quantity;
        }

        public decimal PriceFromPercent(decimal unitCost, decimal percent)
        {
            return strategy.CalculatePrice(unitCost, percent);
        }

        public decimal PercentFromPrice(decimal unitCost, decimal sellingPrice)
        {
            return strategy.CalculatePercent(unitCost, sellingPrice);
        }

        public void Accept(decimal sellingPrice)
        {
            LastValidPrice = sellingPrice;
        }

        public static decimal Profit(decimal sellingPrice, decimal unitCost)
        {
            return Math.Round(sellingPrice - unitCost, 2, MidpointRounding.AwayFromZero);
        }

        public void Reset()
        {
            PriceWasLastEdited = false;
            CalculationValid = false;
            LastValidPrice = null;
        }
    }
}
