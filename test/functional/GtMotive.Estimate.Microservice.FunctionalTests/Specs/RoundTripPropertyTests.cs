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
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.ReturnVehicle;
using GtMotive.Estimate.Microservice.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GtMotive.Estimate.Microservice.FunctionalTests.Specs
{
    /// <summary>
    /// Property-based tests for round-trip operations using DI-resolved use cases.
    /// Each iteration builds a fresh DI container to avoid singleton state leakage.
    /// </summary>
    public class RoundTripPropertyTests
    {
        /// <summary>
        /// Property 1: For any valid vehicle data (non-empty brand/model/plate at most 50 chars,
        /// manufacturing date within 5 years and not future), creation succeeds and
        /// vehicle is retrievable.
        /// </summary>
        /// <returns>A property that holds for all generated inputs.</returns>
        [Property(MaxTest = 100)]
        public Property ValidVehicleCreationSucceeds()
        {
            var chars = new[] { "a", "b", "c", "d", "e", "f", "g", "h", "i", "j", "k", "l", "m", "n", "o", "p", "q", "r", "s", "t" };
            var validStringGen = Gen.Elements(chars)
                .ArrayOf()
                .Where(arr => arr is { Length: > 0 and <= 50 })
                .Select(arr => string.Join(string.Empty, arr));

            // Manufacturing date: between now and 5 years ago (not future)
            var validDateGen = Gen.Choose(1, 1825)
                .Select(daysAgo => DateTime.UtcNow.Date.AddDays(-daysAgo));

            var combinedGen = from brand in validStringGen
                              from model in validStringGen
                              from date in validDateGen
                              select (Brand: brand, Model: model, ManufacturingDate: date);

            var arb = combinedGen.ToArbitrary();

            return Prop.ForAll(arb, tuple =>
            {
                using var sp = BuildFreshServiceProvider();
                using var scope = sp.CreateScope();

                var licensePlate = $"P{Guid.NewGuid():N}"[..10];
                var input = new CreateVehicleInput(
                    tuple.Brand,
                    tuple.Model,
                    licensePlate,
                    tuple.ManufacturingDate);

                var useCase = scope.ServiceProvider.GetRequiredService<IUseCase<CreateVehicleInput>>();
                var presenter = scope.ServiceProvider.GetRequiredService<CreateVehiclePresenter>();

                useCase.Execute(input).GetAwaiter().GetResult();

                // Verify creation succeeded with CreatedResult
                if (presenter.ActionResult is not CreatedResult createdResult)
                {
                    return false.ToProperty()
                        .Label($"Expected CreatedResult but got {presenter.ActionResult?.GetType().Name}");
                }

                var vehicleIdProperty = createdResult.Value?.GetType().GetProperty("VehicleId");
                if (vehicleIdProperty == null)
                {
                    return false.ToProperty().Label("VehicleId property not found in response");
                }

                var vehicleId = (Guid)vehicleIdProperty.GetValue(createdResult.Value)!;
                if (vehicleId == Guid.Empty)
                {
                    return false.ToProperty().Label("VehicleId should not be empty");
                }

                // Verify vehicle appears in available list
                using var scope2 = sp.CreateScope();
                var listUseCase = scope2.ServiceProvider
                    .GetRequiredService<IUseCase<ListAvailableVehiclesInput>>();
                var listPresenter = scope2.ServiceProvider
                    .GetRequiredService<ListAvailableVehiclesPresenter>();

                listUseCase.Execute(new ListAvailableVehiclesInput()).GetAwaiter().GetResult();

                if (listPresenter.ActionResult is not OkObjectResult okResult)
                {
                    return false.ToProperty().Label("Expected OkObjectResult from list");
                }

                var vehicles = okResult.Value as List<VehicleResponse>;
                if (vehicles == null || !vehicles.Any(v => v.Id == vehicleId))
                {
                    return false.ToProperty().Label("Created vehicle not found in available list");
                }

                return true.ToProperty();
            });
        }

        /// <summary>
        /// Property 11: For any vehicle that has been rented, returning that rental
        /// makes the vehicle appear in the available list.
        /// </summary>
        /// <returns>A property that holds for all generated inputs.</returns>
        [Property(MaxTest = 100)]
        public Property ReturnMakesVehicleAvailable()
        {
            var personChars = new[] { "A", "B", "C", "D", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
            var personIdGen = Gen.Elements(personChars)
                .ArrayOf()
                .Where(arr => arr is { Length: > 0 and <= 15 })
                .Select(arr => string.Join(string.Empty, arr));

            var arb = personIdGen.ToArbitrary();

            return Prop.ForAll(arb, personId =>
            {
                using var sp = BuildFreshServiceProvider();

                // Step 1: Create a vehicle
                Guid vehicleId;
                using (var scope = sp.CreateScope())
                {
                    var createUseCase = scope.ServiceProvider
                        .GetRequiredService<IUseCase<CreateVehicleInput>>();
                    var createPresenter = scope.ServiceProvider
                        .GetRequiredService<CreateVehiclePresenter>();

                    var licensePlate = $"R{Guid.NewGuid():N}"[..10];
                    var createInput = new CreateVehicleInput(
                        "Toyota",
                        "Corolla",
                        licensePlate,
                        DateTime.UtcNow.AddYears(-1));
                    createUseCase.Execute(createInput).GetAwaiter().GetResult();

                    var createdResult = (CreatedResult)createPresenter.ActionResult;
                    var vehicleIdProp = createdResult.Value!.GetType().GetProperty("VehicleId");
                    vehicleId = (Guid)vehicleIdProp!.GetValue(createdResult.Value)!;
                }

                // Step 2: Rent the vehicle
                Guid rentalId;
                using (var scope = sp.CreateScope())
                {
                    var rentUseCase = scope.ServiceProvider
                        .GetRequiredService<IUseCase<RentVehicleInput>>();
                    var rentPresenter = scope.ServiceProvider
                        .GetRequiredService<RentVehiclePresenter>();

                    var rentInput = new RentVehicleInput(personId, vehicleId);
                    rentUseCase.Execute(rentInput).GetAwaiter().GetResult();

                    if (rentPresenter.ActionResult is not CreatedResult rentCreated)
                    {
                        return false.ToProperty()
                            .Label($"Rent failed: {rentPresenter.ActionResult?.GetType().Name}");
                    }

                    var rentalResponse = (RentalResponse)rentCreated.Value!;
                    rentalId = rentalResponse.Id;
                }

                // Step 3: Verify vehicle is NOT available
                using (var scope = sp.CreateScope())
                {
                    var listUseCase = scope.ServiceProvider
                        .GetRequiredService<IUseCase<ListAvailableVehiclesInput>>();
                    var listPresenter = scope.ServiceProvider
                        .GetRequiredService<ListAvailableVehiclesPresenter>();

                    listUseCase.Execute(new ListAvailableVehiclesInput()).GetAwaiter().GetResult();

                    var okResult = (OkObjectResult)listPresenter.ActionResult;
                    var vehicles = (List<VehicleResponse>)okResult.Value!;
                    if (vehicles.Any(v => v.Id == vehicleId))
                    {
                        return false.ToProperty()
                            .Label("Vehicle should NOT be available while rented");
                    }
                }

                // Step 4: Return the rental
                using (var scope = sp.CreateScope())
                {
                    var returnUseCase = scope.ServiceProvider
                        .GetRequiredService<IUseCase<ReturnVehicleInput>>();
                    var returnPresenter = scope.ServiceProvider
                        .GetRequiredService<ReturnVehiclePresenter>();

                    var returnInput = new ReturnVehicleInput(rentalId);
                    returnUseCase.Execute(returnInput).GetAwaiter().GetResult();

                    if (returnPresenter.ActionResult is not OkObjectResult)
                    {
                        return false.ToProperty()
                            .Label($"Return failed: {returnPresenter.ActionResult?.GetType().Name}");
                    }
                }

                // Step 5: Verify vehicle IS available again
                using (var scope = sp.CreateScope())
                {
                    var listUseCase = scope.ServiceProvider
                        .GetRequiredService<IUseCase<ListAvailableVehiclesInput>>();
                    var listPresenter = scope.ServiceProvider
                        .GetRequiredService<ListAvailableVehiclesPresenter>();

                    listUseCase.Execute(new ListAvailableVehiclesInput()).GetAwaiter().GetResult();

                    var okResult = (OkObjectResult)listPresenter.ActionResult;
                    var vehicles = (List<VehicleResponse>)okResult.Value!;
                    if (!vehicles.Any(v => v.Id == vehicleId))
                    {
                        return false.ToProperty()
                            .Label("Vehicle should be available after return");
                    }
                }

                return true.ToProperty();
            });
        }

        /// <summary>
        /// Property 12: For any rental that has been returned, attempting to return
        /// it again results in BadRequest.
        /// </summary>
        /// <returns>A property that holds for all generated inputs.</returns>
        [Property(MaxTest = 100)]
        public Property AlreadyReturnedRentalCannotBeReturnedAgain()
        {
            var personChars = new[] { "A", "B", "C", "D", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
            var personIdGen = Gen.Elements(personChars)
                .ArrayOf()
                .Where(arr => arr is { Length: > 0 and <= 15 })
                .Select(arr => string.Join(string.Empty, arr));

            var arb = personIdGen.ToArbitrary();

            return Prop.ForAll(arb, personId =>
            {
                using var sp = BuildFreshServiceProvider();

                // Step 1: Create a vehicle
                Guid vehicleId;
                using (var scope = sp.CreateScope())
                {
                    var createUseCase = scope.ServiceProvider
                        .GetRequiredService<IUseCase<CreateVehicleInput>>();
                    var createPresenter = scope.ServiceProvider
                        .GetRequiredService<CreateVehiclePresenter>();

                    var licensePlate = $"D{Guid.NewGuid():N}"[..10];
                    var createInput = new CreateVehicleInput(
                        "Honda",
                        "Civic",
                        licensePlate,
                        DateTime.UtcNow.AddYears(-2));
                    createUseCase.Execute(createInput).GetAwaiter().GetResult();

                    var createdResult = (CreatedResult)createPresenter.ActionResult;
                    var vehicleIdProp = createdResult.Value!.GetType().GetProperty("VehicleId");
                    vehicleId = (Guid)vehicleIdProp!.GetValue(createdResult.Value)!;
                }

                // Step 2: Rent the vehicle
                Guid rentalId;
                using (var scope = sp.CreateScope())
                {
                    var rentUseCase = scope.ServiceProvider
                        .GetRequiredService<IUseCase<RentVehicleInput>>();
                    var rentPresenter = scope.ServiceProvider
                        .GetRequiredService<RentVehiclePresenter>();

                    var rentInput = new RentVehicleInput(personId, vehicleId);
                    rentUseCase.Execute(rentInput).GetAwaiter().GetResult();

                    var rentCreated = (CreatedResult)rentPresenter.ActionResult;
                    var rentalResponse = (RentalResponse)rentCreated.Value!;
                    rentalId = rentalResponse.Id;
                }

                // Step 3: Return the rental (first time - should succeed)
                using (var scope = sp.CreateScope())
                {
                    var returnUseCase = scope.ServiceProvider
                        .GetRequiredService<IUseCase<ReturnVehicleInput>>();
                    var returnPresenter = scope.ServiceProvider
                        .GetRequiredService<ReturnVehiclePresenter>();

                    var returnInput = new ReturnVehicleInput(rentalId);
                    returnUseCase.Execute(returnInput).GetAwaiter().GetResult();

                    if (returnPresenter.ActionResult is not OkObjectResult)
                    {
                        return false.ToProperty().Label("First return should succeed");
                    }
                }

                // Step 4: Attempt to return the same rental again (should fail with BadRequest)
                using (var scope = sp.CreateScope())
                {
                    var returnUseCase = scope.ServiceProvider
                        .GetRequiredService<IUseCase<ReturnVehicleInput>>();
                    var returnPresenter = scope.ServiceProvider
                        .GetRequiredService<ReturnVehiclePresenter>();

                    var returnInput = new ReturnVehicleInput(rentalId);
                    returnUseCase.Execute(returnInput).GetAwaiter().GetResult();

                    if (returnPresenter.ActionResult is not BadRequestObjectResult)
                    {
                        return false.ToProperty().Label(
                            $"Second return should be BadRequest but got " +
                            $"{returnPresenter.ActionResult?.GetType().Name}");
                    }
                }

                return true.ToProperty();
            });
        }

        /// <summary>
        /// Property 13: For any person who rents and returns, they can rent another
        /// available vehicle afterward.
        /// </summary>
        /// <returns>A property that holds for all generated inputs.</returns>
        [Property(MaxTest = 100)]
        public Property RentReturnRentCycleSucceeds()
        {
            var personChars = new[] { "A", "B", "C", "D", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
            var personIdGen = Gen.Elements(personChars)
                .ArrayOf()
                .Where(arr => arr is { Length: > 0 and <= 15 })
                .Select(arr => string.Join(string.Empty, arr));

            var arb = personIdGen.ToArbitrary();

            return Prop.ForAll(arb, personId =>
            {
                using var sp = BuildFreshServiceProvider();

                // Step 1: Create two vehicles
                Guid vehicleId1;
                Guid vehicleId2;

                using (var scope = sp.CreateScope())
                {
                    var createUseCase = scope.ServiceProvider
                        .GetRequiredService<IUseCase<CreateVehicleInput>>();
                    var createPresenter = scope.ServiceProvider
                        .GetRequiredService<CreateVehiclePresenter>();

                    var licensePlate1 = $"X{Guid.NewGuid():N}"[..10];
                    var createInput1 = new CreateVehicleInput(
                        "Ford",
                        "Focus",
                        licensePlate1,
                        DateTime.UtcNow.AddYears(-1));
                    createUseCase.Execute(createInput1).GetAwaiter().GetResult();

                    var createdResult1 = (CreatedResult)createPresenter.ActionResult;
                    var vehicleIdProp1 = createdResult1.Value!.GetType().GetProperty("VehicleId");
                    vehicleId1 = (Guid)vehicleIdProp1!.GetValue(createdResult1.Value)!;
                }

                using (var scope = sp.CreateScope())
                {
                    var createUseCase = scope.ServiceProvider
                        .GetRequiredService<IUseCase<CreateVehicleInput>>();
                    var createPresenter = scope.ServiceProvider
                        .GetRequiredService<CreateVehiclePresenter>();

                    var licensePlate2 = $"Y{Guid.NewGuid():N}"[..10];
                    var createInput2 = new CreateVehicleInput(
                        "BMW",
                        "320i",
                        licensePlate2,
                        DateTime.UtcNow.AddMonths(-6));
                    createUseCase.Execute(createInput2).GetAwaiter().GetResult();

                    var createdResult2 = (CreatedResult)createPresenter.ActionResult;
                    var vehicleIdProp2 = createdResult2.Value!.GetType().GetProperty("VehicleId");
                    vehicleId2 = (Guid)vehicleIdProp2!.GetValue(createdResult2.Value)!;
                }

                // Step 2: Person rents vehicle 1
                Guid rentalId1;
                using (var scope = sp.CreateScope())
                {
                    var rentUseCase = scope.ServiceProvider
                        .GetRequiredService<IUseCase<RentVehicleInput>>();
                    var rentPresenter = scope.ServiceProvider
                        .GetRequiredService<RentVehiclePresenter>();

                    var rentInput = new RentVehicleInput(personId, vehicleId1);
                    rentUseCase.Execute(rentInput).GetAwaiter().GetResult();

                    if (rentPresenter.ActionResult is not CreatedResult rentCreated)
                    {
                        return false.ToProperty()
                            .Label($"First rent failed: {rentPresenter.ActionResult?.GetType().Name}");
                    }

                    var rentalResponse = (RentalResponse)rentCreated.Value!;
                    rentalId1 = rentalResponse.Id;
                }

                // Step 3: Person returns vehicle 1
                using (var scope = sp.CreateScope())
                {
                    var returnUseCase = scope.ServiceProvider
                        .GetRequiredService<IUseCase<ReturnVehicleInput>>();
                    var returnPresenter = scope.ServiceProvider
                        .GetRequiredService<ReturnVehiclePresenter>();

                    var returnInput = new ReturnVehicleInput(rentalId1);
                    returnUseCase.Execute(returnInput).GetAwaiter().GetResult();

                    if (returnPresenter.ActionResult is not OkObjectResult)
                    {
                        return false.ToProperty()
                            .Label("Return of first rental should succeed");
                    }
                }

                // Step 4: Person rents vehicle 2 (should succeed after returning vehicle 1)
                using (var scope = sp.CreateScope())
                {
                    var rentUseCase = scope.ServiceProvider
                        .GetRequiredService<IUseCase<RentVehicleInput>>();
                    var rentPresenter = scope.ServiceProvider
                        .GetRequiredService<RentVehiclePresenter>();

                    var rentInput = new RentVehicleInput(personId, vehicleId2);
                    rentUseCase.Execute(rentInput).GetAwaiter().GetResult();

                    if (rentPresenter.ActionResult is not CreatedResult)
                    {
                        return false.ToProperty().Label(
                            $"Second rent should succeed but got " +
                            $"{rentPresenter.ActionResult?.GetType().Name}");
                    }
                }

                return true.ToProperty();
            });
        }

        private static ServiceProvider BuildFreshServiceProvider()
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
