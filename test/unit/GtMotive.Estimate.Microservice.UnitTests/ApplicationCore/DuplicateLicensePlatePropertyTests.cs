using System;
using FsCheck;
using FsCheck.Xunit;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.CreateVehicle;
using GtMotive.Estimate.Microservice.Domain;
using GtMotive.Estimate.Microservice.Domain.Interfaces;
using Moq;

namespace GtMotive.Estimate.Microservice.UnitTests.ApplicationCore
{
    /// <summary>
    /// Property-based tests for duplicate license plate rejection.
    /// </summary>
    public class DuplicateLicensePlatePropertyTests
    {
        /// <summary>
        /// Property 4: For any vehicle already persisted, attempting to create another
        /// vehicle with the same license plate calls ConflictHandle.
        /// </summary>
        /// <returns>A property that holds for all generated inputs.</returns>
        [Property(MaxTest = 100)]
        public Property DuplicateLicensePlateCallsConflictHandle()
        {
            var genNonEmptyString = Gen.Elements("A", "B", "C", "X", "Y", "Z", "1", "2", "3")
                .ArrayOf()
                .Where(arr => arr is { Length: > 0 and <= 50 })
                .Select(arr => string.Join(string.Empty, arr));

            var arb = (from licensePlate in genNonEmptyString
                       from brand in genNonEmptyString
                       from model in genNonEmptyString
                       select (licensePlate, brand, model)).ToArbitrary();

            return Prop.ForAll(arb, tuple =>
            {
                var (licensePlate, brand, model) = tuple;

                var vehicleRepositoryMock = new Mock<IVehicleRepository>();
                var outputPortMock = new Mock<ICreateVehicleOutputPort>();

                // Simulate an existing vehicle with the same license plate
                var existingVehicle = new Vehicle(
                    Guid.NewGuid(),
                    "ExistingBrand",
                    "ExistingModel",
                    licensePlate,
                    DateTime.UtcNow.AddYears(-1));

                vehicleRepositoryMock
                    .Setup(r => r.GetByLicensePlateAsync(licensePlate))
                    .ReturnsAsync(existingVehicle);

                var useCase = new CreateVehicleUseCase(vehicleRepositoryMock.Object, outputPortMock.Object);

                // Attempt to create a new vehicle with the same license plate
                var input = new CreateVehicleInput(brand, model, licensePlate, DateTime.UtcNow.AddYears(-2));
                useCase.Execute(input).GetAwaiter().GetResult();

                // Verify ConflictHandle was called
                outputPortMock.Verify(p => p.ConflictHandle(It.IsAny<string>()), Times.Once);

                // Verify the vehicle was NOT persisted
                vehicleRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Vehicle>()), Times.Never);

                // Verify StandardHandle was NOT called
                outputPortMock.Verify(p => p.StandardHandle(It.IsAny<CreateVehicleOutput>()), Times.Never);
            });
        }
    }
}
