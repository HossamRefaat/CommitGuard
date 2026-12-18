namespace CommitGuard.CLI.FileSystem;

public sealed record SourceFileContent(
    string RelativePath,
    string FullPath,
    string Content
);