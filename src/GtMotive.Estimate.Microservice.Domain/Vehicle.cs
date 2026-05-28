using System;

namespace GtMotive.Estimate.Microservice.Domain
{
    /// <summary>
    /// Represents a vehicle in the fleet.
    /// </summary>
    public class Vehicle
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Vehicle"/> class.
        /// </summary>
        /// <param name="id">The unique identifier for the vehicle.</param>
        /// <param name="brand">The vehicle brand.</param>
        /// <param name="model">The vehicle model.</param>
        /// <param name="licensePlate">The vehicle license plate.</param>
        /// <param name="manufacturingDate">The date the vehicle was manufactured.</param>
        public Vehicle(Guid id, string brand, string model, string licensePlate, DateTime manufacturingDate)
        {
            if (id == Guid.Empty)
            {
                throw new DomainException("Vehicle Id cannot be empty.");
            }

            if (string.IsNullOrWhiteSpace(brand))
            {
                throw new DomainException("Brand is required.");
            }

            if (string.IsNullOrWhiteSpace(model))
            {
                throw new DomainException("Model is required.");
            }

            if (string.IsNullOrWhiteSpace(licensePlate))
            {
                throw new DomainException("LicensePlate is required.");
            }

            Id = id;
            Brand = brand;
            Model = model;
            LicensePlate = licensePlate;
            ManufacturingDate = manufacturingDate;
            CreatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Gets the unique identifier of the vehicle.
        /// </summary>
        public Guid Id { get; private set; }

        /// <summary>
        /// Gets the brand of the vehicle.
        /// </summary>
        public string Brand { get; private set; }

        /// <summary>
        /// Gets the model of the vehicle.
        /// </summary>
        public string Model { get; private set; }

        /// <summary>
        /// Gets the license plate of the vehicle.
        /// </summary>
        public string LicensePlate { get; private set; }

        /// <summary>
        /// Gets the manufacturing date of the vehicle.
        /// </summary>
        public DateTime ManufacturingDate { get; private set; }

        /// <summary>
        /// Gets the date and time when the vehicle was created in the system.
        /// </summary>
        public DateTime CreatedAt { get; private set; }
    }
}
