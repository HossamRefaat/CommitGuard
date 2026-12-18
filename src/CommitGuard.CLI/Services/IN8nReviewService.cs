using CommitGuard.CLI.Models;

namespace CommitGuard.CLI.Services;

public interface IN8nReviewService
{
    Task<ReviewResponse> SendReviewRequestAsync(
        ReviewRequest request,
        CancellationToken cancellationToken = default);
}