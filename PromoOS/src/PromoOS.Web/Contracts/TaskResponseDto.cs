using PromoOS.Web.Models;

namespace PromoOS.Web.Contracts;

public record TaskResponseDto(
    Guid Id,
    string Title,
    bool IsCompleted,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt,
    Priority Priority
    );
