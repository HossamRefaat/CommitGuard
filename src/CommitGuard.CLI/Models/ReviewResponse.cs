namespace CommitGuard.CLI.Models;

public sealed record ReviewResponse(
    string Summary,
    string CommitMessage,
    IReadOnlyList<ReviewFinding> Findings
);