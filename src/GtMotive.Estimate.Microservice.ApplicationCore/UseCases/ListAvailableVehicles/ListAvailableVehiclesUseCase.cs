using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GtMotive.Estimate.Microservice.Domain.Interfaces;

namespace GtMotive.Estimate.Microservice.ApplicationCore.UseCases.ListAvailableVehicles
{
    /// <summary>
    /// Use case that lists all vehicles available for rental.
    /// A vehicle is available if it does not have an active rental.
    /// </summary>
    public class ListAvailableVehiclesUseCase : IUseCase<ListAvailableVehiclesInput>
    {
        private readonly IVehicleRepository _vehicleRepository;
        private readonly IRentalRepository _rentalRepository;
        private readonly IListAvailableVehiclesOutputPort _outputPort;

        /// <summary>
        /// Initializes a new instance of the <see cref="ListAvailableVehiclesUseCase"/> class.
        /// </summary>
        /// <param name="vehicleRepository">The vehicle repository.</param>
        /// <param name="rentalRepository">The rental repository.</param>
        /// <param name="outputPort">The output port for presenting results.</param>
        public ListAvailableVehiclesUseCase(
            IVehicleRepository vehicleRepository,
            IRentalRepository rentalRepository,
            IListAvailableVehiclesOutputPort outputPort)
        {
            _vehicleRepository = vehicleRepository;
            _rentalRepository = rentalRepository;
            _outputPort = outputPort;
        }

        /// <summary>
        /// Executes the use case: fetches all vehicles, excludes those with active rentals,
        /// and presents the available vehicles through the output port.
        /// </summary>
        /// <param name="input">The input message.</param>
        /// <returns>A <see cref="Task"/> representing the operation.</returns>
        public async Task Execute(ListAvailableVehiclesInput input)
        {
            var allVehicles = await _vehicleRepository.GetAllAsync().ConfigureAwait(false);
            var activeRentals = await _rentalRepository.GetActiveRentalsAsync().ConfigureAwait(false);

            var rentedVehicleIds = new HashSet<System.Guid>(activeRentals.Select(r => r.VehicleId));

            var availableVehicles = allVehicles
                .Where(v => !rentedVehicleIds.Contains(v.Id))
                .Select(v => new VehicleItem(v.Id, v.Brand, v.Model, v.LicensePlate, v.ManufacturingDate))
                .ToList();

            var output = new ListAvailableVehiclesOutput(availableVehicles);
            _outputPort.StandardHandle(output);
        }
    }
}
