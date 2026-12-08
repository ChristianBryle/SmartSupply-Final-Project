using System;

namespace SmartSupply
{
    internal enum InventoryChange
    {
        Products,
        Categories,
        Stock,
        Sale,
        Quotations
    }

    internal sealed class InventoryChangedEventArgs : EventArgs
    {
        public InventoryChangedEventArgs(InventoryChange change)
        {
            Change = change;
        }

        public InventoryChange Change { get; }
    }

    internal static class InventoryEvents
    {
        public static event EventHandler<InventoryChangedEventArgs> Changed;

        public static void Publish(InventoryChange change)
        {
            Changed?.Invoke(null, new InventoryChangedEventArgs(change));
        }
    }
}
