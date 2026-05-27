using System;

namespace GtMotive.Estimate.Microservice.ApplicationCore.UseCases.ListAvailableVehicles
{
    /// <summary>
    /// Represents a vehicle item in the available vehicles list.
    /// </summary>
    public class VehicleItem
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="VehicleItem"/> class.
        /// </summary>
        /// <param name="id">The vehicle identifier.</param>
        /// <param name="brand">The vehicle brand.</param>
        /// <param name="model">The vehicle model.</param>
        /// <param name="licensePlate">The vehicle license plate.</param>
        /// <param name="manufacturingDate">The vehicle manufacturing date.</param>
        public VehicleItem(Guid id, string brand, string model, string licensePlate, DateTime manufacturingDate)
        {
            Id = id;
            Brand = brand;
            Model = model;
            LicensePlate = licensePlate;
            ManufacturingDate = manufacturingDate;
        }

        /// <summary>
        /// Gets the vehicle identifier.
        /// </summary>
        public Guid Id { get; }

        /// <summary>
        /// Gets the vehicle brand.
        /// </summary>
        public string Brand { get; }

        /// <summary>
        /// Gets the vehicle model.
        /// </summary>
        public string Model { get; }

        /// <summary>
        /// Gets the vehicle license plate.
        /// </summary>
        public string LicensePlate { get; }

        /// <summary>
        /// Gets the vehicle manufacturing date.
        /// </summary>
        public DateTime ManufacturingDate { get; }
    }
}
