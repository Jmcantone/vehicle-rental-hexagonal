using System;
using System.Linq;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.ListAvailableVehicles;
using Microsoft.AspNetCore.Mvc;

namespace GtMotive.Estimate.Microservice.Api.UseCases.Vehicles
{
    /// <summary>
    /// Presenter for the List Available Vehicles use case.
    /// Translates output port calls into HTTP action results.
    /// </summary>
    public class ListAvailableVehiclesPresenter : IListAvailableVehiclesOutputPort, IWebApiPresenter
    {
        /// <inheritdoc/>
        public IActionResult ActionResult { get; private set; }

        /// <inheritdoc/>
        public void StandardHandle(ListAvailableVehiclesOutput response)
        {
            ArgumentNullException.ThrowIfNull(response);

            var vehicles = response.Vehicles.Select(v => new VehicleResponse(
                v.Id,
                v.Brand,
                v.Model,
                v.LicensePlate,
                v.ManufacturingDate)).ToList();

            ActionResult = new OkObjectResult(vehicles);
        }
    }
}
