namespace Commerce.Orders;

public interface IBlockedCustomerChecker
{
   public ValueTask<bool> IsBlockedAsync(string email, CancellationToken ct);
}
