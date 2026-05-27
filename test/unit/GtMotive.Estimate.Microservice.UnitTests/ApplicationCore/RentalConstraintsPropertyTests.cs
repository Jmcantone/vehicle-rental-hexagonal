using System;
using System.Threading.Tasks;
using FsCheck;
using FsCheck.Xunit;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.RentVehicle;
using GtMotive.Estimate.Microservice.Domain;
using GtMotive.Estimate.Microservice.Domain.Interfaces;
using Moq;

namespace GtMotive.Estimate.Microservice.UnitTests.ApplicationCore
{
    /// <summary>
    /// Property-based tests for rental constraints.
    /// </summary>
    public class RentalConstraintsPropertyTests
    {
        /// <summary>
        /// Property 8: For any person who has an active rental, attempting to rent
        /// any vehicle calls ConflictHandle.
        /// </summary>
        /// <returns>A property that holds for all generated inputs.</returns>
        [Property(MaxTest = 100)]
        public Property PersonWithActiveRentalCannotRentAgain()
        {
            var genPersonId = Gen.Elements("A", "B", "C", "D", "1", "2", "3", "4", "5")
                .ArrayOf()
                .Where(arr => arr is { Length: > 0 and <= 20 })
                .Select(arr => string.Join(string.Empty, arr));

            var arb = genPersonId.ToArbitrary();

            return Prop.ForAll(arb, personId =>
            {
                var vehicleId = Guid.NewGuid();

                var vehicleRepositoryMock = new Mock<IVehicleRepository>();
                var rentalRepositoryMock = new Mock<IRentalRepository>();
                var outputPortMock = new Mock<IRentVehicleOutputPort>();

                // Setup: vehicle exists
                var vehicle = new Vehicle(vehicleId, "Toyota", "Corolla", "ABC1234", DateTime.UtcNow.AddYears(-1));
                vehicleRepositoryMock
                    .Setup(r => r.GetByIdAsync(vehicleId))
                    .ReturnsAsync(vehicle);

                // Setup: vehicle is available (no active rental on vehicle)
                rentalRepositoryMock
                    .Setup(r => r.GetActiveByVehicleIdAsync(vehicleId))
                    .ReturnsAsync((Rental)null);

                // Setup: person already has an active rental
                var existingRental = new Rental(Guid.NewGuid(), personId);
                rentalRepositoryMock
                    .Setup(r => r.GetActiveByPersonIdAsync(personId))
                    .ReturnsAsync(existingRental);

                var useCase = new RentVehicleUseCase(
                    vehicleRepositoryMock.Object,
                    rentalRepositoryMock.Object,
                    outputPortMock.Object);

                var input = new RentVehicleInput(personId, vehicleId);
                useCase.Execute(input).GetAwaiter().GetResult();

                // Verify ConflictHandle was called
                outputPortMock.Verify(p => p.ConflictHandle(It.IsAny<string>()), Times.Once);

                // Verify StandardHandle was NOT called
                outputPortMock.Verify(p => p.StandardHandle(It.IsAny<RentVehicleOutput>()), Times.Never);

                // Verify no rental was persisted
                rentalRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Rental>()), Times.Never);
            });
        }

        /// <summary>
        /// Property 9: For any vehicle that has an active rental, attempting to rent
        /// that vehicle calls ConflictHandle regardless of which person requests it.
        /// </summary>
        /// <returns>A property that holds for all generated inputs.</returns>
        [Property(MaxTest = 100)]
        public Property VehicleWithActiveRentalCannotBeRented()
        {
            var genPersonId = Gen.Elements("A", "B", "C", "D", "1", "2", "3", "4", "5")
                .ArrayOf()
                .Where(arr => arr is { Length: > 0 and <= 20 })
                .Select(arr => string.Join(string.Empty, arr));

            var arb = genPersonId.ToArbitrary();

            return Prop.ForAll(arb, personId =>
            {
                var vehicleId = Guid.NewGuid();

                var vehicleRepositoryMock = new Mock<IVehicleRepository>();
                var rentalRepositoryMock = new Mock<IRentalRepository>();
                var outputPortMock = new Mock<IRentVehicleOutputPort>();

                // Setup: vehicle exists
                var vehicle = new Vehicle(vehicleId, "Toyota", "Corolla", "XYZ9876", DateTime.UtcNow.AddYears(-2));
                vehicleRepositoryMock
                    .Setup(r => r.GetByIdAsync(vehicleId))
                    .ReturnsAsync(vehicle);

                // Setup: vehicle already has an active rental (by another person)
                var activeRentalOnVehicle = new Rental(vehicleId, "OtherPerson99");
                rentalRepositoryMock
                    .Setup(r => r.GetActiveByVehicleIdAsync(vehicleId))
                    .ReturnsAsync(activeRentalOnVehicle);

                var useCase = new RentVehicleUseCase(
                    vehicleRepositoryMock.Object,
                    rentalRepositoryMock.Object,
                    outputPortMock.Object);

                var input = new RentVehicleInput(personId, vehicleId);
                useCase.Execute(input).GetAwaiter().GetResult();

                // Verify ConflictHandle was called
                outputPortMock.Verify(p => p.ConflictHandle(It.IsAny<string>()), Times.Once);

                // Verify StandardHandle was NOT called
                outputPortMock.Verify(p => p.StandardHandle(It.IsAny<RentVehicleOutput>()), Times.Never);

                // Verify no rental was persisted
                rentalRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Rental>()), Times.Never);
            });
        }

        /// <summary>
        /// Property 10: For any rental request where PersonId is empty/null OR VehicleId
        /// is Guid.Empty, BadRequestHandle is called.
        /// </summary>
        /// <returns>A property that holds for all generated inputs.</returns>
        [Property(MaxTest = 100)]
        public Property RentalInputValidationRejectsInvalidInputs()
        {
            // Generate inputs where at least one field is invalid:
            // Either PersonId is null/empty/whitespace OR VehicleId is Guid.Empty
            var invalidPersonIdGen = Gen.OneOf(
                Gen.Constant((string)null),
                Gen.Constant(string.Empty),
                Gen.Constant("   "),
                Gen.Constant("\t"));

            var validPersonIdGen = Gen.Elements("A", "B", "C", "D", "1", "2", "3", "4", "5")
                .ArrayOf()
                .Where(arr => arr is { Length: > 0 and <= 20 })
                .Select(arr => string.Join(string.Empty, arr));

            // Case 1: Invalid PersonId with valid VehicleId
            var case1 = from personId in invalidPersonIdGen
                        select (personId, vehicleId: Guid.NewGuid());

            // Case 2: Valid PersonId with empty VehicleId
            var case2 = from personId in validPersonIdGen
                        select (personId, vehicleId: Guid.Empty);

            // Case 3: Both invalid
            var case3 = from personId in invalidPersonIdGen
                        select (personId, vehicleId: Guid.Empty);

            var combinedGen = Gen.OneOf(case1, case2, case3);
            var arb = combinedGen.ToArbitrary();

            return Prop.ForAll(arb, tuple =>
            {
                var (personId, vehicleId) = tuple;

                var vehicleRepositoryMock = new Mock<IVehicleRepository>();
                var rentalRepositoryMock = new Mock<IRentalRepository>();
                var outputPortMock = new Mock<IRentVehicleOutputPort>();

                var useCase = new RentVehicleUseCase(
                    vehicleRepositoryMock.Object,
                    rentalRepositoryMock.Object,
                    outputPortMock.Object);

                var input = new RentVehicleInput(personId, vehicleId);
                useCase.Execute(input).GetAwaiter().GetResult();

                // Verify BadRequestHandle was called
                outputPortMock.Verify(p => p.BadRequestHandle(It.IsAny<string>()), Times.Once);

                // Verify StandardHandle was NOT called
                outputPortMock.Verify(p => p.StandardHandle(It.IsAny<RentVehicleOutput>()), Times.Never);

                // Verify no rental was persisted
                rentalRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Rental>()), Times.Never);
            });
        }
    }
}
