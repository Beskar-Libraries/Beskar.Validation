using Commerce.Orders;

namespace Beskar.Validation.Example.PipelinesMulti.Host;

internal sealed class InMemoryBlockedCustomerChecker : IBlockedCustomerChecker
{
   public ValueTask<bool> IsBlockedAsync(string email, CancellationToken ct)
      => ValueTask.FromResult(string.Equals(email, "blocked@pirates.example", StringComparison.OrdinalIgnoreCase));
}
