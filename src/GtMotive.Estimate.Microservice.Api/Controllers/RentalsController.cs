using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using GtMotive.Estimate.Microservice.Api.UseCases.Rentals;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.RentVehicle;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.ReturnVehicle;
using Microsoft.AspNetCore.Mvc;

namespace GtMotive.Estimate.Microservice.Api.Controllers
{
    /// <summary>
    /// Controller for vehicle rental operations.
    /// </summary>
    [ApiController]
    [Route("api/rentals")]
    [SuppressMessage("SonarAnalyzer.CSharp", "S6960", Justification = "Both endpoints belong to the Rentals resource as per design.")]
    public class RentalsController : ControllerBase
    {
        private readonly IUseCase<RentVehicleInput> _rentVehicleUseCase;
        private readonly IUseCase<ReturnVehicleInput> _returnVehicleUseCase;
        private readonly RentVehiclePresenter _rentVehiclePresenter;
        private readonly ReturnVehiclePresenter _returnVehiclePresenter;

        /// <summary>
        /// Initializes a new instance of the <see cref="RentalsController"/> class.
        /// </summary>
        /// <param name="rentVehicleUseCase">The rent vehicle use case.</param>
        /// <param name="returnVehicleUseCase">The return vehicle use case.</param>
        /// <param name="rentVehiclePresenter">The rent vehicle presenter.</param>
        /// <param name="returnVehiclePresenter">The return vehicle presenter.</param>
        public RentalsController(
            IUseCase<RentVehicleInput> rentVehicleUseCase,
            IUseCase<ReturnVehicleInput> returnVehicleUseCase,
            RentVehiclePresenter rentVehiclePresenter,
            ReturnVehiclePresenter returnVehiclePresenter)
        {
            _rentVehicleUseCase = rentVehicleUseCase ?? throw new ArgumentNullException(nameof(rentVehicleUseCase));
            _returnVehicleUseCase = returnVehicleUseCase ?? throw new ArgumentNullException(nameof(returnVehicleUseCase));
            _rentVehiclePresenter = rentVehiclePresenter ?? throw new ArgumentNullException(nameof(rentVehiclePresenter));
            _returnVehiclePresenter = returnVehiclePresenter ?? throw new ArgumentNullException(nameof(returnVehiclePresenter));
        }

        /// <summary>
        /// Rents a vehicle to a person.
        /// </summary>
        /// <param name="request">The rent vehicle request containing PersonId and VehicleId.</param>
        /// <returns>The rental details if successful.</returns>
        [HttpPost]
        public async Task<IActionResult> RentVehicle([FromBody] RentVehicleRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            var input = new RentVehicleInput(request.PersonId, request.VehicleId);
            await _rentVehicleUseCase.Execute(input);
            return _rentVehiclePresenter.ActionResult;
        }

        /// <summary>
        /// Returns a rented vehicle.
        /// </summary>
        /// <param name="id">The rental identifier.</param>
        /// <returns>The updated rental details if successful.</returns>
        [HttpPut("{id}/return")]
        public async Task<IActionResult> ReturnVehicle(Guid id)
        {
            var input = new ReturnVehicleInput(id);
            await _returnVehicleUseCase.Execute(input);
            return _returnVehiclePresenter.ActionResult;
        }
    }
}
