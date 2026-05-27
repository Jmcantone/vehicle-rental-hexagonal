using System;
using System.Threading.Tasks;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.CreateVehicle;
using GtMotive.Estimate.Microservice.Domain;
using GtMotive.Estimate.Microservice.Domain.Interfaces;
using Moq;
using Xunit;

namespace GtMotive.Estimate.Microservice.UnitTests.ApplicationCore
{
    public class CreateVehicleUseCaseTests
    {
        private readonly Mock<IVehicleRepository> _vehicleRepositoryMock;
        private readonly Mock<ICreateVehicleOutputPort> _outputPortMock;
        private readonly CreateVehicleUseCase _useCase;

        public CreateVehicleUseCaseTests()
        {
            _vehicleRepositoryMock = new Mock<IVehicleRepository>();
            _outputPortMock = new Mock<ICreateVehicleOutputPort>();
            _useCase = new CreateVehicleUseCase(_vehicleRepositoryMock.Object, _outputPortMock.Object);
        }

        [Fact]
        public async Task ExecuteWithValidInputCallsStandardHandle()
        {
            // Arrange
            var input = new CreateVehicleInput("Toyota", "Corolla", "ABC-1234", DateTime.UtcNow.AddYears(-2));
            _vehicleRepositoryMock
                .Setup(r => r.GetByLicensePlateAsync(input.LicensePlate))
                .ReturnsAsync((Vehicle)null);
            _vehicleRepositoryMock
                .Setup(r => r.AddAsync(It.IsAny<Vehicle>()))
                .Returns(Task.CompletedTask);

            // Act
            await _useCase.Execute(input);

            // Assert
            _outputPortMock.Verify(
                p => p.StandardHandle(It.Is<CreateVehicleOutput>(o => o.VehicleId != Guid.Empty)),
                Times.Once);
            _outputPortMock.Verify(p => p.BadRequestHandle(It.IsAny<string>()), Times.Never);
            _outputPortMock.Verify(p => p.ConflictHandle(It.IsAny<string>()), Times.Never);
            _vehicleRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Vehicle>()), Times.Once);
        }

        [Fact]
        public async Task ExecuteWithEmptyBrandCallsBadRequestHandle()
        {
            // Arrange
            var input = new CreateVehicleInput(string.Empty, "Corolla", "ABC-1234", DateTime.UtcNow.AddYears(-2));

            // Act
            await _useCase.Execute(input);

            // Assert
            _outputPortMock.Verify(p => p.BadRequestHandle(It.IsAny<string>()), Times.Once);
            _outputPortMock.Verify(p => p.StandardHandle(It.IsAny<CreateVehicleOutput>()), Times.Never);
            _vehicleRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Vehicle>()), Times.Never);
        }

        [Fact]
        public async Task ExecuteWithLicensePlateExceeding50CharsCallsBadRequestHandle()
        {
            // Arrange
            var longPlate = new string('X', 51);
            var input = new CreateVehicleInput("Toyota", "Corolla", longPlate, DateTime.UtcNow.AddYears(-2));

            // Act
            await _useCase.Execute(input);

            // Assert
            _outputPortMock.Verify(p => p.BadRequestHandle(It.IsAny<string>()), Times.Once);
            _outputPortMock.Verify(p => p.StandardHandle(It.IsAny<CreateVehicleOutput>()), Times.Never);
            _vehicleRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Vehicle>()), Times.Never);
        }

        [Fact]
        public async Task ExecuteWithFutureManufacturingDateCallsBadRequestHandle()
        {
            // Arrange
            var input = new CreateVehicleInput("Toyota", "Corolla", "ABC-1234", DateTime.UtcNow.AddDays(30));

            // Act
            await _useCase.Execute(input);

            // Assert
            _outputPortMock.Verify(p => p.BadRequestHandle(It.IsAny<string>()), Times.Once);
            _outputPortMock.Verify(p => p.StandardHandle(It.IsAny<CreateVehicleOutput>()), Times.Never);
            _vehicleRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Vehicle>()), Times.Never);
        }

        [Fact]
        public async Task ExecuteWithVehicleOlderThan5YearsCallsBadRequestHandle()
        {
            // Arrange
            var input = new CreateVehicleInput("Toyota", "Corolla", "ABC-1234", DateTime.UtcNow.AddYears(-6));

            // Act
            await _useCase.Execute(input);

            // Assert
            _outputPortMock.Verify(p => p.BadRequestHandle(It.IsAny<string>()), Times.Once);
            _outputPortMock.Verify(p => p.StandardHandle(It.IsAny<CreateVehicleOutput>()), Times.Never);
            _vehicleRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Vehicle>()), Times.Never);
        }

        [Fact]
        public async Task ExecuteWithDuplicateLicensePlateCallsConflictHandle()
        {
            // Arrange
            var input = new CreateVehicleInput("Toyota", "Corolla", "ABC-1234", DateTime.UtcNow.AddYears(-2));
            var existingVehicle = new Vehicle(Guid.NewGuid(), "Honda", "Civic", "ABC-1234", DateTime.UtcNow.AddYears(-1));
            _vehicleRepositoryMock
                .Setup(r => r.GetByLicensePlateAsync(input.LicensePlate))
                .ReturnsAsync(existingVehicle);

            // Act
            await _useCase.Execute(input);

            // Assert
            _outputPortMock.Verify(p => p.ConflictHandle(It.IsAny<string>()), Times.Once);
            _outputPortMock.Verify(p => p.StandardHandle(It.IsAny<CreateVehicleOutput>()), Times.Never);
            _vehicleRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Vehicle>()), Times.Never);
        }
    }
}
