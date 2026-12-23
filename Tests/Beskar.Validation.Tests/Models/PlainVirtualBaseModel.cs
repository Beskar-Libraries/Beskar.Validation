using Beskar.Validation.Contracts.Attributes;

namespace Beskar.Validation.Tests.Models;

public abstract class PlainVirtualBaseModel
{
   private AddressModel HiddenAddress { get; } = new("X", "XX", "!");

   [Required]
   public virtual string Name { get; set; } = string.Empty;

   public AddressModel PrivateGetterAddress { private get; set; } = new("X", "XX", "!");

   public string ReadHiddenStreet()
      => HiddenAddress.Street + PrivateGetterAddress.Street;
}
