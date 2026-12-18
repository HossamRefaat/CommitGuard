namespace CommitGuard.CLI.Models;

public sealed record ReviewFinding(
    string Severity,
    string Category,
    string FilePath,
    int? LineNumber,
    string ProblematicCode,
    string Explanation,
    string SuggestedFix
);