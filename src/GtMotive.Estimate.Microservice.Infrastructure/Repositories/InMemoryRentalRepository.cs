using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GtMotive.Estimate.Microservice.Domain;
using GtMotive.Estimate.Microservice.Domain.Interfaces;

namespace GtMotive.Estimate.Microservice.Infrastructure.Repositories
{
    /// <summary>
    /// In-memory implementation of <see cref="IRentalRepository"/> using a thread-safe concurrent dictionary.
    /// Registered as a singleton to maintain state across requests during the same process execution.
    /// </summary>
    public class InMemoryRentalRepository : IRentalRepository
    {
        private readonly ConcurrentDictionary<Guid, Rental> _rentals = new();

        /// <inheritdoc/>
        public Task<Rental> GetByIdAsync(Guid id)
        {
            _rentals.TryGetValue(id, out var rental);
            return Task.FromResult(rental);
        }

        /// <inheritdoc/>
        public Task<Rental> GetActiveByPersonIdAsync(string personId)
        {
            var rental = _rentals.Values
                .FirstOrDefault(r => r.PersonId == personId && r.Status == RentalStatus.Active);
            return Task.FromResult(rental);
        }

        /// <inheritdoc/>
        public Task<Rental> GetActiveByVehicleIdAsync(Guid vehicleId)
        {
            var rental = _rentals.Values
                .FirstOrDefault(r => r.VehicleId == vehicleId && r.Status == RentalStatus.Active);
            return Task.FromResult(rental);
        }

        /// <inheritdoc/>
        public Task<IReadOnlyList<Rental>> GetActiveRentalsAsync()
        {
            var activeRentals = _rentals.Values
                .Where(r => r.Status == RentalStatus.Active)
                .ToList();
            return Task.FromResult<IReadOnlyList<Rental>>(activeRentals);
        }

        /// <inheritdoc/>
        public Task AddAsync(Rental rental)
        {
            ArgumentNullException.ThrowIfNull(rental);
            _rentals[rental.Id] = rental;
            return Task.CompletedTask;
        }

        /// <inheritdoc/>
        public Task UpdateAsync(Rental rental)
        {
            ArgumentNullException.ThrowIfNull(rental);
            _rentals.AddOrUpdate(rental.Id, rental, (_, _) => rental);
            return Task.CompletedTask;
        }
    }
}
