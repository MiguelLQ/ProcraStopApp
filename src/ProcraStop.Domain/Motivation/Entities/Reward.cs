namespace ProcraStop.Domain.Motivation.Entities;

public sealed class Reward
{
    private Reward() { }
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public int Cost { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public static Reward Create(string name, int cost)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Escribe una recompensa.", nameof(name));
        if (name.Trim().Length > 160) throw new ArgumentException("La recompensa debe tener máximo 160 caracteres.", nameof(name));
        if (cost is < 10 or > 10000) throw new ArgumentOutOfRangeException(nameof(cost), "El costo debe estar entre 10 y 10000 puntos.");
        return new Reward { Id = Guid.NewGuid(), Name = name.Trim(), Cost = cost, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
    }
    public void Archive() => IsActive = false;
    public static Reward Rehydrate(Guid id, string name, int cost, bool active, DateTime createdAtUtc) =>
        new() { Id = id, Name = name, Cost = cost, IsActive = active, CreatedAtUtc = createdAtUtc };
}
