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
    /// In-memory implementation of <see cref="IVehicleRepository"/> using a thread-safe concurrent dictionary.
    /// Registered as a singleton to maintain state across requests during the same process execution.
    /// </summary>
    public class InMemoryVehicleRepository : IVehicleRepository
    {
        private readonly ConcurrentDictionary<Guid, Vehicle> _vehicles = new();

        /// <inheritdoc/>
        public Task<Vehicle> GetByIdAsync(Guid id)
        {
            _vehicles.TryGetValue(id, out var vehicle);
            return Task.FromResult(vehicle);
        }

        /// <inheritdoc/>
        public Task<Vehicle> GetByLicensePlateAsync(string licensePlate)
        {
            var vehicle = _vehicles.Values
                .FirstOrDefault(v => string.Equals(v.LicensePlate, licensePlate, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(vehicle);
        }

        /// <inheritdoc/>
        public Task<IReadOnlyList<Vehicle>> GetAllAsync()
        {
            IReadOnlyList<Vehicle> vehicles = _vehicles.Values.ToList().AsReadOnly();
            return Task.FromResult(vehicles);
        }

        /// <inheritdoc/>
        public Task AddAsync(Vehicle vehicle)
        {
            ArgumentNullException.ThrowIfNull(vehicle);

            _vehicles.TryAdd(vehicle.Id, vehicle);
            return Task.CompletedTask;
        }
    }
}
