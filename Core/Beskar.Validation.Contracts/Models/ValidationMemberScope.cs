namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// Saved outer member failure scope used to isolate <c>FailFastPerMember</c> tracking across nested object and collection validations.
/// </summary>
public readonly struct ValidationMemberScope
{
   internal readonly int MemberErrorCount;
   internal readonly int BlockingErrorCount;

   internal ValidationMemberScope(int memberErrorCount, int blockingErrorCount)
   {
      MemberErrorCount = memberErrorCount;
      BlockingErrorCount = blockingErrorCount;
   }
}
