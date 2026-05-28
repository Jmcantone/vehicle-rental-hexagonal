using System;

namespace GtMotive.Estimate.Microservice.ApplicationCore.UseCases.RentVehicle
{
    /// <summary>
    /// Output message for the Rent Vehicle use case.
    /// </summary>
    public class RentVehicleOutput : IUseCaseOutput
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RentVehicleOutput"/> class.
        /// </summary>
        /// <param name="id">The unique identifier of the rental.</param>
        /// <param name="personId">The identifier of the person.</param>
        /// <param name="vehicleId">The identifier of the vehicle.</param>
        /// <param name="startDate">The start date of the rental.</param>
        /// <param name="status">The status of the rental.</param>
        public RentVehicleOutput(Guid id, string personId, Guid vehicleId, DateTime startDate, string status)
        {
            Id = id;
            PersonId = personId;
            VehicleId = vehicleId;
            StartDate = startDate;
            Status = status;
        }

        /// <summary>
        /// Gets the unique identifier of the rental.
        /// </summary>
        public Guid Id { get; }

        /// <summary>
        /// Gets the identifier of the person.
        /// </summary>
        public string PersonId { get; }

        /// <summary>
        /// Gets the identifier of the vehicle.
        /// </summary>
        public Guid VehicleId { get; }

        /// <summary>
        /// Gets the start date of the rental.
        /// </summary>
        public DateTime StartDate { get; }

        /// <summary>
        /// Gets the status of the rental.
        /// </summary>
        public string Status { get; }
    }
}
