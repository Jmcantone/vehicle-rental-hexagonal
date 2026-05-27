using System;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.RentVehicle;
using Microsoft.AspNetCore.Mvc;

namespace GtMotive.Estimate.Microservice.Api.UseCases.Rentals
{
    /// <summary>
    /// Presenter for the Rent Vehicle use case.
    /// Translates output port calls into HTTP action results.
    /// </summary>
    public class RentVehiclePresenter : IRentVehicleOutputPort, IWebApiPresenter
    {
        /// <inheritdoc/>
        public IActionResult ActionResult { get; private set; }

        /// <inheritdoc/>
        public void StandardHandle(RentVehicleOutput response)
        {
            ArgumentNullException.ThrowIfNull(response);

            var rentalResponse = new RentalResponse(
                response.Id,
                response.PersonId,
                response.VehicleId,
                response.StartDate,
                response.Status);

            ActionResult = new CreatedResult(string.Empty, rentalResponse);
        }

        /// <inheritdoc/>
        public void NotFoundHandle(string message)
        {
            ActionResult = new NotFoundObjectResult(message);
        }

        /// <inheritdoc/>
        public void BadRequestHandle(string message)
        {
            ActionResult = new BadRequestObjectResult(message);
        }

        /// <inheritdoc/>
        public void ConflictHandle(string message)
        {
            ActionResult = new ConflictObjectResult(message);
        }
    }
}
