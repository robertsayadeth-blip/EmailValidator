using System.Net.Mail;
using System.Text.RegularExpressions;

namespace MyClassLibrary;

/// <summary>
/// Result of validating an email address, including the reason for failure if invalid.
/// </summary>
public enum EmailValidationError
{
    None,
    Empty,
    TooLong,
    InvalidFormat,
    InvalidDomain,
    MultipleAtSigns,
    LocalPartTooLong,
    DomainTooLong,
    ConsecutiveDots,
    LeadingOrTrailingDot
}

public readonly struct EmailValidationResult
{
    public bool IsValid { get; }
    public EmailValidationError Error { get; }

    private EmailValidationResult(bool isValid, EmailValidationError error)
    {
        IsValid = isValid;
        Error = error;
    }

    public static EmailValidationResult Success() => new(true, EmailValidationError.None);
    public static EmailValidationResult Failure(EmailValidationError error) => new(false, error);

    public override string ToString() =>
        IsValid ? "Valid" : $"Invalid ({Error})";
}

/// <summary>
/// Validates email addresses against RFC 5321/5322-inspired rules.
/// Not a full RFC implementation (that grammar is notoriously complex),
/// but covers the practical cases that matter for real-world input.
/// </summary>
public static class EmailValidator
{
    private const int MaxTotalLength = 254;   // RFC 5321
    private const int MaxLocalPartLength = 64; // RFC 5321
    private const int MaxDomainLength = 253;

    // Local part: letters, digits, and the common special chars, allowing dot-separated
    // segments (but not leading/trailing/consecutive dots — checked separately).
    private static readonly Regex LocalPartPattern = new(
        @"^[a-zA-Z0-9!#$%&'*+/=?^_`{|}~-]+(?:\.[a-zA-Z0-9!#$%&'*+/=?^_`{|}~-]+)*$",
        RegexOptions.Compiled);

    // Domain: labels of letters/digits/hyphens (not starting or ending with a hyphen),
    // separated by dots, with a final TLD label of at least two letters.
    private static readonly Regex DomainPattern = new(
        @"^(?:[a-zA-Z0-9](?:[a-zA-Z0-9-]*[a-zA-Z0-9])?\.)+[a-zA-Z]{2,}$",
        RegexOptions.Compiled);

    /// <summary>
    /// Returns true if the address is a valid, well-formed email address.
    /// </summary>
    public static bool IsValid(string? email) => Validate(email).IsValid;

    /// <summary>
    /// Validates an email address and returns a detailed result explaining
    /// why it failed, if it did.
    /// </summary>
    public static EmailValidationResult Validate(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return EmailValidationResult.Failure(EmailValidationError.Empty);
        }

        email = email.Trim();

        if (email.Length > MaxTotalLength)
        {
            return EmailValidationResult.Failure(EmailValidationError.TooLong);
        }

        // Exactly one '@' separating local part and domain.
        var atCount = email.Count(c => c == '@');
        if (atCount != 1)
        {
            return EmailValidationResult.Failure(EmailValidationError.MultipleAtSigns);
        }

        var parts = email.Split('@');
        var localPart = parts[0];
        var domain = parts[1];

        if (localPart.Length == 0 || domain.Length == 0)
        {
            return EmailValidationResult.Failure(EmailValidationError.InvalidFormat);
        }

        if (localPart.StartsWith('.') || localPart.EndsWith('.') ||
            domain.StartsWith('.') || domain.EndsWith('.'))
        {
            return EmailValidationResult.Failure(EmailValidationError.LeadingOrTrailingDot);
        }

        if (localPart.Contains("..") || domain.Contains(".."))
        {
            return EmailValidationResult.Failure(EmailValidationError.ConsecutiveDots);
        }

        if (localPart.Length > MaxLocalPartLength)
        {
            return EmailValidationResult.Failure(EmailValidationError.LocalPartTooLong);
        }

        if (domain.Length > MaxDomainLength)
        {
            return EmailValidationResult.Failure(EmailValidationError.DomainTooLong);
        }

        if (!LocalPartPattern.IsMatch(localPart))
        {
            return EmailValidationResult.Failure(EmailValidationError.InvalidFormat);
        }

        if (!DomainPattern.IsMatch(domain))
        {
            return EmailValidationResult.Failure(EmailValidationError.InvalidDomain);
        }

        return EmailValidationResult.Success();
    }

    /// <summary>
    /// Validates using .NET's built-in MailAddress parser as a secondary check.
    /// Useful as a cross-check, since MailAddress is more permissive than this
    /// validator's stricter rules (e.g. it allows some formats not common in practice).
    /// </summary>
    public static bool IsValidAccordingToMailAddress(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        try
        {
            var address = new MailAddress(email);
            return address.Address == email.Trim();
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>
    /// Filters a collection of addresses down to only the valid ones.
    /// </summary>
    public static IEnumerable<string> FilterValid(IEnumerable<string?> emails) =>
        emails.Where(IsValid)!;
}
