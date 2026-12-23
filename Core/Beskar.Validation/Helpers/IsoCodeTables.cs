using System.Collections.Frozen;

namespace Beskar.Validation.Helpers;

internal static class IsoCodeTables
{
   private static readonly uint[] CountryMasks = BuildCountryMasks();
   private static readonly FrozenSet<string> CurrencyCodes = BuildCurrencyCodes();

   public static bool IsKnownCountryCode(char upperFirst, char upperSecond)
   {
      var firstIndex = upperFirst - 'A';
      var secondIndex = upperSecond - 'A';

      if ((uint)firstIndex >= 26U || (uint)secondIndex >= 26U)
      {
         return false;
      }

      return (CountryMasks[firstIndex] & (1U << secondIndex)) != 0U;
   }

   public static bool IsKnownCurrencyCode(ReadOnlySpan<char> value)
      => CurrencyCodes.GetAlternateLookup<ReadOnlySpan<char>>().Contains(value);

   private static uint[] BuildCountryMasks()
   {
      var masks = new uint[26];

      AddPairs(masks, 'A', "DEFGILMOQRSTUWXZ");
      AddPairs(masks, 'B', "ABDEFGHIJLMNOQRSTVWYZ");
      AddPairs(masks, 'C', "ACDFGHIKLMNORUVWXYZ");
      AddPairs(masks, 'D', "EJKMOZ");
      AddPairs(masks, 'E', "CEGHRST");
      AddPairs(masks, 'F', "IJKMOR");
      AddPairs(masks, 'G', "ABDEFGHILMNPQRSTUWY");
      AddPairs(masks, 'H', "KMNRTU");
      AddPairs(masks, 'I', "DELMNOQRST");
      AddPairs(masks, 'J', "EMOP");
      AddPairs(masks, 'K', "EGHIMNPRWYZ");
      AddPairs(masks, 'L', "ABCIKRSTUVY");
      AddPairs(masks, 'M', "ACDEFGHKLMNOPQRSTUVWXYZ");
      AddPairs(masks, 'N', "ACEFGILOPRUZ");
      AddPairs(masks, 'O', "M");
      AddPairs(masks, 'P', "AEFGHKLMNRSTWY");
      AddPairs(masks, 'Q', "A");
      AddPairs(masks, 'R', "EOSUW");
      AddPairs(masks, 'S', "ABCDEGHIJKLMNORSTVXYZ");
      AddPairs(masks, 'T', "CDFGHJKLMNORTVWZ");
      AddPairs(masks, 'U', "AGMSYZ");
      AddPairs(masks, 'V', "ACEGINU");
      AddPairs(masks, 'W', "FS");
      AddPairs(masks, 'Y', "ET");
      AddPairs(masks, 'Z', "AMW");

      return masks;
   }

   private static void AddPairs(uint[] masks, char first, string seconds)
   {
      uint mask = 0;

      for (var i = 0; i < seconds.Length; i++)
      {
         mask |= 1U << (seconds[i] - 'A');
      }

      masks[first - 'A'] = mask;
   }

   private static FrozenSet<string> BuildCurrencyCodes()
   {
      var codes = new HashSet<string>(192, StringComparer.OrdinalIgnoreCase);

      AddWords(codes, "AED AFN ALL AMD ANG AOA ARS AUD AWG AZN");
      AddWords(codes, "BAM BBD BDT BGN BHD BIF BMD BND BOB BOV BRL BSD BTN BWP BYN BZD");
      AddWords(codes, "CAD CDF CHE CHF CHW CLF CLP CNY COP COU CRC CUC CUP CVE CZK");
      AddWords(codes, "DJF DKK DOP DZD EGP ERN ETB EUR FJD FKP");
      AddWords(codes, "GBP GEL GHS GIP GMD GNF GTQ GYD HKD HNL HTG HUF");
      AddWords(codes, "IDR ILS INR IQD IRR ISK JMD JOD JPY");
      AddWords(codes, "KES KGS KHR KMF KPW KRW KWD KYD KZT");
      AddWords(codes, "LAK LBP LKR LRD LSL LYD");
      AddWords(codes, "MAD MDL MGA MKD MMK MNT MOP MRU MUR MVR MWK MXN MXV MYR MZN");
      AddWords(codes, "NAD NGN NIO NOK NPR NZD OMR PAB PEN PGK PHP PKR PLN PYG QAR");
      AddWords(codes, "RON RSD RUB RWF SAR SBD SCR SDG SEK SGD SHP SLE SLL SOS SRD SSP STN SVC SYP SZL");
      AddWords(codes, "THB TJS TMT TND TOP TRY TTD TWD TZS");
      AddWords(codes, "UAH UGX USD USN UYI UYU UYW UZS VED VES VND VUV WST");
      AddWords(codes, "XAF XAG XAU XBA XBB XBC XBD XCD XCG XDR XOF XPD XPF XPT XSU XTS XUA XXX");
      AddWords(codes, "YER ZAR ZMW ZWG ZWL");

      return codes.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
   }

   private static void AddWords(HashSet<string> codes, string spaceSeparated)
   {
      var start = 0;

      while (start < spaceSeparated.Length)
      {
         var next = spaceSeparated.IndexOf(' ', start);

         if (next < 0)
         {
            codes.Add(spaceSeparated.Substring(start));
            break;
         }

         if (next > start)
         {
            codes.Add(spaceSeparated.Substring(start, next - start));
         }

         start = next + 1;
      }
   }
}
