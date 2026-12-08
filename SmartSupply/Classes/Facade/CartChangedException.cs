using System;
using System.Collections.Generic;

namespace SmartSupply
{
    internal sealed class CartChange
    {
        public int ProductId { get; set; }
        public string Product { get; set; }
        public decimal OldPrice { get; set; }

        public decimal? NewPrice { get; set; }

        public bool IsRemoved => !NewPrice.HasValue;
    }

    internal sealed class CartChangedException : Exception
    {
        public CartChangedException(IReadOnlyList<CartChange> changes)
            : base("Some cart items changed since they were added.")
        {
            Changes = changes;
        }

        public IReadOnlyList<CartChange> Changes { get; }
    }
}
