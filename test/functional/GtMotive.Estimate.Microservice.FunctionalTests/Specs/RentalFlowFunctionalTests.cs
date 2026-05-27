using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using GtMotive.Estimate.Microservice.Api.UseCases.Rentals;
using GtMotive.Estimate.Microservice.Api.UseCases.Vehicles;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.CreateVehicle;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.ListAvailableVehicles;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.RentVehicle;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.ReturnVehicle;
using GtMotive.Estimate.Microservice.FunctionalTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GtMotive.Estimate.Microservice.FunctionalTests.Specs
{
    /// <summary>
    /// Functional tests for the full rental flow: create vehicle, rent, verify not available, return, verify available.
    /// </summary>
    [Collection(TestCollections.Functional)]
    public sealed class RentalFlowFunctionalTests : FunctionalTestBase
    {
        public RentalFlowFunctionalTests(CompositionRootTestFixture fixture)
            : base(fixture)
        {
        }

        [Fact]
        public async Task FullRentReturnCycle_ShouldManageVehicleAvailabilityCorrectly()
        {
            // Step 1: Create a vehicle via CreateVehicleUseCase
            Guid vehicleId = Guid.Empty;

            await Fixture.UsingScope(async scope =>
            {
                var useCase = scope.ServiceProvider.GetRequiredService<IUseCase<CreateVehicleInput>>();
                var presenter = scope.ServiceProvider.GetRequiredService<CreateVehiclePresenter>();

                var input = new CreateVehicleInput(
                    "Toyota",
                    "Corolla",
                    $"RF-{Guid.NewGuid():N}"[..10],
                    DateTime.UtcNow.AddYears(-1));

                await useCase.Execute(input);

                presenter.ActionResult.Should().BeOfType<CreatedResult>();
                var createdResult = (CreatedResult)presenter.ActionResult;
                createdResult.Value.Should().NotBeNull();

                var vehicleIdProperty = createdResult.Value!.GetType().GetProperty("VehicleId");
                vehicleIdProperty.Should().NotBeNull();
                vehicleId = (Guid)vehicleIdProperty!.GetValue(createdResult.Value)!;
                vehicleId.Should().NotBeEmpty();
            });

            // Step 2: Verify vehicle appears in available list
            await Fixture.UsingScope(async scope =>
            {
                var useCase = scope.ServiceProvider.GetRequiredService<IUseCase<ListAvailableVehiclesInput>>();
                var presenter = scope.ServiceProvider.GetRequiredService<ListAvailableVehiclesPresenter>();

                await useCase.Execute(new ListAvailableVehiclesInput());

                presenter.ActionResult.Should().BeOfType<OkObjectResult>();
                var okResult = (OkObjectResult)presenter.ActionResult;
                var vehicles = okResult.Value as List<VehicleResponse>;
                vehicles.Should().NotBeNull();
                vehicles!.Should().Contain(v => v.Id == vehicleId);
            });

            // Step 3: Rent the vehicle
            Guid rentalId = Guid.Empty;

            await Fixture.UsingScope(async scope =>
            {
                var useCase = scope.ServiceProvider.GetRequiredService<IUseCase<RentVehicleInput>>();
                var presenter = scope.ServiceProvider.GetRequiredService<RentVehiclePresenter>();

                var input = new RentVehicleInput("DNI-12345678", vehicleId);

                await useCase.Execute(input);

                presenter.ActionResult.Should().BeOfType<CreatedResult>();
                var createdResult = (CreatedResult)presenter.ActionResult;
                var rentalResponse = createdResult.Value as RentalResponse;
                rentalResponse.Should().NotBeNull();
                rentalResponse!.VehicleId.Should().Be(vehicleId);
                rentalResponse.PersonId.Should().Be("DNI-12345678");
                rentalResponse.Status.Should().Be("Active");
                rentalId = rentalResponse.Id;
                rentalId.Should().NotBeEmpty();
            });

            // Step 4: Verify vehicle does NOT appear in available list
            await Fixture.UsingScope(async scope =>
            {
                var useCase = scope.ServiceProvider.GetRequiredService<IUseCase<ListAvailableVehiclesInput>>();
                var presenter = scope.ServiceProvider.GetRequiredService<ListAvailableVehiclesPresenter>();

                await useCase.Execute(new ListAvailableVehiclesInput());

                presenter.ActionResult.Should().BeOfType<OkObjectResult>();
                var okResult = (OkObjectResult)presenter.ActionResult;
                var vehicles = okResult.Value as List<VehicleResponse>;
                vehicles.Should().NotBeNull();
                vehicles!.Should().NotContain(v => v.Id == vehicleId);
            });

            // Step 5: Return the vehicle
            await Fixture.UsingScope(async scope =>
            {
                var useCase = scope.ServiceProvider.GetRequiredService<IUseCase<ReturnVehicleInput>>();
                var presenter = scope.ServiceProvider.GetRequiredService<ReturnVehiclePresenter>();

                var input = new ReturnVehicleInput(rentalId);

                await useCase.Execute(input);

                presenter.ActionResult.Should().BeOfType<OkObjectResult>();
                var okResult = (OkObjectResult)presenter.ActionResult;
                var rentalResponse = okResult.Value as RentalResponse;
                rentalResponse.Should().NotBeNull();
                rentalResponse!.Id.Should().Be(rentalId);
                rentalResponse.Status.Should().Be("Returned");
            });

            // Step 6: Verify vehicle appears in available list again
            await Fixture.UsingScope(async scope =>
            {
                var useCase = scope.ServiceProvider.GetRequiredService<IUseCase<ListAvailableVehiclesInput>>();
                var presenter = scope.ServiceProvider.GetRequiredService<ListAvailableVehiclesPresenter>();

                await useCase.Execute(new ListAvailableVehiclesInput());

                presenter.ActionResult.Should().BeOfType<OkObjectResult>();
                var okResult = (OkObjectResult)presenter.ActionResult;
                var vehicles = okResult.Value as List<VehicleResponse>;
                vehicles.Should().NotBeNull();
                vehicles!.Should().Contain(v => v.Id == vehicleId);
            });
        }
    }
}
