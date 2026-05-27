using System;

namespace GtMotive.Estimate.Microservice.Api.UseCases.Vehicles
{
    public record VehicleResponse(
        Guid Id,
        string Brand,
        string Model,
        string LicensePlate,
        DateTime ManufacturingDate);
}
