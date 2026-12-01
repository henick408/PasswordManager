namespace PasswordManager.Utils;

public enum PasswordStrengthLevel
{
    None,
    VeryWeak,
    Weak,
    Fair,
    Strong,
    VeryStrong
}

public static class PasswordStrength
{
    private const int LowercasePool = 26;
    private const int UppercasePool = 26;
    private const int DigitPool = 10;
    private const int AsciiSymbolPool = 33;
    private const int OtherPool = 100;

    public static (double Bits, PasswordStrengthLevel Level) Evaluate(string? password)
    {
        if (string.IsNullOrEmpty(password)) return (0, PasswordStrengthLevel.None);

        bool hasLower = false, hasUpper = false, hasDigit = false, hasSymbol = false, hasOther = false;
        int effectiveLength = 0;
        char? previous = null;

        foreach (char character in password)
        {
            if (character is >= 'a' and <= 'z') hasLower = true;
            else if (character is >= 'A' and <= 'Z') hasUpper = true;
            else if (character is >= '0' and <= '9') hasDigit = true;
            else if (character < 128) hasSymbol = true;
            else hasOther = true;

            if (previous is null || Math.Abs(character - previous.Value) > 1)
            {
                effectiveLength++;
            }
            previous = character;
        }

        int poolSize = (hasLower ? LowercasePool : 0)
                       + (hasUpper ? UppercasePool : 0)
                       + (hasDigit ? DigitPool : 0)
                       + (hasSymbol ? AsciiSymbolPool : 0)
                       + (hasOther ? OtherPool : 0);

        double bits = effectiveLength * Math.Log2(poolSize);
        return (bits, ToLevel(bits));
    }

    private static PasswordStrengthLevel ToLevel(double bits) => bits switch
    {
        < 28 => PasswordStrengthLevel.VeryWeak,
        < 36 => PasswordStrengthLevel.Weak,
        < 60 => PasswordStrengthLevel.Fair,
        < 80 => PasswordStrengthLevel.Strong,
        _ => PasswordStrengthLevel.VeryStrong
    };
}
