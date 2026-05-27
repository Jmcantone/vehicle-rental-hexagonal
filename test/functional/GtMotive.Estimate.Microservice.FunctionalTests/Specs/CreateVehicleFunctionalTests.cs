using System;
using System.Threading.Tasks;
using FluentAssertions;
using GtMotive.Estimate.Microservice.Api.UseCases.Vehicles;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.CreateVehicle;
using GtMotive.Estimate.Microservice.Domain.Interfaces;
using GtMotive.Estimate.Microservice.FunctionalTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GtMotive.Estimate.Microservice.FunctionalTests.Specs
{
    /// <summary>
    /// Functional tests for the Create Vehicle use case flow.
    /// Resolves use cases through DI container with real in-memory repositories.
    /// </summary>
    [Collection(TestCollections.Functional)]
    public sealed class CreateVehicleFunctionalTests : FunctionalTestBase
    {
        public CreateVehicleFunctionalTests(CompositionRootTestFixture fixture)
            : base(fixture)
        {
        }

        [Fact]
        public async Task CreateVehicle_WithValidInput_PersistsAndIsRetrievable()
        {
            // Arrange
            var brand = "Toyota";
            var model = "Corolla";
            var licensePlate = $"CV-{Guid.NewGuid():N}"[..10];
            var manufacturingDate = DateTime.UtcNow.AddYears(-1);
            var input = new CreateVehicleInput(brand, model, licensePlate, manufacturingDate);

            Guid vehicleId = Guid.Empty;

            // Act: Execute the use case through DI container
            await Fixture.UsingScope(async scope =>
            {
                var useCase = scope.ServiceProvider.GetRequiredService<IUseCase<CreateVehicleInput>>();
                var presenter = scope.ServiceProvider.GetRequiredService<CreateVehiclePresenter>();

                await useCase.Execute(input);

                // Assert: Verify the output port received StandardHandle with a valid VehicleId
                presenter.ActionResult.Should().BeOfType<CreatedResult>();
                var createdResult = (CreatedResult)presenter.ActionResult;
                createdResult.Value.Should().NotBeNull();

                var vehicleIdProperty = createdResult.Value!.GetType().GetProperty("VehicleId");
                vehicleIdProperty.Should().NotBeNull();
                vehicleId = (Guid)vehicleIdProperty!.GetValue(createdResult.Value)!;
                vehicleId.Should().NotBe(Guid.Empty, "a valid VehicleId should be generated");
            });

            // Assert: Verify the vehicle is retrievable from IVehicleRepository
            await Fixture.UsingRepository<IVehicleRepository>(async vehicleRepository =>
            {
                var persistedVehicle = await vehicleRepository.GetByIdAsync(vehicleId);

                persistedVehicle.Should().NotBeNull("the vehicle should be persisted in the repository");
                persistedVehicle!.Id.Should().Be(vehicleId);
                persistedVehicle.Brand.Should().Be(brand);
                persistedVehicle.Model.Should().Be(model);
                persistedVehicle.LicensePlate.Should().Be(licensePlate);
                persistedVehicle.ManufacturingDate.Should().Be(manufacturingDate);
            });
        }

        [Fact]
        public async Task CreateVehicle_WithValidInput_AllFieldsMatchInput()
        {
            // Arrange
            var brand = "Honda";
            var model = "Civic";
            var licensePlate = $"CV-{Guid.NewGuid():N}"[..10];
            var manufacturingDate = DateTime.UtcNow.AddMonths(-6);
            var input = new CreateVehicleInput(brand, model, licensePlate, manufacturingDate);

            Guid vehicleId = Guid.Empty;

            // Act: Execute the use case
            await Fixture.UsingScope(async scope =>
            {
                var useCase = scope.ServiceProvider.GetRequiredService<IUseCase<CreateVehicleInput>>();
                var presenter = scope.ServiceProvider.GetRequiredService<CreateVehiclePresenter>();

                await useCase.Execute(input);

                presenter.ActionResult.Should().BeOfType<CreatedResult>();
                var createdResult = (CreatedResult)presenter.ActionResult;
                var vehicleIdProperty = createdResult.Value!.GetType().GetProperty("VehicleId");
                vehicleId = (Guid)vehicleIdProperty!.GetValue(createdResult.Value)!;
            });

            // Assert: Verify all fields match via repository retrieval
            await Fixture.UsingRepository<IVehicleRepository>(async vehicleRepository =>
            {
                var vehicle = await vehicleRepository.GetByIdAsync(vehicleId);

                vehicle.Should().NotBeNull();
                vehicle!.Brand.Should().Be(brand);
                vehicle.Model.Should().Be(model);
                vehicle.LicensePlate.Should().Be(licensePlate);
                vehicle.ManufacturingDate.Should().Be(manufacturingDate);
                vehicle.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
            });
        }
    }
}
