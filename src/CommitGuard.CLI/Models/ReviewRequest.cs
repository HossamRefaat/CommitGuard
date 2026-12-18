namespace CommitGuard.CLI.Models;

public sealed record ReviewRequest(
    string RepositoryId,
    string RepositoryPath,
    string Branch,
    IReadOnlyList<string> ChangedFilePaths,
    string Diff,
    IReadOnlyList<ReviewFile> Files
);

public sealed record ReviewFile(
    string RelativePath,
    string Content
);