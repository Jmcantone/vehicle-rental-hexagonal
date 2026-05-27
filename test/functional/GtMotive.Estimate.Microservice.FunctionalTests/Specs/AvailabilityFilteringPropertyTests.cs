using System;
using System.Collections.Generic;
using System.Linq;
using FsCheck;
using FsCheck.Xunit;
using GtMotive.Estimate.Microservice.Api;
using GtMotive.Estimate.Microservice.Api.UseCases.Rentals;
using GtMotive.Estimate.Microservice.Api.UseCases.Vehicles;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.CreateVehicle;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.ListAvailableVehicles;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.RentVehicle;
using GtMotive.Estimate.Microservice.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GtMotive.Estimate.Microservice.FunctionalTests.Specs
{
    /// <summary>
    /// Property-based tests for availability filtering.
    /// </summary>
    public class AvailabilityFilteringPropertyTests
    {
        /// <summary>
        /// Property 7: For any fleet state containing a mix of vehicles with and without active rentals,
        /// the list of available vehicles SHALL contain exactly those vehicles that do not have an active rental.
        /// </summary>
        /// <returns>A property that holds for all generated fleet states.</returns>
        [Property(MaxTest = 100)]
        public Property AvailableVehiclesListExcludesRentedVehicles()
        {
            // Generate a vehicle count between 1 and 5
            var vehicleCountGen = Gen.Choose(1, 5);

            // Generate a boolean array indicating which vehicles to rent
            var arbGen = vehicleCountGen.SelectMany(count =>
                Gen.ArrayOf(count, Arb.Generate<bool>())
                    .Select(rentFlags => (count, rentFlags)));

            var arb = arbGen.ToArbitrary();

            return Prop.ForAll(arb, tuple =>
            {
                var (vehicleCount, rentFlags) = tuple;

                // Build a fresh DI container for each iteration to avoid state leakage
                using var serviceProvider = BuildServiceProvider();
                using var scope = serviceProvider.CreateScope();

                var createVehicleUseCase = scope.ServiceProvider.GetRequiredService<IUseCase<CreateVehicleInput>>();
                var createVehiclePresenter = scope.ServiceProvider.GetRequiredService<CreateVehiclePresenter>();

                var rentVehicleUseCase = scope.ServiceProvider.GetRequiredService<IUseCase<RentVehicleInput>>();
                var rentVehiclePresenter = scope.ServiceProvider.GetRequiredService<RentVehiclePresenter>();

                var listUseCase = scope.ServiceProvider.GetRequiredService<IUseCase<ListAvailableVehiclesInput>>();
                var listPresenter = scope.ServiceProvider.GetRequiredService<ListAvailableVehiclesPresenter>();

                // Step 1: Create N vehicles with unique license plates
                var createdVehicleIds = new List<Guid>();
                for (int i = 0; i < vehicleCount; i++)
                {
                    var licensePlate = $"PBT-{Guid.NewGuid():N}"[..12];
                    var input = new CreateVehicleInput(
                        "Brand" + i,
                        "Model" + i,
                        licensePlate,
                        DateTime.UtcNow.AddYears(-1));

                    createVehicleUseCase.Execute(input).GetAwaiter().GetResult();

                    var createdResult = (CreatedResult)createVehiclePresenter.ActionResult;
                    var vehicleIdProperty = createdResult.Value!.GetType().GetProperty("VehicleId");
                    var vehicleId = (Guid)vehicleIdProperty!.GetValue(createdResult.Value)!;
                    createdVehicleIds.Add(vehicleId);
                }

                // Step 2: Rent some vehicles based on the generated boolean flags
                var rentedVehicleIds = new HashSet<Guid>();
                for (int i = 0; i < vehicleCount; i++)
                {
                    if (rentFlags[i])
                    {
                        var personId = $"Person-{Guid.NewGuid():N}"[..16];
                        var rentInput = new RentVehicleInput(personId, createdVehicleIds[i]);

                        rentVehicleUseCase.Execute(rentInput).GetAwaiter().GetResult();

                        // Verify rental was successful
                        if (rentVehiclePresenter.ActionResult is CreatedResult)
                        {
                            rentedVehicleIds.Add(createdVehicleIds[i]);
                        }
                    }
                }

                // Step 3: Call ListAvailableVehiclesUseCase
                listUseCase.Execute(new ListAvailableVehiclesInput()).GetAwaiter().GetResult();

                var okResult = (OkObjectResult)listPresenter.ActionResult;
                var availableVehicles = (List<VehicleResponse>)okResult.Value!;

                // Step 4: Verify the result contains exactly the vehicles that were NOT rented
                var availableIds = new HashSet<Guid>(availableVehicles.Select(v => v.Id));
                var expectedAvailableIds = new HashSet<Guid>(
                    createdVehicleIds.Where(id => !rentedVehicleIds.Contains(id)));

                // All expected available vehicles must be in the result
                var allExpectedPresent = expectedAvailableIds.All(id => availableIds.Contains(id));

                // No rented vehicle should appear in the available list
                var noRentedPresent = !rentedVehicleIds.Any(id => availableIds.Contains(id));

                return allExpectedPresent && noRentedPresent;
            });
        }

        private static ServiceProvider BuildServiceProvider()
        {
            var configuration = new ConfigurationBuilder()
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
                .Build();

            var services = new ServiceCollection();
            services.AddSingleton<IConfiguration>(configuration);
            services.AddApiDependencies();
            services.AddLogging();
            services.AddBaseInfrastructure(true);

            return services.BuildServiceProvider();
        }
    }
}
