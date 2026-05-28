using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using GtMotive.Estimate.Microservice.Api.UseCases.Vehicles;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.CreateVehicle;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.ListAvailableVehicles;
using Microsoft.AspNetCore.Mvc;

namespace GtMotive.Estimate.Microservice.Api.Controllers
{
    /// <summary>
    /// Controller for vehicle fleet management operations.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [SuppressMessage("SonarQube", "S6960", Justification = "Controller groups related vehicle operations by design.")]
    public class VehiclesController : ControllerBase
    {
        private readonly IUseCase<CreateVehicleInput> _createVehicleUseCase;
        private readonly IUseCase<ListAvailableVehiclesInput> _listAvailableVehiclesUseCase;
        private readonly CreateVehiclePresenter _createVehiclePresenter;
        private readonly ListAvailableVehiclesPresenter _listAvailableVehiclesPresenter;

        /// <summary>
        /// Initializes a new instance of the <see cref="VehiclesController"/> class.
        /// </summary>
        /// <param name="createVehicleUseCase">The create vehicle use case.</param>
        /// <param name="listAvailableVehiclesUseCase">The list available vehicles use case.</param>
        /// <param name="createVehiclePresenter">The create vehicle presenter.</param>
        /// <param name="listAvailableVehiclesPresenter">The list available vehicles presenter.</param>
        public VehiclesController(
            IUseCase<CreateVehicleInput> createVehicleUseCase,
            IUseCase<ListAvailableVehiclesInput> listAvailableVehiclesUseCase,
            CreateVehiclePresenter createVehiclePresenter,
            ListAvailableVehiclesPresenter listAvailableVehiclesPresenter)
        {
            _createVehicleUseCase = createVehicleUseCase ?? throw new ArgumentNullException(nameof(createVehicleUseCase));
            _listAvailableVehiclesUseCase = listAvailableVehiclesUseCase ?? throw new ArgumentNullException(nameof(listAvailableVehiclesUseCase));
            _createVehiclePresenter = createVehiclePresenter ?? throw new ArgumentNullException(nameof(createVehiclePresenter));
            _listAvailableVehiclesPresenter = listAvailableVehiclesPresenter ?? throw new ArgumentNullException(nameof(listAvailableVehiclesPresenter));
        }

        /// <summary>
        /// Creates a new vehicle in the fleet.
        /// </summary>
        /// <param name="request">The vehicle creation request.</param>
        /// <returns>The action result from the presenter.</returns>
        [HttpPost]
        public async Task<IActionResult> CreateVehicle([FromBody] CreateVehicleRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            var input = new CreateVehicleInput(
                request.Brand,
                request.Model,
                request.LicensePlate,
                request.ManufacturingDate);

            await _createVehicleUseCase.Execute(input);

            return _createVehiclePresenter.ActionResult;
        }

        /// <summary>
        /// Lists all available vehicles for rental.
        /// </summary>
        /// <returns>The action result from the presenter.</returns>
        [HttpGet("available")]
        public async Task<IActionResult> ListAvailable()
        {
            var input = new ListAvailableVehiclesInput();

            await _listAvailableVehiclesUseCase.Execute(input);

            return _listAvailableVehiclesPresenter.ActionResult;
        }
    }
}
