using System.Diagnostics.CodeAnalysis;
using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// PATCH-oriented tri-state wrapper distinguishing omitted JSON fields, explicit <see langword="null"/> clears, and concrete replacement values.
/// </summary>
public readonly struct Patch<T> : IEquatable<Patch<T>>
{
   private readonly T? _value;

   private Patch(OptionalState state, T? value)
   {
      State = state;
      _value = value;
   }

   /// <summary>Gets an omitted PATCH field indicating no change should be applied.</summary>
   public static Patch<T> Omitted => default;

   /// <summary>Gets the current tri-state presence discriminator.</summary>
   public OptionalState State { get; }

   /// <summary>Whether the field was omitted from the PATCH request.</summary>
   public bool IsOmitted => State == OptionalState.Omitted;

   /// <summary>Whether the field was explicitly present in the PATCH request (either null or a value).</summary>
   public bool IsSpecified => State != OptionalState.Omitted;

   /// <summary>Whether the field was explicitly set to <see langword="null"/> in the PATCH request.</summary>
   public bool IsNull => State == OptionalState.Null;

   /// <summary>Whether the field contains a concrete non-null replacement value.</summary>
   [MemberNotNullWhen(true, nameof(ValueOrDefault))]
   public bool HasValue => State == OptionalState.Value;

   /// <summary>Gets the replacement value when <see cref="HasValue"/> is <see langword="true"/>; otherwise throws.</summary>
   public T Value => State == OptionalState.Value
      ? _value!
      : throw new InvalidOperationException($"Cannot access Value when Patch<{typeof(T).Name}> is {State.ToFastString()}.");

   /// <summary>Gets the replacement value when <see cref="HasValue"/> is <see langword="true"/>, or <see langword="default"/>.</summary>
   public T? ValueOrDefault => State == OptionalState.Value ? _value : default;

   /// <summary>Creates an explicit-null PATCH field.</summary>
   public static Patch<T> Null()
      => new(OptionalState.Null, default);

   /// <summary>Creates a PATCH field from <paramref name="value"/>, recording <see cref="OptionalState.Null"/> when <paramref name="value"/> is <see langword="null"/>.</summary>
   public static Patch<T> Of(T value)
      => value is null ? Null() : new(OptionalState.Value, value);

   /// <summary>Extracts the replacement value without throwing.</summary>
   public bool TryGetValue([MaybeNullWhen(false)] out T value)
   {
      if (State == OptionalState.Value)
      {
         value = _value!;
         return true;
      }

      value = default;
      return false;
   }

   /// <summary>Applies this PATCH field to <paramref name="target"/> when specified, returning <see langword="true"/> if modified.</summary>
   public bool TryApply(ref T? target)
   {
      if (State == OptionalState.Omitted)
      {
         return false;
      }

      target = State == OptionalState.Null ? default : _value;
      return true;
   }

   /// <summary>Invokes <paramref name="setter"/> with the new value or <see langword="default"/> whenever this field was specified.</summary>
   public void ApplyTo(Action<T?> setter)
   {
      ArgumentNullException.ThrowIfNull(setter);

      if (State != OptionalState.Omitted)
      {
         setter(State == OptionalState.Null ? default : _value);
      }
   }

   /// <summary>Invokes <paramref name="setter"/> only when a concrete non-null value was specified.</summary>
   public void ApplyIfHasValue(Action<T> setter)
   {
      ArgumentNullException.ThrowIfNull(setter);

      if (State == OptionalState.Value)
      {
         setter(_value!);
      }
   }

   /// <summary>Projects the replacement value while preserving omitted and explicit-null states.</summary>
   public Patch<TResult> Map<TResult>(Func<T, TResult> selector)
   {
      ArgumentNullException.ThrowIfNull(selector);

      return State switch
      {
         OptionalState.Omitted => Patch<TResult>.Omitted,
         OptionalState.Null => Patch<TResult>.Null(),
         _ => Patch<TResult>.Of(selector(_value!))
      };
   }

   /// <summary>Converts this PATCH value into an <see cref="Optional{T}"/> preserving all three states.</summary>
   public Optional<T> ToOptional()
      => State switch
      {
         OptionalState.Omitted => Optional<T>.Omitted,
         OptionalState.Null => Optional<T>.Null(),
         _ => Optional<T>.Of(_value!)
      };

   /// <summary>Implicitly wraps a concrete value or explicit null into a <see cref="Patch{T}"/>.</summary>
   public static implicit operator Patch<T>(T value)
      => Of(value);

   /// <inheritdoc />
   public bool Equals(Patch<T> other)
   {
      if (State != other.State)
      {
         return false;
      }

      return State != OptionalState.Value || EqualityComparer<T>.Default.Equals(_value, other._value);
   }

   /// <inheritdoc />
   public override bool Equals(object? obj)
      => obj is Patch<T> other && Equals(other);

   /// <inheritdoc />
   public override int GetHashCode()
      => State == OptionalState.Value
         ? HashCode.Combine(State, _value)
         : HashCode.Combine(State);

   /// <summary>Compares two <see cref="Patch{T}"/> instances for equality.</summary>
   public static bool operator ==(Patch<T> left, Patch<T> right)
      => left.Equals(right);

   /// <summary>Compares two <see cref="Patch{T}"/> instances for inequality.</summary>
   public static bool operator !=(Patch<T> left, Patch<T> right)
      => !left.Equals(right);

   /// <inheritdoc />
   public override string ToString()
      => State switch
      {
         OptionalState.Omitted => "Omitted",
         OptionalState.Null => "Null",
         _ => _value?.ToString() ?? string.Empty
      };
}
