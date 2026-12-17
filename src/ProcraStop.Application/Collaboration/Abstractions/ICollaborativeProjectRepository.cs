using ProcraStop.Domain.Collaboration.Entities;

namespace ProcraStop.Application.Collaboration.Abstractions;

public interface ICollaborativeProjectRepository
{
    Task<IReadOnlyList<CollaborativeProject>> GetAllAsync(CancellationToken ct = default);
    Task<CollaborativeProject?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(CollaborativeProject project, CancellationToken ct = default);
    Task UpdateAsync(CollaborativeProject project, CancellationToken ct = default);
}
