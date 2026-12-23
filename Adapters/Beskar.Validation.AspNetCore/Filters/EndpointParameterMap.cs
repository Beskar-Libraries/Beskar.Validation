namespace Beskar.Validation.AspNetCore.Filters;

/// <summary>
/// Cached endpoint parameter-index map identifying <c>TRequest</c> slots without per-request parameter reflection.
/// </summary>
internal sealed class EndpointParameterMap(int parameterCount, int[] exactRequestIndices, int[] potentialRequestIndices)
{
   /// <summary>Total number of declared parameters on the endpoint handler.</summary>
   public int ParameterCount { get; } = parameterCount;

   /// <summary>Indices of parameters whose declared type is <c>TRequest</c> or derived from <c>TRequest</c>.</summary>
   public int[] ExactRequestIndices { get; } = exactRequestIndices;

   /// <summary>Indices of parameters whose declared type is a base type or interface that could hold a <c>TRequest</c> instance at runtime.</summary>
   public int[] PotentialRequestIndices { get; } = potentialRequestIndices;
}
