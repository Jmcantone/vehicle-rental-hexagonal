using System;
using System.Text.Json.Serialization;

namespace GtMotive.Estimate.Microservice.Api.UseCases.Vehicles
{
    public record CreateVehicleRequest(
        string Brand,
        string Model,
        string LicensePlate,
        [property: JsonRequired] DateTime ManufacturingDate);
}
