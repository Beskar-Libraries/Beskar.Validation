using Beskar.Validation.Contracts.Enums;

namespace Beskar.Validation.Helpers;

/// <summary>
/// Zero-allocation financial, payment, and decimal precision helpers (Luhn, IBAN mod-97, decimal scale/precision, step checks).
/// </summary>
public static class ValidationFinancialHelpers
{
   /// <summary>Validates a payment card number with Luhn checksum and optional network prefix verification.</summary>
   public static bool IsValidCreditCard(ReadOnlySpan<char> value, CreditCardNetwork network, bool allowSeparators)
   {
      if (value.Length == 0 || value.Length > 32)
      {
         return false;
      }

      if (!char.IsAsciiDigit(value[0]) || !char.IsAsciiDigit(value[^1]))
      {
         return false;
      }

      Span<byte> digits = stackalloc byte[19];
      var count = 0;

      for (var i = 0; i < value.Length; i++)
      {
         var c = value[i];

         if (char.IsAsciiDigit(c))
         {
            if (count >= 19)
            {
               return false;
            }

            digits[count++] = (byte)(c - '0');
         }
         else if (!allowSeparators || (c != ' ' && c != '-'))
         {
            return false;
         }
      }

      if (count < 13)
      {
         return false;
      }

      if (!MatchesCardNetwork(digits[..count], network))
      {
         return false;
      }

      var sum = 0;
      var alternate = false;

      for (var i = count - 1; i >= 0; i--)
      {
         var n = digits[i];

         if (alternate)
         {
            n *= 2;

            if (n > 9)
            {
               n -= 9;
            }
         }

         sum += n;
         alternate = !alternate;
      }

      return sum % 10 == 0;
   }

   /// <summary>Validates an ISO 13616 IBAN using structural checks, known country lengths, and mod-97 arithmetic.</summary>
   public static bool IsValidIban(ReadOnlySpan<char> value, bool allowSpaces)
   {
      if (value.Length < 15 || value.Length > 64 || value[0] == ' ' || value[^1] == ' ')
      {
         return false;
      }

      Span<char> compact = stackalloc char[34];
      var len = 0;

      for (var i = 0; i < value.Length; i++)
      {
         var c = value[i];

         if (c == ' ' && allowSpaces)
         {
            continue;
         }

         if (len >= 34 || !char.IsAsciiLetterOrDigit(c))
         {
            return false;
         }

         compact[len++] = char.ToUpperInvariant(c);
      }

      if (len < 15 || !char.IsAsciiLetterUpper(compact[0]) || !char.IsAsciiLetterUpper(compact[1])
         || !char.IsAsciiDigit(compact[2]) || !char.IsAsciiDigit(compact[3]))
      {
         return false;
      }

      var checkDigits = ((compact[2] - '0') * 10) + (compact[3] - '0');

      if (checkDigits is < 2 or > 98)
      {
         return false;
      }

      var expectedLen = GetExpectedIbanLength(compact[0], compact[1]);

      if (expectedLen > 0 && len != expectedLen)
      {
         return false;
      }

      var remainder = 0;

      for (var i = 4; i < len; i++)
      {
         FeedIbanChar(compact[i], ref remainder);
      }

      for (var i = 0; i < 4; i++)
      {
         FeedIbanChar(compact[i], ref remainder);
      }

      return remainder == 1;
   }

   /// <summary>Validates total decimal precision and fractional scale without allocating strings.</summary>
   public static bool HasValidPrecisionScale(decimal value, int maxPrecision, int maxScale, bool ignoreTrailingZeros)
   {
      if (maxPrecision <= 0 || maxScale < 0 || maxScale > maxPrecision)
      {
         return false;
      }

      if (value == 0m)
      {
         return ignoreTrailingZeros || value.Scale <= maxScale;
      }

      var abs = Math.Abs(value);
      var scale = abs.Scale;

      if (ignoreTrailingZeros && scale > 0)
      {
         Span<int> bits = stackalloc int[4];
         decimal.GetBits(abs, bits);
         var lo = (uint)bits[0];
         var mid = (uint)bits[1];
         var hi = (uint)bits[2];

         while (scale > 0 && DivideBy10Exact(ref hi, ref mid, ref lo))
         {
            scale--;
         }

         var digits = CountDecimalDigits(hi, mid, lo);
         var intDigits = Math.Max(0, digits - scale);
         return scale <= maxScale && intDigits <= (maxPrecision - maxScale);
      }

      Span<int> rawBits = stackalloc int[4];
      decimal.GetBits(abs, rawBits);
      var totalDigits = CountDecimalDigits((uint)rawBits[2], (uint)rawBits[1], (uint)rawBits[0]);
      var rawIntDigits = Math.Max(0, totalDigits - scale);
      return scale <= maxScale && rawIntDigits <= (maxPrecision - maxScale);
   }

   /// <summary>Checks whether <paramref name="value"/> is an exact multiple of <paramref name="step"/>.</summary>
   public static bool IsMultipleOf(decimal value, decimal step)
      => step != 0m && (value % step) == 0m;

   /// <summary>Checks whether <paramref name="value"/> is a multiple of <paramref name="step"/> within floating-point epsilon.</summary>
   public static bool IsMultipleOf(double value, double step)
   {
      if (step == 0d || !double.IsFinite(value) || !double.IsFinite(step))
      {
         return false;
      }

      if (value == 0d)
      {
         return true;
      }

      var quotient = value / step;

      if (!double.IsFinite(quotient))
      {
         return false;
      }

      var nearest = Math.Round(quotient);
      var residual = Math.Abs(Math.FusedMultiplyAdd(-nearest, step, value));
      var absStep = Math.Abs(step);
      var scale = Math.Max(Math.Abs(value), Math.Abs(nearest * step));
      var tolerance = Math.Min(absStep * 1e-6d, scale * 1e-12d);

      return residual <= tolerance;
   }

   /// <summary>Checks whether <paramref name="value"/> is an exact integer multiple of <paramref name="step"/>.</summary>
   public static bool IsMultipleOf(long value, long step)
   {
      if (step == 0)
      {
         return false;
      }

      if (step is 1 or -1)
      {
         return true;
      }

      return (value % step) == 0;
   }

   private static bool MatchesCardNetwork(ReadOnlySpan<byte> digits, CreditCardNetwork network)
   {
      var count = digits.Length;
      var first = digits[0];
      var prefix2 = (first * 10) + digits[1];
      var prefix4 = (prefix2 * 100) + (digits[2] * 10) + digits[3];
      var prefix6 = (prefix4 * 100) + (digits[4] * 10) + digits[5];

      return network switch
      {
         CreditCardNetwork.Any => true,
         CreditCardNetwork.Visa => first == 4 && count is 13 or 16 or 19,
         CreditCardNetwork.Mastercard => count == 16 && (prefix2 is >= 51 and <= 55 || prefix4 is >= 2221 and <= 2720),
         CreditCardNetwork.Amex => count == 15 && prefix2 is 34 or 37,
         CreditCardNetwork.Discover => count is 16 or 19 && (prefix4 == 6011 || prefix2 == 65 || prefix4 is >= 6440 and <= 6499 || prefix6 is >= 622126 and <= 622925),
         _ => false
      };
   }

   private static void FeedIbanChar(char c, ref int remainder)
   {
      if (char.IsAsciiDigit(c))
      {
         remainder = ((remainder * 10) + (c - '0')) % 97;
      }
      else
      {
         var num = c - 'A' + 10;
         remainder = ((remainder * 100) + num) % 97;
      }
   }

   private static int GetExpectedIbanLength(char c0, char c1)
   {
      return ((c0 << 8) | c1) switch
      {
         ('D' << 8) | 'E' => 22,
         ('G' << 8) | 'B' => 22,
         ('F' << 8) | 'R' => 27,
         ('E' << 8) | 'S' => 24,
         ('I' << 8) | 'T' => 27,
         ('N' << 8) | 'L' => 18,
         ('B' << 8) | 'E' => 16,
         ('A' << 8) | 'T' => 20,
         ('C' << 8) | 'H' => 21,
         ('P' << 8) | 'L' => 28,
         ('S' << 8) | 'E' => 24,
         ('N' << 8) | 'O' => 15,
         ('D' << 8) | 'K' => 18,
         ('F' << 8) | 'I' => 18,
         ('I' << 8) | 'E' => 22,
         ('P' << 8) | 'T' => 25,
         ('C' << 8) | 'Z' => 24,
         ('L' << 8) | 'U' => 20,
         ('G' << 8) | 'R' => 27,
         ('H' << 8) | 'U' => 28,
         ('R' << 8) | 'O' => 24,
         ('S' << 8) | 'K' => 24,
         ('S' << 8) | 'I' => 19,
         ('H' << 8) | 'R' => 21,
         ('B' << 8) | 'G' => 22,
         ('E' << 8) | 'E' => 20,
         ('L' << 8) | 'T' => 20,
         ('L' << 8) | 'V' => 21,
         ('M' << 8) | 'T' => 31,
         ('C' << 8) | 'Y' => 28,
         ('I' << 8) | 'S' => 26,
         ('T' << 8) | 'R' => 26,
         ('A' << 8) | 'E' => 23,
         ('S' << 8) | 'A' => 24,
         ('I' << 8) | 'L' => 23,
         ('B' << 8) | 'R' => 29,
         _ => 0
      };
   }

   private static bool DivideBy10Exact(ref uint hi, ref uint mid, ref uint lo)
   {
      var rem = 0UL;
      var qHi = DividePart(hi, ref rem);
      var qMid = DividePart(mid, ref rem);
      var qLo = DividePart(lo, ref rem);

      if (rem != 0)
      {
         return false;
      }

      hi = qHi;
      mid = qMid;
      lo = qLo;
      return true;
   }

   private static uint DividePart(uint part, ref ulong rem)
   {
      var combined = (rem << 32) | part;
      rem = combined % 10UL;
      return (uint)(combined / 10UL);
   }

   private static int CountDecimalDigits(uint hi, uint mid, uint lo)
   {
      var digits = 0;

      while (hi != 0 || mid != 0 || lo != 0)
      {
         var rem = 0UL;
         hi = DividePart(hi, ref rem);
         mid = DividePart(mid, ref rem);
         lo = DividePart(lo, ref rem);
         digits++;
      }

      return Math.Max(digits, 1);
   }
}
