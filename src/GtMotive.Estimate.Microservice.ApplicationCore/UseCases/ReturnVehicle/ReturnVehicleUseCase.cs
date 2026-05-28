using System;
using System.Threading.Tasks;
using GtMotive.Estimate.Microservice.Domain;
using GtMotive.Estimate.Microservice.Domain.Interfaces;

namespace GtMotive.Estimate.Microservice.ApplicationCore.UseCases.ReturnVehicle
{
    /// <summary>
    /// Use case for returning a rented vehicle.
    /// </summary>
    public class ReturnVehicleUseCase : IUseCase<ReturnVehicleInput>
    {
        private readonly IRentalRepository _rentalRepository;
        private readonly IReturnVehicleOutputPort _outputPort;

        /// <summary>
        /// Initializes a new instance of the <see cref="ReturnVehicleUseCase"/> class.
        /// </summary>
        /// <param name="rentalRepository">The rental repository.</param>
        /// <param name="outputPort">The output port for communicating results.</param>
        public ReturnVehicleUseCase(IRentalRepository rentalRepository, IReturnVehicleOutputPort outputPort)
        {
            _rentalRepository = rentalRepository ?? throw new ArgumentNullException(nameof(rentalRepository));
            _outputPort = outputPort ?? throw new ArgumentNullException(nameof(outputPort));
        }

        /// <summary>
        /// Executes the Return Vehicle use case.
        /// </summary>
        /// <param name="input">The input data for returning a vehicle.</param>
        /// <returns>A <see cref="Task"/> representing the operation.</returns>
        public async Task Execute(ReturnVehicleInput input)
        {
            if (input == null)
            {
                _outputPort.BadRequestHandle("Input cannot be null.");
                return;
            }

            // 1. Validate RentalId is not empty Guid
            if (input.RentalId == Guid.Empty)
            {
                _outputPort.BadRequestHandle("RentalId must be a valid non-empty identifier.");
                return;
            }

            // 2. Get rental via GetByIdAsync - call NotFoundHandle if null
            var rental = await _rentalRepository.GetByIdAsync(input.RentalId).ConfigureAwait(false);
            if (rental == null)
            {
                _outputPort.NotFoundHandle("The rental was not found.");
                return;
            }

            // 3. Check rental status - if already Returned, call BadRequestHandle
            if (rental.Status == RentalStatus.Returned)
            {
                _outputPort.BadRequestHandle("The rental has already been returned.");
                return;
            }

            // 4. Call rental.MarkAsReturned()
            rental.MarkAsReturned();

            // 5. Persist via UpdateAsync
            await _rentalRepository.UpdateAsync(rental).ConfigureAwait(false);

            // 6. Call StandardHandle with ReturnVehicleOutput
            var output = new ReturnVehicleOutput(
                rental.Id,
                rental.PersonId,
                rental.VehicleId,
                rental.StartDate,
                rental.Status.ToString());
            _outputPort.StandardHandle(output);
        }
    }
}
