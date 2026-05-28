using System;
using System.Threading.Tasks;
using GtMotive.Estimate.Microservice.Domain;
using GtMotive.Estimate.Microservice.Domain.Interfaces;

namespace GtMotive.Estimate.Microservice.ApplicationCore.UseCases.RentVehicle
{
    /// <summary>
    /// Use case for renting a vehicle from the fleet.
    /// </summary>
    public class RentVehicleUseCase : IUseCase<RentVehicleInput>
    {
        private readonly IVehicleRepository _vehicleRepository;
        private readonly IRentalRepository _rentalRepository;
        private readonly IRentVehicleOutputPort _outputPort;

        /// <summary>
        /// Initializes a new instance of the <see cref="RentVehicleUseCase"/> class.
        /// </summary>
        /// <param name="vehicleRepository">The vehicle repository.</param>
        /// <param name="rentalRepository">The rental repository.</param>
        /// <param name="outputPort">The output port for communicating results.</param>
        public RentVehicleUseCase(
            IVehicleRepository vehicleRepository,
            IRentalRepository rentalRepository,
            IRentVehicleOutputPort outputPort)
        {
            _vehicleRepository = vehicleRepository ?? throw new ArgumentNullException(nameof(vehicleRepository));
            _rentalRepository = rentalRepository ?? throw new ArgumentNullException(nameof(rentalRepository));
            _outputPort = outputPort ?? throw new ArgumentNullException(nameof(outputPort));
        }

        /// <summary>
        /// Executes the Rent Vehicle use case.
        /// </summary>
        /// <param name="input">The input data for renting a vehicle.</param>
        /// <returns>A <see cref="Task"/> representing the operation.</returns>
        public async Task Execute(RentVehicleInput input)
        {
            if (input == null)
            {
                _outputPort.BadRequestHandle("Input cannot be null.");
                return;
            }

            // 1. Validate PersonId is not null/empty
            if (string.IsNullOrWhiteSpace(input.PersonId))
            {
                _outputPort.BadRequestHandle("PersonId is required.");
                return;
            }

            // 2. Validate VehicleId is not empty Guid
            if (input.VehicleId == Guid.Empty)
            {
                _outputPort.BadRequestHandle("VehicleId is required and must be a valid identifier.");
                return;
            }

            // 3. Check vehicle exists
            var vehicle = await _vehicleRepository.GetByIdAsync(input.VehicleId).ConfigureAwait(false);
            if (vehicle == null)
            {
                _outputPort.NotFoundHandle("The vehicle was not found.");
                return;
            }

            // 4. Check vehicle is available (no active rental)
            var activeVehicleRental = await _rentalRepository.GetActiveByVehicleIdAsync(input.VehicleId).ConfigureAwait(false);
            if (activeVehicleRental != null)
            {
                _outputPort.ConflictHandle("The vehicle is not available. It already has an active rental.");
                return;
            }

            // 5. Check person doesn't already have an active rental
            var activePersonRental = await _rentalRepository.GetActiveByPersonIdAsync(input.PersonId).ConfigureAwait(false);
            if (activePersonRental != null)
            {
                _outputPort.ConflictHandle("The person already has an active rental.");
                return;
            }

            // 6. Create Rental and persist
            var rental = new Rental(input.VehicleId, input.PersonId);
            await _rentalRepository.AddAsync(rental).ConfigureAwait(false);

            // 7. Output success
            var output = new RentVehicleOutput(
                rental.Id,
                rental.PersonId,
                rental.VehicleId,
                rental.StartDate,
                rental.Status.ToString());
            _outputPort.StandardHandle(output);
        }
    }
}
