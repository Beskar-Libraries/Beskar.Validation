using System.Diagnostics.CodeAnalysis;
using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Contracts.Models;

/// <summary>
/// Tri-state value distinguishing omitted (unset), explicit <see langword="null"/>, and a concrete value.
/// </summary>
public readonly struct Optional<T> : IEquatable<Optional<T>>
{
   private readonly T? _value;

   private Optional(OptionalState state, T? value)
   {
      State = state;
      _value = value;
   }

   /// <summary>Gets an omitted (unset) optional value.</summary>
   public static Optional<T> Omitted => default;

   /// <summary>Gets the current tri-state presence discriminator.</summary>
   public OptionalState State { get; }

   /// <summary>Whether the value was omitted or left unset.</summary>
   public bool IsOmitted => State == OptionalState.Omitted;

   /// <summary>Whether the value was explicitly supplied (either null or a concrete value).</summary>
   public bool IsSpecified => State != OptionalState.Omitted;

   /// <summary>Whether the value was explicitly supplied as <see langword="null"/>.</summary>
   public bool IsNull => State == OptionalState.Null;

   /// <summary>Whether a concrete non-null value is present.</summary>
   [MemberNotNullWhen(true, nameof(ValueOrDefault))]
   public bool HasValue => State == OptionalState.Value;

   /// <summary>Gets the concrete value when <see cref="HasValue"/> is <see langword="true"/>; otherwise throws.</summary>
   public T Value => State == OptionalState.Value
      ? _value!
      : throw new InvalidOperationException($"Cannot access Value when Optional<{typeof(T).Name}> is {State.ToFastString()}.");

   /// <summary>Gets the concrete value when <see cref="HasValue"/> is <see langword="true"/>, or <see langword="default"/>.</summary>
   public T? ValueOrDefault => State == OptionalState.Value ? _value : default;

   /// <summary>Creates an explicitly null <see cref="Optional{T}"/>.</summary>
   public static Optional<T> Null()
      => new(OptionalState.Null, default);

   /// <summary>Creates an <see cref="Optional{T}"/> from <paramref name="value"/>, recording <see cref="OptionalState.Null"/> when <paramref name="value"/> is <see langword="null"/>.</summary>
   public static Optional<T> Of(T value)
      => value is null ? Null() : new(OptionalState.Value, value);

   /// <summary>Extracts the concrete value without throwing.</summary>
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

   /// <summary>Returns the concrete value if present; otherwise returns <paramref name="fallback"/>.</summary>
   public T GetValueOrDefault(T fallback)
      => State == OptionalState.Value ? _value! : fallback;

   /// <summary>Projects the inner value while preserving omitted and explicit-null states.</summary>
   public Optional<TResult> Map<TResult>(Func<T, TResult> selector)
   {
      ArgumentNullException.ThrowIfNull(selector);

      return State switch
      {
         OptionalState.Omitted => Optional<TResult>.Omitted,
         OptionalState.Null => Optional<TResult>.Null(),
         _ => Optional<TResult>.Of(selector(_value!))
      };
   }

   /// <summary>Converts this value into a <see cref="Patch{T}"/> preserving all three states.</summary>
   public Patch<T> ToPatch()
      => State switch
      {
         OptionalState.Omitted => Patch<T>.Omitted,
         OptionalState.Null => Patch<T>.Null(),
         _ => Patch<T>.Of(_value!)
      };

   /// <summary>Implicitly wraps a value or explicit null into an <see cref="Optional{T}"/>.</summary>
   public static implicit operator Optional<T>(T value)
      => Of(value);

   /// <inheritdoc />
   public bool Equals(Optional<T> other)
   {
      if (State != other.State)
      {
         return false;
      }

      return State != OptionalState.Value || EqualityComparer<T>.Default.Equals(_value, other._value);
   }

   /// <inheritdoc />
   public override bool Equals(object? obj)
      => obj is Optional<T> other && Equals(other);

   /// <inheritdoc />
   public override int GetHashCode()
      => State == OptionalState.Value
         ? HashCode.Combine(State, _value)
         : HashCode.Combine(State);

   /// <summary>Compares two <see cref="Optional{T}"/> instances for equality.</summary>
   public static bool operator ==(Optional<T> left, Optional<T> right)
      => left.Equals(right);

   /// <summary>Compares two <see cref="Optional{T}"/> instances for inequality.</summary>
   public static bool operator !=(Optional<T> left, Optional<T> right)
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
