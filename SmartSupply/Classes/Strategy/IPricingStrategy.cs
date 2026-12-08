namespace SmartSupply
{
    internal interface IPricingStrategy
    {
        decimal CalculatePrice(decimal unitCost, decimal percent);

        decimal CalculatePercent(decimal unitCost, decimal sellingPrice);
    }
}