using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GtMotive.Estimate.Microservice.Domain.Interfaces
{
    /// <summary>
    /// Port interface for vehicle persistence operations.
    /// </summary>
    public interface IVehicleRepository
    {
        /// <summary>
        /// Gets a vehicle by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the vehicle.</param>
        /// <returns>The vehicle if found; otherwise null.</returns>
        Task<Vehicle> GetByIdAsync(Guid id);

        /// <summary>
        /// Gets a vehicle by its license plate.
        /// </summary>
        /// <param name="licensePlate">The license plate to search for.</param>
        /// <returns>The vehicle if found; otherwise null.</returns>
        Task<Vehicle> GetByLicensePlateAsync(string licensePlate);

        /// <summary>
        /// Gets all vehicles in the fleet.
        /// </summary>
        /// <returns>A read-only list of all vehicles.</returns>
        Task<IReadOnlyList<Vehicle>> GetAllAsync();

        /// <summary>
        /// Adds a new vehicle to the fleet.
        /// </summary>
        /// <param name="vehicle">The vehicle to add.</param>
        /// <returns>A <see cref="Task"/> representing the operation.</returns>
        Task AddAsync(Vehicle vehicle);
    }
}
