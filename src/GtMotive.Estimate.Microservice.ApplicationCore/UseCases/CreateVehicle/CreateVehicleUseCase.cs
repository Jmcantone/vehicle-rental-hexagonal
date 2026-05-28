using System;
using System.Threading.Tasks;
using GtMotive.Estimate.Microservice.Domain;
using GtMotive.Estimate.Microservice.Domain.Interfaces;

namespace GtMotive.Estimate.Microservice.ApplicationCore.UseCases.CreateVehicle
{
    /// <summary>
    /// Use case for creating a new vehicle in the fleet.
    /// </summary>
    public class CreateVehicleUseCase : IUseCase<CreateVehicleInput>
    {
        private const int MaxFieldLength = 50;

        private readonly IVehicleRepository _vehicleRepository;
        private readonly ICreateVehicleOutputPort _outputPort;

        /// <summary>
        /// Initializes a new instance of the <see cref="CreateVehicleUseCase"/> class.
        /// </summary>
        /// <param name="vehicleRepository">The vehicle repository.</param>
        /// <param name="outputPort">The output port for communicating results.</param>
        public CreateVehicleUseCase(IVehicleRepository vehicleRepository, ICreateVehicleOutputPort outputPort)
        {
            _vehicleRepository = vehicleRepository ?? throw new ArgumentNullException(nameof(vehicleRepository));
            _outputPort = outputPort ?? throw new ArgumentNullException(nameof(outputPort));
        }

        /// <summary>
        /// Executes the Create Vehicle use case.
        /// </summary>
        /// <param name="input">The input data for creating a vehicle.</param>
        /// <returns>A <see cref="Task"/> representing the operation.</returns>
        public async Task Execute(CreateVehicleInput input)
        {
            if (input == null)
            {
                _outputPort.BadRequestHandle("Input cannot be null.");
                return;
            }

            // 1. Check required fields
            if (string.IsNullOrWhiteSpace(input.Brand) ||
                string.IsNullOrWhiteSpace(input.Model) ||
                string.IsNullOrWhiteSpace(input.LicensePlate))
            {
                _outputPort.BadRequestHandle("Brand, Model, and LicensePlate are required fields.");
                return;
            }

            // 2. Check max length for text fields
            if (input.Brand.Length > MaxFieldLength ||
                input.Model.Length > MaxFieldLength ||
                input.LicensePlate.Length > MaxFieldLength)
            {
                _outputPort.BadRequestHandle("Brand, Model, and LicensePlate must not exceed 50 characters.");
                return;
            }

            // 3. Check ManufacturingDate is not in the future
            if (input.ManufacturingDate.Date > DateTime.UtcNow.Date)
            {
                _outputPort.BadRequestHandle("ManufacturingDate cannot be a future date.");
                return;
            }

            // 4. Check vehicle age via VehicleAgeValidator
            if (!VehicleAgeValidator.IsWithinMaxAge(input.ManufacturingDate, DateTime.UtcNow.Date))
            {
                _outputPort.BadRequestHandle("The vehicle exceeds the maximum allowed age of 5 years.");
                return;
            }

            // 5. Check duplicate license plate
            var existingVehicle = await _vehicleRepository.GetByLicensePlateAsync(input.LicensePlate).ConfigureAwait(false);
            if (existingVehicle != null)
            {
                _outputPort.ConflictHandle("A vehicle with the same license plate already exists.");
                return;
            }

            // 6. Create and persist the vehicle
            var vehicleId = Guid.NewGuid();
            var vehicle = new Vehicle(vehicleId, input.Brand, input.Model, input.LicensePlate, input.ManufacturingDate);
            await _vehicleRepository.AddAsync(vehicle).ConfigureAwait(false);

            // 7. Output success
            var output = new CreateVehicleOutput(vehicleId);
            _outputPort.StandardHandle(output);
        }
    }
}
