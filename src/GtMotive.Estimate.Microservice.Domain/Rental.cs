using System;

namespace GtMotive.Estimate.Microservice.Domain
{
    /// <summary>
    /// Represents a vehicle rental in the fleet management system.
    /// </summary>
    public class Rental
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Rental"/> class.
        /// </summary>
        /// <param name="vehicleId">The identifier of the rented vehicle.</param>
        /// <param name="personId">The identifier of the person renting the vehicle.</param>
        public Rental(Guid vehicleId, string personId)
        {
            Id = Guid.NewGuid();
            VehicleId = vehicleId;
            PersonId = personId;
            StartDate = DateTime.UtcNow;
            Status = RentalStatus.Active;
        }

        /// <summary>
        /// Gets the unique identifier of the rental.
        /// </summary>
        public Guid Id { get; private set; }

        /// <summary>
        /// Gets the identifier of the rented vehicle.
        /// </summary>
        public Guid VehicleId { get; private set; }

        /// <summary>
        /// Gets the identifier of the person who rented the vehicle.
        /// </summary>
        public string PersonId { get; private set; }

        /// <summary>
        /// Gets the start date of the rental.
        /// </summary>
        public DateTime StartDate { get; private set; }

        /// <summary>
        /// Gets the current status of the rental.
        /// </summary>
        public RentalStatus Status { get; private set; }

        /// <summary>
        /// Marks the rental as returned.
        /// </summary>
        /// <exception cref="DomainException">Thrown when the rental has already been returned.</exception>
        public void MarkAsReturned()
        {
            if (Status == RentalStatus.Returned)
            {
                throw new DomainException("The rental has already been returned.");
            }

            Status = RentalStatus.Returned;
        }
    }
}
