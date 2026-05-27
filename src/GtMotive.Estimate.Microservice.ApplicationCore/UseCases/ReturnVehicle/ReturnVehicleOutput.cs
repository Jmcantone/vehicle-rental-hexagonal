using System;

namespace GtMotive.Estimate.Microservice.ApplicationCore.UseCases.ReturnVehicle
{
    /// <summary>
    /// Output message for the Return Vehicle use case.
    /// </summary>
    public class ReturnVehicleOutput : IUseCaseOutput
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ReturnVehicleOutput"/> class.
        /// </summary>
        /// <param name="id">The unique identifier of the rental.</param>
        /// <param name="personId">The identifier of the person who rented the vehicle.</param>
        /// <param name="vehicleId">The identifier of the rented vehicle.</param>
        /// <param name="startDate">The start date of the rental.</param>
        /// <param name="status">The current status of the rental.</param>
        public ReturnVehicleOutput(Guid id, string personId, Guid vehicleId, DateTime startDate, string status)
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
        /// Gets the identifier of the person who rented the vehicle.
        /// </summary>
        public string PersonId { get; }

        /// <summary>
        /// Gets the identifier of the rented vehicle.
        /// </summary>
        public Guid VehicleId { get; }

        /// <summary>
        /// Gets the start date of the rental.
        /// </summary>
        public DateTime StartDate { get; }

        /// <summary>
        /// Gets the current status of the rental.
        /// </summary>
        public string Status { get; }
    }
}
