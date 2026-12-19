using System.Text.RegularExpressions;

namespace ModulesRegistry.Services.MeetingPages;

/// <summary>Removes email addresses and phone numbers from a text of an external page, since what is stored of it has no contact details.</summary>
/// <remarks>Names in the running text can't be told apart from other words, and are left.</remarks>
public static partial class ContactDetails
{
    public const string Removed = "[…]";

    extension(string text)
    {
        public string WithoutContactDetails => PhonePattern().Replace(EmailPattern().Replace(text, Removed), Removed);
    }

    // Also written with (at) and (dot) or (punkt).
    [GeneratedRegex(@"[\w.+-]+ ?(?:@|[(\[](?:at|a|ät)[)\]]) ?[\w-]+(?:(?:\.| ?[(\[](?:dot|punkt)[)\]] ?)[\w-]+)+", RegexOptions.IgnoreCase)]
    private static partial Regex EmailPattern();

    // International (+49, 0049), national with an area code (0172/2014381, 070-123 45 67), and any number after a word for telephone.
    // Not dates and years: 05-08 2027.
    [GeneratedRegex(@"(?<![\w.,:/=&?-])(?!\d\d? ?[-–/] ?\d\d?[ /-]+(?:19|20)\d\d\b)(?:(?:\+|00)\d{1,3}[ \d()/-]{6,18}\d|\(?0\d{1,5}\)?[ /-]+\d[\d /-]{3,12}\d|0\d{8,12})(?!\w)|(?<=\b(?:tel|telefon|mobil|mobile|handy|tlf|phone)\.?:? ?)\d[\d /-]{5,}\d", RegexOptions.IgnoreCase)]
    private static partial Regex PhonePattern();
}