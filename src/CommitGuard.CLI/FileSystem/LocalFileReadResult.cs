namespace CommitGuard.CLI.FileSystem;

public sealed record SkippedFile(
    string Path,
    string Reason
);

public sealed record LocalFileReadResult(
    IReadOnlyList<SourceFileContent> Files,
    IReadOnlyList<SkippedFile> SkippedFiles
);