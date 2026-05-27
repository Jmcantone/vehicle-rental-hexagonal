using System;

namespace GtMotive.Estimate.Microservice.Api.UseCases.Rentals
{
    public record RentalResponse(
        Guid Id,
        string PersonId,
        Guid VehicleId,
        DateTime StartDate,
        string Status);
}
