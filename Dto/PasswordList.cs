namespace PasswordManager.Dto;

public sealed record PasswordList(IList<PasswordEntry> Entries, int SkippedCount);
