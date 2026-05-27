using System;
using System.Text.Json.Serialization;

namespace GtMotive.Estimate.Microservice.Api.UseCases.Rentals
{
    public record RentVehicleRequest(
        string PersonId,
        [property: JsonRequired] Guid VehicleId);
}
