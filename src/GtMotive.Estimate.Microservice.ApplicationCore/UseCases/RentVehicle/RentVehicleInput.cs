using System;

namespace GtMotive.Estimate.Microservice.ApplicationCore.UseCases.RentVehicle
{
    /// <summary>
    /// Input message for the Rent Vehicle use case.
    /// </summary>
    public class RentVehicleInput : IUseCaseInput
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RentVehicleInput"/> class.
        /// </summary>
        /// <param name="personId">The identifier of the person renting the vehicle.</param>
        /// <param name="vehicleId">The identifier of the vehicle to rent.</param>
        public RentVehicleInput(string personId, Guid vehicleId)
        {
            PersonId = personId;
            VehicleId = vehicleId;
        }

        /// <summary>
        /// Gets the identifier of the person renting the vehicle.
        /// </summary>
        public string PersonId { get; }

        /// <summary>
        /// Gets the identifier of the vehicle to rent.
        /// </summary>
        public Guid VehicleId { get; }
    }
}
