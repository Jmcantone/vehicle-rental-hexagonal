using System;
using System.Threading.Tasks;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.RentVehicle;
using GtMotive.Estimate.Microservice.Domain;
using GtMotive.Estimate.Microservice.Domain.Interfaces;
using Moq;
using Xunit;

namespace GtMotive.Estimate.Microservice.UnitTests.ApplicationCore
{
    /// <summary>
    /// Unit tests for <see cref="RentVehicleUseCase"/>.
    /// </summary>
    public class RentVehicleUseCaseTests
    {
        private readonly Mock<IVehicleRepository> _vehicleRepositoryMock;
        private readonly Mock<IRentalRepository> _rentalRepositoryMock;
        private readonly Mock<IRentVehicleOutputPort> _outputPortMock;
        private readonly RentVehicleUseCase _useCase;

        /// <summary>
        /// Initializes a new instance of the <see cref="RentVehicleUseCaseTests"/> class.
        /// </summary>
        public RentVehicleUseCaseTests()
        {
            _vehicleRepositoryMock = new Mock<IVehicleRepository>();
            _rentalRepositoryMock = new Mock<IRentalRepository>();
            _outputPortMock = new Mock<IRentVehicleOutputPort>();
            _useCase = new RentVehicleUseCase(
                _vehicleRepositoryMock.Object,
                _rentalRepositoryMock.Object,
                _outputPortMock.Object);
        }

        /// <summary>
        /// Tests that a valid rental input results in StandardHandle being called.
        /// </summary>
        [Fact]
        public async Task ExecuteWithValidInputCallsStandardHandle()
        {
            // Arrange
            var vehicleId = Guid.NewGuid();
            var personId = "12345678A";
            var vehicle = new Vehicle(vehicleId, "Toyota", "Corolla", "ABC1234", DateTime.UtcNow.AddYears(-1));
            var input = new RentVehicleInput(personId, vehicleId);

            _vehicleRepositoryMock
                .Setup(r => r.GetByIdAsync(vehicleId))
                .ReturnsAsync(vehicle);

            _rentalRepositoryMock
                .Setup(r => r.GetActiveByVehicleIdAsync(vehicleId))
                .ReturnsAsync((Rental)null);

            _rentalRepositoryMock
                .Setup(r => r.GetActiveByPersonIdAsync(personId))
                .ReturnsAsync((Rental)null);

            // Act
            await _useCase.Execute(input);

            // Assert
            _outputPortMock.Verify(
                p => p.StandardHandle(It.Is<RentVehicleOutput>(o =>
                    o.PersonId == personId &&
                    o.VehicleId == vehicleId &&
                    o.Status == RentalStatus.Active.ToString())),
                Times.Once);

            _rentalRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Rental>()), Times.Once);
        }

        /// <summary>
        /// Tests that when the vehicle is not found, NotFoundHandle is called.
        /// </summary>
        [Fact]
        public async Task ExecuteWithVehicleNotFoundCallsNotFoundHandle()
        {
            // Arrange
            var vehicleId = Guid.NewGuid();
            var input = new RentVehicleInput("12345678A", vehicleId);

            _vehicleRepositoryMock
                .Setup(r => r.GetByIdAsync(vehicleId))
                .ReturnsAsync((Vehicle)null);

            // Act
            await _useCase.Execute(input);

            // Assert
            _outputPortMock.Verify(
                p => p.NotFoundHandle(It.IsAny<string>()),
                Times.Once);

            _outputPortMock.Verify(
                p => p.StandardHandle(It.IsAny<RentVehicleOutput>()),
                Times.Never);
        }

        /// <summary>
        /// Tests that when the person already has an active rental, ConflictHandle is called.
        /// </summary>
        [Fact]
        public async Task ExecuteWithPersonAlreadyHasActiveRentalCallsConflictHandle()
        {
            // Arrange
            var vehicleId = Guid.NewGuid();
            var personId = "12345678A";
            var vehicle = new Vehicle(vehicleId, "Toyota", "Corolla", "ABC1234", DateTime.UtcNow.AddYears(-1));
            var existingRental = new Rental(Guid.NewGuid(), personId);
            var input = new RentVehicleInput(personId, vehicleId);

            _vehicleRepositoryMock
                .Setup(r => r.GetByIdAsync(vehicleId))
                .ReturnsAsync(vehicle);

            _rentalRepositoryMock
                .Setup(r => r.GetActiveByVehicleIdAsync(vehicleId))
                .ReturnsAsync((Rental)null);

            _rentalRepositoryMock
                .Setup(r => r.GetActiveByPersonIdAsync(personId))
                .ReturnsAsync(existingRental);

            // Act
            await _useCase.Execute(input);

            // Assert
            _outputPortMock.Verify(
                p => p.ConflictHandle(It.Is<string>(msg => msg.Contains("person", StringComparison.OrdinalIgnoreCase))),
                Times.Once);

            _outputPortMock.Verify(
                p => p.StandardHandle(It.IsAny<RentVehicleOutput>()),
                Times.Never);
        }

        /// <summary>
        /// Tests that when the vehicle already has an active rental, ConflictHandle is called.
        /// </summary>
        [Fact]
        public async Task ExecuteWithVehicleNotAvailableCallsConflictHandle()
        {
            // Arrange
            var vehicleId = Guid.NewGuid();
            var personId = "12345678A";
            var vehicle = new Vehicle(vehicleId, "Toyota", "Corolla", "ABC1234", DateTime.UtcNow.AddYears(-1));
            var activeRentalOnVehicle = new Rental(vehicleId, "OtherPerson99");
            var input = new RentVehicleInput(personId, vehicleId);

            _vehicleRepositoryMock
                .Setup(r => r.GetByIdAsync(vehicleId))
                .ReturnsAsync(vehicle);

            _rentalRepositoryMock
                .Setup(r => r.GetActiveByVehicleIdAsync(vehicleId))
                .ReturnsAsync(activeRentalOnVehicle);

            // Act
            await _useCase.Execute(input);

            // Assert
            _outputPortMock.Verify(
                p => p.ConflictHandle(It.Is<string>(msg => msg.Contains("vehicle", StringComparison.OrdinalIgnoreCase))),
                Times.Once);

            _outputPortMock.Verify(
                p => p.StandardHandle(It.IsAny<RentVehicleOutput>()),
                Times.Never);
        }

        /// <summary>
        /// Tests that an empty PersonId results in BadRequestHandle being called.
        /// </summary>
        [Fact]
        public async Task ExecuteWithEmptyPersonIdCallsBadRequestHandle()
        {
            // Arrange
            var vehicleId = Guid.NewGuid();
            var input = new RentVehicleInput(string.Empty, vehicleId);

            // Act
            await _useCase.Execute(input);

            // Assert
            _outputPortMock.Verify(
                p => p.BadRequestHandle(It.Is<string>(msg => msg.Contains("PersonId", StringComparison.OrdinalIgnoreCase))),
                Times.Once);

            _outputPortMock.Verify(
                p => p.StandardHandle(It.IsAny<RentVehicleOutput>()),
                Times.Never);
        }

        /// <summary>
        /// Tests that an empty VehicleId (Guid.Empty) results in BadRequestHandle being called.
        /// </summary>
        [Fact]
        public async Task ExecuteWithEmptyVehicleIdCallsBadRequestHandle()
        {
            // Arrange
            var input = new RentVehicleInput("12345678A", Guid.Empty);

            // Act
            await _useCase.Execute(input);

            // Assert
            _outputPortMock.Verify(
                p => p.BadRequestHandle(It.Is<string>(msg => msg.Contains("VehicleId", StringComparison.OrdinalIgnoreCase))),
                Times.Once);

            _outputPortMock.Verify(
                p => p.StandardHandle(It.IsAny<RentVehicleOutput>()),
                Times.Never);
        }
    }
}
