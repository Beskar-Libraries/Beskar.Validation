using Beskar.Validation.Contracts.Enums;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Engine;
using Beskar.Validation.Tests.Models;

namespace Beskar.Validation.Tests;

public sealed class CoreValidationRulesTests
{
   [Test]
   public async Task ValidOrderRequestPassesWithZeroErrors()
   {
      var request = CreateValidOrder();

      using var result = request.Validate();

      await Assert.That(result.IsValid).IsTrue();
      await Assert.That(result.IsInvalid).IsFalse();
      await Assert.That(result.Count).IsEqualTo(0);
      await Assert.That(request.IsValid()).IsTrue();
   }

   [Test]
   public async Task InvalidOrderCollectsNestedIndexedAndCustomErrors()
   {
      var request = new CreateOrderRequest(
         OrderId: OrderId.Empty,
         TenantId: new TenantId(0),
         CustomerEmail: "not-an-email",
         Status: OrderStatus.Unknown,
         AccentColor: (StandardColor)999,
         Permissions: (PermissionFlags)99,
         ShippingAddress: new AddressModel("X", "XX", "!!"),
         Lines:
         [
            new OrderLineModel("valid-sku", 2, 10.00m),
            new OrderLineModel("BAD SKU!", 0, 12.345m),
            new OrderLineModel("VALID-SKU", 1, 5.00m)
         ],
         Discount: 500m);

      using var result = request.Validate();

      await Assert.That(result.IsInvalid).IsTrue();
      await Assert.That(HasError(result.Errors, "OrderId", ValidationErrorCodes.TypeSafeIdEmpty)).IsTrue();
      await Assert.That(HasError(result.Errors, "TenantId", ValidationErrorCodes.TypeSafeIdEmpty)).IsTrue();
      await Assert.That(HasError(result.Errors, "CustomerEmail", ValidationErrorCodes.Email)).IsTrue();
      await Assert.That(HasError(result.Errors, "Status", ValidationErrorCodes.DefinedEnum)).IsTrue();
      await Assert.That(HasError(result.Errors, "AccentColor", ValidationErrorCodes.DefinedEnum)).IsTrue();
      await Assert.That(HasError(result.Errors, "Permissions", ValidationErrorCodes.DefinedEnum)).IsTrue();
      await Assert.That(HasError(result.Errors, "ShippingAddress.Street", ValidationErrorCodes.Length)).IsTrue();
      await Assert.That(HasError(result.Errors, "ShippingAddress.Country", ValidationErrorCodes.IsoCountryCode)).IsTrue();
      await Assert.That(HasError(result.Errors, "Lines[1].Sku", ValidationErrorCodes.Slug)).IsTrue();
      await Assert.That(HasError(result.Errors, "Lines[1].Quantity", ValidationErrorCodes.Range)).IsTrue();
      await Assert.That(HasError(result.Errors, "Lines[1].UnitPrice", ValidationErrorCodes.PrecisionScale)).IsTrue();
      await Assert.That(HasError(result.Errors, "Lines", ValidationErrorCodes.UniqueItems)).IsTrue();
      await Assert.That(HasError(result.Errors, "Discount", "order.discount_exceeds_total")).IsTrue();
   }

   [Test]
   public async Task BeskarMemoryResultAndVoidResultIntegrationWorks()
   {
      var valid = CreateValidOrder();
      var okResult = valid.ValidateToResult();
      var okVoid = valid.ValidateToVoidResult();

      await Assert.That(okResult.IsSuccess).IsTrue();
      await Assert.That(okResult.Success).IsEqualTo(valid);
      await Assert.That(okVoid.IsSuccess).IsTrue();

      var invalid = valid with { OrderId = OrderId.Empty };
      var errResult = invalid.ValidateToResult();
      var errVoid = invalid.ValidateToVoidResult();

      await Assert.That(errResult.Failed).IsTrue();
      await Assert.That(errResult.Error!.FirstError.Code).IsEqualTo(ValidationErrorCodes.TypeSafeIdEmpty);
      await Assert.That(errVoid.Failed).IsTrue();
      await Assert.That(errVoid.Error!.Count).IsEqualTo(1);
   }

   [Test]
   public async Task FailFastAttributeDefaultModeStopsAfterFirstError()
   {
      var model = new FailFastModel("", "", "");

      using var defaultResult = model.Validate();

      await Assert.That(defaultResult.Count).IsEqualTo(1);
      await Assert.That(defaultResult.FirstError.PropertyPath).IsEqualTo("First");

      var collectAllOptions = new ValidationOptions { FailureMode = ValidationFailureMode.CollectAll };
      using var fullResult = model.Validate(in collectAllOptions);

      await Assert.That(fullResult.Count).IsEqualTo(3);
   }

   [Test]
   public async Task InheritanceValidatesBaseAndDerivedMembersWithoutDuplication()
   {
      var invalid = new InvoiceDocumentModel { Title = "A", Amount = -5m };

      using var result = invalid.Validate();

      await Assert.That(result.Count).IsEqualTo(2);
      await Assert.That(HasError(result.Errors, "Title", ValidationErrorCodes.Length)).IsTrue();
      await Assert.That(HasError(result.Errors, "Amount", ValidationErrorCodes.Positive)).IsTrue();

      var valid = new InvoiceDocumentModel { Title = "INV-2026-01", Amount = 42.50m };
      await Assert.That(valid.IsValid()).IsTrue();
   }

   [Test]
   public async Task StructNestedAndGenericModelsValidateCleanly()
   {
      var validStruct = new StructCommandModel(new OrderId(Guid.NewGuid()), 5, "mando@beskar.dev");
      await Assert.That(validStruct.IsValid()).IsTrue();

      var invalidStruct = new StructCommandModel(OrderId.Empty, 0, "bad");
      using var structResult = invalidStruct.Validate();
      await Assert.That(structResult.Count).IsEqualTo(3);

      var nestedInvalid = new NestedContainer.InnerValidatedDto("X");
      using var nestedResult = nestedInvalid.Validate();
      await Assert.That(nestedResult.Count).IsEqualTo(1);
      await Assert.That(nestedResult.FirstError.PropertyPath).IsEqualTo("Code");

      var genericInvalid = new PagedModel<string>(0, 500, "");
      using var genericResult = genericInvalid.Validate();
      await Assert.That(genericResult.Count).IsEqualTo(3);
   }

   [Test]
   public async Task MaxDepthGuardsAgainstCyclicObjectGraphs()
   {
      var root = new RecursiveNodeModel { Name = "root" };
      root.Child = root;

      var options = new ValidationOptions { MaxDepth = 4 };
      using var result = root.Validate(in options);

      await Assert.That(result.IsInvalid).IsTrue();
      await Assert.That(HasCode(result.Errors, ValidationErrorCodes.MaxDepth)).IsTrue();
   }

   [Test]
   public async Task MaxErrorsTruncatesAndFlagsResult()
   {
      var model = new ItemRulesAndDictModel
      {
         Scores = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0]
      };

      var options = new ValidationOptions { MaxErrors = 3 };
      using var result = model.Validate(in options);

      await Assert.That(result.Count).IsEqualTo(3);
      await Assert.That(result.IsTruncated).IsTrue();
      await Assert.That(result.ToFailure().IsTruncated).IsTrue();
   }

   private static CreateOrderRequest CreateValidOrder()
      => new(
         OrderId: new OrderId(Guid.NewGuid()),
         TenantId: new TenantId(42),
         CustomerEmail: "din@beskar.dev",
         Status: OrderStatus.Submitted,
         AccentColor: StandardColor.Blue,
         Permissions: PermissionFlags.Read | PermissionFlags.Write,
         ShippingAddress: new AddressModel("100 Forge Way", "US", "90210"),
         Lines:
         [
            new OrderLineModel("beskar-ingot", 2, 199.95m),
            new OrderLineModel("jetpack-fuel", 1, 49.50m)
         ],
         Discount: 25.00m);

   private static bool HasError(ReadOnlySpan<ValidationError> errors, string path, string code)
   {
      for (var i = 0; i < errors.Length; i++)
      {
         if (errors[i].PropertyPath == path && errors[i].Code == code)
         {
            return true;
         }
      }

      return false;
   }

   private static bool HasCode(ReadOnlySpan<ValidationError> errors, string code)
   {
      for (var i = 0; i < errors.Length; i++)
      {
         if (errors[i].Code == code)
         {
            return true;
         }
      }

      return false;
   }
}
