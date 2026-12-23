using System.Text.RegularExpressions;
using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial class RegexHardeningModel
{
   [Pattern("^(a+)+$", Options = RegexOptions.NonBacktracking)]
   public string? LinearPattern { get; init; }

   [Pattern("^(a+)+$", TimeoutMilliseconds = 15)]
   public string? BacktrackingPattern { get; init; }
}
