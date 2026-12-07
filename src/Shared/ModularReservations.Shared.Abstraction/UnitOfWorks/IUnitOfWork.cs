namespace ModularReservations.Shared.UnitOfWorks;

public interface IUnitOfWork
{
    Task CommitAsync(CancellationToken cancellationToken);
}
