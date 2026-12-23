using System.Reflection;
using System.Runtime.CompilerServices;
using Beskar.Validation.AspNetCore.Http;
using Beskar.Validation.AspNetCore.Options;
using Beskar.Validation.Contracts.Interfaces;
using Beskar.Validation.Contracts.Models;
using Beskar.Validation.Engine;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Beskar.Validation.AspNetCore.Filters;

/// <summary>
/// Zero-reflection Minimal API <see cref="IEndpointFilter"/> validating bound <typeparamref name="TRequest"/> arguments and returning RFC 7807 / RFC 9457 JSON on failure.
/// </summary>
public sealed class BeskarValidationEndpointFilter<TRequest> : IEndpointFilter
   where TRequest : IStaticValidatable<TRequest>
{
   private static readonly string ModelName = typeof(TRequest).Name;
   private static readonly ConditionalWeakTable<MethodInfo, EndpointParameterMap> ParameterMapCache = new();

   private readonly AspNetValidationOptions? _options;
   private readonly EndpointParameterMap? _parameterMap;

   /// <summary>Initializes a new <see cref="BeskarValidationEndpointFilter{TRequest}"/>.</summary>
   public BeskarValidationEndpointFilter(AspNetValidationOptions? options = null)
      => _options = options;

   private BeskarValidationEndpointFilter(AspNetValidationOptions? options, EndpointParameterMap parameterMap)
   {
      _options = options;
      _parameterMap = parameterMap;
   }

   internal static EndpointFilterDelegate CreateFilterDelegate(
      MethodInfo? methodInfo,
      AspNetValidationOptions? options,
      EndpointFilterDelegate next)
   {
      if (methodInfo is null)
      {
         var fallbackFilter = new BeskarValidationEndpointFilter<TRequest>(options);
         return context => fallbackFilter.InvokeAsync(context, next);
      }

      var map = GetOrCreateParameterMap(methodInfo);

      if (map.ExactRequestIndices.Length == 0 && map.PotentialRequestIndices.Length == 0)
      {
         return next;
      }

      var filter = new BeskarValidationEndpointFilter<TRequest>(options, map);
      return context => filter.InvokeAsync(context, next);
   }

   /// <inheritdoc />
   public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
   {
      ArgumentNullException.ThrowIfNull(context);
      ArgumentNullException.ThrowIfNull(next);

      var args = context.Arguments;
      var httpContext = context.HttpContext;
      var services = httpContext.RequestServices;
      var effectiveAspNet = _options ?? services?.GetService<AspNetValidationOptions>();

      var map = _parameterMap;

      if (map is null && httpContext.GetEndpoint()?.Metadata.GetMetadata<MethodInfo>() is { } methodInfo)
      {
         map = GetOrCreateParameterMap(methodInfo);
      }

      if (map is not null && map.ParameterCount == args.Count)
      {
         if (map.ExactRequestIndices.Length == 0 && map.PotentialRequestIndices.Length == 0)
         {
            return await next(context).ConfigureAwait(false);
         }

         var failureResult = await ValidateMappedArgumentsAsync(
            args,
            map,
            httpContext,
            effectiveAspNet,
            services).ConfigureAwait(false);

         if (failureResult is not null)
         {
            return failureResult;
         }

         return await next(context).ConfigureAwait(false);
      }

      var fallbackFailure = await ValidateUnmappedArgumentsAsync(
         args,
         httpContext,
         effectiveAspNet,
         services).ConfigureAwait(false);

      if (fallbackFailure is not null)
      {
         return fallbackFailure;
      }

      return await next(context).ConfigureAwait(false);
   }

   private static async ValueTask<ValidationProblemResult?> ValidateMappedArgumentsAsync(
      IList<object?> args,
      EndpointParameterMap map,
      HttpContext httpContext,
      AspNetValidationOptions? effectiveAspNet,
      IServiceProvider? services)
   {
      var optionsResolved = false;
      ValidationOptions validationOptions = default;
      IValidationLocalizer? localizer = null;
      IValidationObserver? observer = null;

      foreach (var index in map.ExactRequestIndices)
      {
         var arg = args[index];

         if (arg is TRequest typed)
         {
            EnsureResolved(httpContext, effectiveAspNet, services, ref optionsResolved, ref validationOptions, ref localizer, ref observer);

            var problem = await ValidateInstanceAsync(
               typed,
               validationOptions,
               localizer,
               observer,
               services,
               effectiveAspNet,
               httpContext.RequestAborted).ConfigureAwait(false);

            if (problem is not null)
            {
               return problem;
            }
         }
         else if (arg is null && !typeof(TRequest).IsValueType && (effectiveAspNet?.RejectNullBody ?? true))
         {
            EnsureResolved(httpContext, effectiveAspNet, services, ref optionsResolved, ref validationOptions, ref localizer, ref observer);
            return CreateNullBodyResult(validationOptions, localizer, observer, effectiveAspNet);
         }
      }

      foreach (var index in map.PotentialRequestIndices)
      {
         if (args[index] is TRequest typed)
         {
            EnsureResolved(httpContext, effectiveAspNet, services, ref optionsResolved, ref validationOptions, ref localizer, ref observer);

            var problem = await ValidateInstanceAsync(
               typed,
               validationOptions,
               localizer,
               observer,
               services,
               effectiveAspNet,
               httpContext.RequestAborted).ConfigureAwait(false);

            if (problem is not null)
            {
               return problem;
            }
         }
      }

      return null;
   }

   private static async ValueTask<ValidationProblemResult?> ValidateUnmappedArgumentsAsync(
      IList<object?> args,
      HttpContext httpContext,
      AspNetValidationOptions? effectiveAspNet,
      IServiceProvider? services)
   {
      var found = false;
      var hasNullArg = false;
      var optionsResolved = false;
      ValidationOptions validationOptions = default;
      IValidationLocalizer? localizer = null;
      IValidationObserver? observer = null;

      for (var i = 0; i < args.Count; i++)
      {
         var arg = args[i];

         if (arg is TRequest typed)
         {
            found = true;
            EnsureResolved(httpContext, effectiveAspNet, services, ref optionsResolved, ref validationOptions, ref localizer, ref observer);

            var problem = await ValidateInstanceAsync(
               typed,
               validationOptions,
               localizer,
               observer,
               services,
               effectiveAspNet,
               httpContext.RequestAborted).ConfigureAwait(false);

            if (problem is not null)
            {
               return problem;
            }
         }
         else if (arg is null)
         {
            hasNullArg = true;
         }
      }

      if (!found && hasNullArg && !typeof(TRequest).IsValueType && (effectiveAspNet?.RejectNullBody ?? true))
      {
         EnsureResolved(httpContext, effectiveAspNet, services, ref optionsResolved, ref validationOptions, ref localizer, ref observer);
         return CreateNullBodyResult(validationOptions, localizer, observer, effectiveAspNet);
      }

      return null;
   }

   private static void EnsureResolved(
      HttpContext httpContext,
      AspNetValidationOptions? effectiveAspNet,
      IServiceProvider? services,
      ref bool resolved,
      ref ValidationOptions validationOptions,
      ref IValidationLocalizer? localizer,
      ref IValidationObserver? observer)
   {
      if (resolved)
      {
         return;
      }

      validationOptions = ValidationHttpHelper.ResolveValidationOptions<TRequest>(httpContext, effectiveAspNet);
      localizer = services?.GetService<IValidationLocalizer>();
      observer = services?.GetService<IValidationObserver>();
      resolved = true;
   }

   private static ValidationProblemResult CreateNullBodyResult(
      in ValidationOptions validationOptions,
      IValidationLocalizer? localizer,
      IValidationObserver? observer,
      AspNetValidationOptions? effectiveAspNet)
   {
      var failure = ValidationHttpHelper.CreateLocalizedFailure(
         localizer,
         observer,
         ModelName,
         validationOptions.Language ?? string.Empty,
         ValidationErrorCodes.NullInstance,
         "Request body cannot be null.");

      return new ValidationProblemResult(failure, effectiveAspNet);
   }

   private static async ValueTask<ValidationProblemResult?> ValidateInstanceAsync(
      TRequest request,
      ValidationOptions validationOptions,
      IValidationLocalizer? localizer,
      IValidationObserver? observer,
      IServiceProvider? services,
      AspNetValidationOptions? effectiveAspNet,
      CancellationToken ct)
   {
      using (var result = ValidationRunner.Validate(in request, in validationOptions, localizer))
      {
         if (result.IsInvalid)
         {
            ValidationHttpHelper.NotifyObserver(observer, ModelName, in result);
            return new ValidationProblemResult(result.ToFailure(), effectiveAspNet);
         }
      }

      if (request is IAsyncCustomValidatable asyncValidatable)
      {
         var asyncCtx = new AsyncValidationContext(in validationOptions, localizer, services);
         PooledValidationResult asyncResult;

         try
         {
            await asyncValidatable.ValidateCustomAsync(asyncCtx, ct).ConfigureAwait(false);
            asyncResult = asyncCtx.Complete();
         }
         catch
         {
            asyncCtx.Abort();
            throw;
         }

         using (asyncResult)
         {
            if (asyncResult.IsInvalid)
            {
               ValidationHttpHelper.NotifyObserver(observer, ModelName, in asyncResult);
               return new ValidationProblemResult(asyncResult.ToFailure(), effectiveAspNet);
            }
         }
      }

      return null;
   }

   private static EndpointParameterMap GetOrCreateParameterMap(MethodInfo methodInfo)
      => ParameterMapCache.GetValue(methodInfo, static method => BuildParameterMap(method));

   private static EndpointParameterMap BuildParameterMap(MethodInfo methodInfo)
   {
      var parameters = methodInfo.GetParameters();
      List<int>? exact = null;
      List<int>? potential = null;

      for (var i = 0; i < parameters.Length; i++)
      {
         var paramType = parameters[i].ParameterType;
         var unwrapped = Nullable.GetUnderlyingType(paramType) ?? paramType;

         if (typeof(TRequest).IsAssignableFrom(unwrapped))
         {
            exact ??= [];
            exact.Add(i);
         }
         else if (unwrapped.IsAssignableFrom(typeof(TRequest)))
         {
            potential ??= [];
            potential.Add(i);
         }
      }

      return new EndpointParameterMap(
         parameters.Length,
         exact is not null ? [.. exact] : [],
         potential is not null ? [.. potential] : []);
   }
}
