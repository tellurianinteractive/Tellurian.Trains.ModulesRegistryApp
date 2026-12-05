using ModulesRegistry.Data.Extensions;

namespace ModulesRegistry.Forms.Validation;

/// <summary>
/// The text rules behind the custom validation attributes (Migration chapter C.3), in one place, so the JavaScript validators
/// of step 3.5 can be written and tested against the same table of values. An empty value is valid: [Required] decides that.
/// Capitalisation of names isn't here: see NameCapitalizationExtensions in Data, which corrects names when saved.
/// </summary>
public static partial class TextRules
{
    [System.Text.RegularExpressions.GeneratedRegex(@"^https?://[^\s/?#]+\S*$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)]
    private static partial System.Text.RegularExpressions.Regex WebAddress { get; }

    extension(string? text)
    {
        /// <summary>Only Latin letters, digits and some punctuation and symbols.</summary>
        public bool IsOrdinaryText()
        {
            if (text.IsEmpty) return true;
            foreach (var c in text)
            {
                if (c.IsLatinChar()) continue;
                if (c.IsDigit()) continue;
                if (c.IsPermittedPunctuationOrSymbol()) continue;
                return false;
            }
            return true;
        }

        /// <summary>
        /// Email addresses, as corrected when saving (<c>AsEmailAddresses</c>): separated by <c>; ,</c>, spaces or line breaks,
        /// in any case, duplicates allowed (Tellurian.Utilities.Text). Empty is valid.
        /// </summary>
        public bool IsEmailAddressesWhenCorrected() =>
            text.AsEmailAddresses() is not { Length: > 0 } corrected || corrected.IsEmailAddresses;

        /// <summary>
        /// Loco addresses, as corrected when saving (<see cref="LocoAddressExtensions.AsLocoAddresses"/>): numbers and ranges from
        /// 1 to 9999, separated by <c>, ;</c> or spaces, a range in any order. Empty is valid.
        /// </summary>
        public bool IsLocoAddressesWhenCorrected() => text.AsLocoAddresses().TryParseLocoAdresses(out _);

        /// <summary>
        /// A web address, trimmed as when saving: <c>https://</c> or <c>http://</c>, a host and anything after it without spaces. Empty
        /// is valid. Only such an address is shown as a link, so a <c>javascript:</c> address can't run in the user's browser.
        /// </summary>
        public bool IsWebAddress() => text.IsEmpty || WebAddress.IsMatch(text!.Trim());
    }

    extension(char c)
    {
        private bool IsDigit() => c.IsInRange(0x0030, 0x0039);

        // Square brackets for language tags in texts written in several languages (LanguageTaggedText in Services).
        private bool IsPermittedPunctuationOrSymbol() => " ()[],.:;-+*!?%&§#±°²³/«»£€´'\"ºª".Contains(c);
        private bool IsLatinChar() =>
            c.IsInRange(0x0061, 0x007A) ||
            c.IsInRange(0x0041, 0x005A) ||
            c.IsInRange(0x00C0, 0x00FF) ||
            c.IsInRange(0x0100, 0x0148) ||
            c.IsInRange(0x014A, 0x01BF) ||
            c.IsInRange(0x1E00, 0x1E9E); // Up to the capital sharp s, ẞ.
        private bool IsInRange(int firstCodePoint, int lastCodePoint) => c >= firstCodePoint && c <= lastCodePoint;
    }
}