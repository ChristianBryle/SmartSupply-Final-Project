using System.Globalization;

namespace SmartSupply
{
    internal static class Money
    {
        public static string Peso(decimal value)
        {
            return "₱ " + value.ToString("N2", CultureInfo.InvariantCulture);
        }
    }
}
