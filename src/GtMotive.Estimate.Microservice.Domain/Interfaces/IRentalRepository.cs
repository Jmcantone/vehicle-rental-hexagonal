using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GtMotive.Estimate.Microservice.Domain.Interfaces
{
    /// <summary>
    /// Port interface for rental persistence operations.
    /// </summary>
    public interface IRentalRepository
    {
        /// <summary>
        /// Gets a rental by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the rental.</param>
        /// <returns>The rental if found; otherwise null.</returns>
        Task<Rental> GetByIdAsync(Guid id);

        /// <summary>
        /// Gets the active rental for a specific person.
        /// </summary>
        /// <param name="personId">The identifier of the person.</param>
        /// <returns>The active rental if found; otherwise null.</returns>
        Task<Rental> GetActiveByPersonIdAsync(string personId);

        /// <summary>
        /// Gets the active rental for a specific vehicle.
        /// </summary>
        /// <param name="vehicleId">The unique identifier of the vehicle.</param>
        /// <returns>The active rental if found; otherwise null.</returns>
        Task<Rental> GetActiveByVehicleIdAsync(Guid vehicleId);

        /// <summary>
        /// Gets all active rentals.
        /// </summary>
        /// <returns>A read-only list of all active rentals.</returns>
        Task<IReadOnlyList<Rental>> GetActiveRentalsAsync();

        /// <summary>
        /// Adds a new rental.
        /// </summary>
        /// <param name="rental">The rental to add.</param>
        /// <returns>A <see cref="Task"/> representing the operation.</returns>
        Task AddAsync(Rental rental);

        /// <summary>
        /// Updates an existing rental.
        /// </summary>
        /// <param name="rental">The rental to update.</param>
        /// <returns>A <see cref="Task"/> representing the operation.</returns>
        Task UpdateAsync(Rental rental);
    }
}
