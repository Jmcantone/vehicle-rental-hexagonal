using System;
using System.Threading.Tasks;
using FluentAssertions;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.ReturnVehicle;
using GtMotive.Estimate.Microservice.Domain;
using GtMotive.Estimate.Microservice.Domain.Interfaces;
using Moq;
using Xunit;

namespace GtMotive.Estimate.Microservice.UnitTests.ApplicationCore
{
    /// <summary>
    /// Unit tests for <see cref="ReturnVehicleUseCase"/>.
    /// </summary>
    public class ReturnVehicleUseCaseTests
    {
        private readonly Mock<IRentalRepository> _rentalRepositoryMock;
        private readonly Mock<IReturnVehicleOutputPort> _outputPortMock;
        private readonly ReturnVehicleUseCase _useCase;

        /// <summary>
        /// Initializes a new instance of the <see cref="ReturnVehicleUseCaseTests"/> class.
        /// </summary>
        public ReturnVehicleUseCaseTests()
        {
            _rentalRepositoryMock = new Mock<IRentalRepository>();
            _outputPortMock = new Mock<IReturnVehicleOutputPort>();
            _useCase = new ReturnVehicleUseCase(_rentalRepositoryMock.Object, _outputPortMock.Object);
        }

        /// <summary>
        /// Tests that a valid active rental is successfully returned and StandardHandle is called.
        /// </summary>
        [Fact]
        public async Task ExecuteWithValidActiveRentalCallsStandardHandle()
        {
            // Arrange
            var vehicleId = Guid.NewGuid();
            var rental = new Rental(vehicleId, "person-123");
            var rentalId = rental.Id;

            _rentalRepositoryMock
                .Setup(r => r.GetByIdAsync(rentalId))
                .ReturnsAsync(rental);

            _rentalRepositoryMock
                .Setup(r => r.UpdateAsync(It.IsAny<Rental>()))
                .Returns(Task.CompletedTask);

            var input = new ReturnVehicleInput(rentalId);

            // Act
            await _useCase.Execute(input);

            // Assert
            rental.Status.Should().Be(RentalStatus.Returned);
            _rentalRepositoryMock.Verify(r => r.UpdateAsync(rental), Times.Once);
            _outputPortMock.Verify(
                o => o.StandardHandle(It.Is<ReturnVehicleOutput>(output =>
                    output.Id == rentalId &&
                    output.PersonId == "person-123" &&
                    output.VehicleId == vehicleId &&
                    output.Status == "Returned")),
                Times.Once);
        }

        /// <summary>
        /// Tests that an empty RentalId triggers BadRequestHandle.
        /// </summary>
        [Fact]
        public async Task ExecuteWithEmptyRentalIdCallsBadRequestHandle()
        {
            // Arrange
            var input = new ReturnVehicleInput(Guid.Empty);

            // Act
            await _useCase.Execute(input);

            // Assert
            _outputPortMock.Verify(
                o => o.BadRequestHandle(It.IsAny<string>()),
                Times.Once);
            _rentalRepositoryMock.Verify(
                r => r.GetByIdAsync(It.IsAny<Guid>()),
                Times.Never);
        }

        /// <summary>
        /// Tests that a non-existent rental triggers NotFoundHandle.
        /// </summary>
        [Fact]
        public async Task ExecuteWhenRentalNotFoundCallsNotFoundHandle()
        {
            // Arrange
            var rentalId = Guid.NewGuid();
            _rentalRepositoryMock
                .Setup(r => r.GetByIdAsync(rentalId))
                .ReturnsAsync((Rental)null);

            var input = new ReturnVehicleInput(rentalId);

            // Act
            await _useCase.Execute(input);

            // Assert
            _outputPortMock.Verify(
                o => o.NotFoundHandle(It.IsAny<string>()),
                Times.Once);
            _outputPortMock.Verify(
                o => o.StandardHandle(It.IsAny<ReturnVehicleOutput>()),
                Times.Never);
        }

        /// <summary>
        /// Tests that an already-returned rental triggers BadRequestHandle.
        /// </summary>
        [Fact]
        public async Task ExecuteWhenRentalAlreadyReturnedCallsBadRequestHandle()
        {
            // Arrange
            var vehicleId = Guid.NewGuid();
            var rental = new Rental(vehicleId, "person-456");
            rental.MarkAsReturned();

            var rentalId = rental.Id;
            _rentalRepositoryMock
                .Setup(r => r.GetByIdAsync(rentalId))
                .ReturnsAsync(rental);

            var input = new ReturnVehicleInput(rentalId);

            // Act
            await _useCase.Execute(input);

            // Assert
            _outputPortMock.Verify(
                o => o.BadRequestHandle(It.IsAny<string>()),
                Times.Once);
            _outputPortMock.Verify(
                o => o.StandardHandle(It.IsAny<ReturnVehicleOutput>()),
                Times.Never);
            _rentalRepositoryMock.Verify(
                r => r.UpdateAsync(It.IsAny<Rental>()),
                Times.Never);
        }
    }
}
