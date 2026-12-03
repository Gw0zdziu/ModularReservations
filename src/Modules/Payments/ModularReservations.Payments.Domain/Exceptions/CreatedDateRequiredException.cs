using ModularReservations.Shared.Exceptions;

namespace ModularReservations.Payments.Domain.Exceptions;

public sealed class CreatedDateRequiredException : DomainException
{
    public CreatedDateRequiredException() : base("Created date must be specified.")
    {
    }
}
