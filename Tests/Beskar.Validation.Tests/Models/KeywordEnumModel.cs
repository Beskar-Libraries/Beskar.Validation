using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

[Validate]
public sealed partial record KeywordEnumModel(
   [DefinedEnum(DisallowZero = true)] KeywordMemberEnum Token);
