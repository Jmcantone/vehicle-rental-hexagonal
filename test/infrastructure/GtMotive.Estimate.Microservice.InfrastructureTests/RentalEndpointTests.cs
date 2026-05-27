using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using GtMotive.Estimate.Microservice.Api.UseCases.Rentals;
using GtMotive.Estimate.Microservice.InfrastructureTests.Infrastructure;
using Xunit;

namespace GtMotive.Estimate.Microservice.InfrastructureTests
{
    /// <summary>
    /// Infrastructure tests for rental endpoints using TestServer.
    /// </summary>
    [Collection(TestCollections.TestServer)]
    public sealed class RentalEndpointTests
    {
        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            PropertyNameCaseInsensitive = true,
        };

        private readonly HttpClient _client;

        /// <summary>
        /// Initializes a new instance of the <see cref="RentalEndpointTests"/> class.
        /// </summary>
        /// <param name="fixture">The test server fixture.</param>
        public RentalEndpointTests(GenericInfrastructureTestServerFixture fixture)
        {
            ArgumentNullException.ThrowIfNull(fixture);
            _client = fixture.Server.CreateClient();
        }

        /// <summary>
        /// POST /api/rentals returns 201 Created for a valid rental request.
        /// </summary>
        [Fact]
        public async Task PostRentalValidRequestReturns201WithRentalData()
        {
            // Arrange: create a vehicle first
            var vehicleId = await CreateVehicleAsync();
            var personId = $"person-{Guid.NewGuid():N}"[..12];

            // Act
            var response = await PostRentalAsync(personId, vehicleId);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Created);

            var rental = await response.Content.ReadFromJsonAsync<RentalResponse>(SerializerOptions);
            rental.Should().NotBeNull();
            rental!.PersonId.Should().Be(personId);
            rental.VehicleId.Should().Be(vehicleId);
            rental.Status.Should().Be("Active");
        }

        /// <summary>
        /// POST /api/rentals returns 400 Bad Request when PersonId is empty.
        /// </summary>
        [Fact]
        public async Task PostRentalEmptyPersonIdReturns400()
        {
            // Arrange
            var vehicleId = await CreateVehicleAsync();

            // Act
            var response = await PostRentalAsync(string.Empty, vehicleId);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        /// <summary>
        /// POST /api/rentals returns 404 Not Found when VehicleId does not exist.
        /// </summary>
        [Fact]
        public async Task PostRentalNonExistentVehicleIdReturns404()
        {
            // Arrange & Act
            var response = await PostRentalAsync("person-nonexist", Guid.NewGuid());

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        /// <summary>
        /// POST /api/rentals returns 409 Conflict when vehicle is already rented.
        /// </summary>
        [Fact]
        public async Task PostRentalVehicleAlreadyRentedReturns409()
        {
            // Arrange: create vehicle and rent it
            var vehicleId = await CreateVehicleAsync();
            var person1 = $"person-{Guid.NewGuid():N}"[..12];
            var person2 = $"person-{Guid.NewGuid():N}"[..12];

            var firstResponse = await PostRentalAsync(person1, vehicleId);
            firstResponse.StatusCode.Should().Be(HttpStatusCode.Created);

            // Act: try to rent the same vehicle again with a different person
            var response = await PostRentalAsync(person2, vehicleId);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        }

        /// <summary>
        /// POST /api/rentals returns 409 Conflict when person already has an active rental.
        /// </summary>
        [Fact]
        public async Task PostRentalPersonAlreadyHasActiveRentalReturns409()
        {
            // Arrange: create two vehicles and rent the first one
            var vehicleId1 = await CreateVehicleAsync();
            var vehicleId2 = await CreateVehicleAsync();
            var personId = $"person-{Guid.NewGuid():N}"[..12];

            var firstResponse = await PostRentalAsync(personId, vehicleId1);
            firstResponse.StatusCode.Should().Be(HttpStatusCode.Created);

            // Act: try to rent a second vehicle with the same person
            var response = await PostRentalAsync(personId, vehicleId2);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        }

        /// <summary>
        /// PUT /api/rentals/{id}/return returns 200 OK for a valid return.
        /// </summary>
        [Fact]
        public async Task PutReturnValidReturnReturns200WithUpdatedRental()
        {
            // Arrange: create vehicle, rent it, then return it
            var vehicleId = await CreateVehicleAsync();
            var personId = $"person-{Guid.NewGuid():N}"[..12];

            var rentResponse = await PostRentalAsync(personId, vehicleId);
            rentResponse.StatusCode.Should().Be(HttpStatusCode.Created);

            var rental = await rentResponse.Content.ReadFromJsonAsync<RentalResponse>(SerializerOptions);
            rental.Should().NotBeNull();

            // Act
            var response = await _client.PutAsync(new Uri($"api/rentals/{rental!.Id}/return", UriKind.Relative), null);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var returnedRental = await response.Content.ReadFromJsonAsync<RentalResponse>(SerializerOptions);
            returnedRental.Should().NotBeNull();
            returnedRental!.Id.Should().Be(rental.Id);
            returnedRental.Status.Should().Be("Returned");
        }

        /// <summary>
        /// PUT /api/rentals/{id}/return returns 404 Not Found for a non-existent rental.
        /// </summary>
        [Fact]
        public async Task PutReturnNonExistentRentalIdReturns404()
        {
            // Arrange
            var nonExistentId = Guid.NewGuid();

            // Act
            var response = await _client.PutAsync(new Uri($"api/rentals/{nonExistentId}/return", UriKind.Relative), null);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        /// <summary>
        /// PUT /api/rentals/{id}/return returns 400 Bad Request for an already-returned rental.
        /// </summary>
        [Fact]
        public async Task PutReturnAlreadyReturnedRentalReturns400()
        {
            // Arrange: create vehicle, rent it, return it
            var vehicleId = await CreateVehicleAsync();
            var personId = $"person-{Guid.NewGuid():N}"[..12];

            var rentResponse = await PostRentalAsync(personId, vehicleId);
            rentResponse.StatusCode.Should().Be(HttpStatusCode.Created);

            var rental = await rentResponse.Content.ReadFromJsonAsync<RentalResponse>(SerializerOptions);
            rental.Should().NotBeNull();

            var returnResponse = await _client.PutAsync(new Uri($"api/rentals/{rental!.Id}/return", UriKind.Relative), null);
            returnResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            // Act: try to return the same rental again
            var response = await _client.PutAsync(new Uri($"api/rentals/{rental.Id}/return", UriKind.Relative), null);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        private async Task<HttpResponseMessage> PostRentalAsync(string personId, Guid vehicleId)
        {
            return await _client.PostAsJsonAsync("api/rentals", new { PersonId = personId, VehicleId = vehicleId }, SerializerOptions);
        }

        private async Task<Guid> CreateVehicleAsync()
        {
            var vehicleRequest = new
            {
                Brand = "TestBrand",
                Model = "TestModel",
                LicensePlate = $"TEST-{Guid.NewGuid():N}"[..10],
                ManufacturingDate = DateTime.UtcNow.AddYears(-1)
            };

            var response = await _client.PostAsJsonAsync("api/vehicles", vehicleRequest);
            response.StatusCode.Should().Be(HttpStatusCode.Created);

            var result = await response.Content.ReadFromJsonAsync<CreateVehicleResult>(SerializerOptions);
            result.Should().NotBeNull();
            return result!.VehicleId;
        }

        private sealed record CreateVehicleResult(Guid VehicleId);
    }
}
