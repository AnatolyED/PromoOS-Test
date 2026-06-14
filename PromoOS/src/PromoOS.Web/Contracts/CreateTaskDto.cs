using PromoOS.Web.Models;

namespace PromoOS.Web.Contracts;

public record CreateTaskDTO(string Title, Priority Priority = Priority.Medium);
