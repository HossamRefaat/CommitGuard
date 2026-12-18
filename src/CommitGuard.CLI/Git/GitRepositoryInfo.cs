namespace CommitGuard.CLI.Git;

public sealed record GitRepositoryInfo(
    string RootPath,
    string CurrentBranch
);