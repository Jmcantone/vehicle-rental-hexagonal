using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using GtMotive.Estimate.Microservice.InfrastructureTests.Infrastructure;
using Xunit;

namespace GtMotive.Estimate.Microservice.InfrastructureTests.Specs
{
    /// <summary>
    /// Infrastructure tests for vehicle endpoints using TestServer.
    /// </summary>
    [Collection(TestCollections.TestServer)]
    public sealed class VehicleEndpointTests
    {
        private readonly HttpClient _client;

        /// <summary>
        /// Initializes a new instance of the <see cref="VehicleEndpointTests"/> class.
        /// </summary>
        /// <param name="fixture">The test server fixture.</param>
        public VehicleEndpointTests(GenericInfrastructureTestServerFixture fixture)
        {
            ArgumentNullException.ThrowIfNull(fixture);
            _client = fixture.Server.CreateClient();
        }

        /// <summary>
        /// POST /api/vehicles returns 201 Created for valid input.
        /// </summary>
        [Fact]
        public async Task PostVehicleWithValidInputReturns201Created()
        {
            // Arrange
            var request = new
            {
                Brand = "Toyota",
                Model = "Corolla",
                LicensePlate = $"V201-{Guid.NewGuid().ToString()[..4]}",
                ManufacturingDate = DateTime.UtcNow.AddYears(-1)
            };

            // Act
            var response = await _client.PostAsJsonAsync(new Uri("/api/vehicles", UriKind.Relative), request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Created);
        }

        /// <summary>
        /// POST /api/vehicles returns 400 Bad Request when brand is empty.
        /// </summary>
        [Fact]
        public async Task PostVehicleWithEmptyBrandReturns400BadRequest()
        {
            // Arrange
            var request = new
            {
                Brand = string.Empty,
                Model = "Corolla",
                LicensePlate = $"V400-{Guid.NewGuid().ToString()[..4]}",
                ManufacturingDate = DateTime.UtcNow.AddYears(-1)
            };

            // Act
            var response = await _client.PostAsJsonAsync(new Uri("/api/vehicles", UriKind.Relative), request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        /// <summary>
        /// POST /api/vehicles returns 400 Bad Request when brand exceeds 50 characters.
        /// </summary>
        [Fact]
        public async Task PostVehicleWithBrandExceeding50CharsReturns400BadRequest()
        {
            // Arrange
            var request = new
            {
                Brand = new string('A', 51),
                Model = "Corolla",
                LicensePlate = $"V50C-{Guid.NewGuid().ToString()[..4]}",
                ManufacturingDate = DateTime.UtcNow.AddYears(-1)
            };

            // Act
            var response = await _client.PostAsJsonAsync(new Uri("/api/vehicles", UriKind.Relative), request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        /// <summary>
        /// POST /api/vehicles returns 400 Bad Request when manufacturing date exceeds 5 years.
        /// </summary>
        [Fact]
        public async Task PostVehicleWithManufacturingDateExceeding5YearsReturns400BadRequest()
        {
            // Arrange
            var request = new
            {
                Brand = "Ford",
                Model = "Focus",
                LicensePlate = $"V5YR-{Guid.NewGuid().ToString()[..4]}",
                ManufacturingDate = DateTime.UtcNow.AddYears(-6)
            };

            // Act
            var response = await _client.PostAsJsonAsync(new Uri("/api/vehicles", UriKind.Relative), request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        /// <summary>
        /// POST /api/vehicles returns 409 Conflict for duplicate license plate.
        /// </summary>
        [Fact]
        public async Task PostVehicleWithDuplicateLicensePlateReturns409Conflict()
        {
            // Arrange
            var licensePlate = $"DUP-{Guid.NewGuid().ToString()[..4]}";
            var request = new
            {
                Brand = "Honda",
                Model = "Civic",
                LicensePlate = licensePlate,
                ManufacturingDate = DateTime.UtcNow.AddYears(-2)
            };

            // Create the first vehicle
            var firstResponse = await _client.PostAsJsonAsync(new Uri("/api/vehicles", UriKind.Relative), request);
            firstResponse.StatusCode.Should().Be(HttpStatusCode.Created);

            // Act - try to create another vehicle with the same license plate
            var duplicateRequest = new
            {
                Brand = "Nissan",
                Model = "Sentra",
                LicensePlate = licensePlate,
                ManufacturingDate = DateTime.UtcNow.AddYears(-1)
            };

            var response = await _client.PostAsJsonAsync(new Uri("/api/vehicles", UriKind.Relative), duplicateRequest);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        }

        /// <summary>
        /// GET /api/vehicles/available returns 200 OK with a list of vehicles.
        /// </summary>
        [Fact]
        public async Task GetAvailableVehiclesReturns200OkWithList()
        {
            // Arrange - create a vehicle first to ensure there's at least one
            var request = new
            {
                Brand = "BMW",
                Model = "X3",
                LicensePlate = $"AVL-{Guid.NewGuid().ToString()[..4]}",
                ManufacturingDate = DateTime.UtcNow.AddYears(-1)
            };

            await _client.PostAsJsonAsync(new Uri("/api/vehicles", UriKind.Relative), request);

            // Act
            var response = await _client.GetAsync(new Uri("/api/vehicles/available", UriKind.Relative));

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var content = await response.Content.ReadAsStringAsync();
            content.Should().NotBeNullOrEmpty();
        }

        /// <summary>
        /// GET /api/vehicles/available returns 200 OK (verifies endpoint responds correctly).
        /// </summary>
        [Fact]
        public async Task GetAvailableVehiclesReturns200Ok()
        {
            // Act
            var response = await _client.GetAsync(new Uri("/api/vehicles/available", UriKind.Relative));

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }
}
