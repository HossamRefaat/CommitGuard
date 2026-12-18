namespace CommitGuard.CLI.Git;

public sealed record StagedChanges(
    IReadOnlyList<string> Files,
    string Diff
)
{
    public bool HasChanges => Files.Count > 0;
}