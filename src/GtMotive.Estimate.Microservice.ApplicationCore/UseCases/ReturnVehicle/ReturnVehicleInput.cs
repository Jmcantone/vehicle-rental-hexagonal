using System;

namespace GtMotive.Estimate.Microservice.ApplicationCore.UseCases.ReturnVehicle
{
    /// <summary>
    /// Input message for the Return Vehicle use case.
    /// </summary>
    public class ReturnVehicleInput : IUseCaseInput
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ReturnVehicleInput"/> class.
        /// </summary>
        /// <param name="rentalId">The unique identifier of the rental to return.</param>
        public ReturnVehicleInput(Guid rentalId)
        {
            RentalId = rentalId;
        }

        /// <summary>
        /// Gets the unique identifier of the rental to return.
        /// </summary>
        public Guid RentalId { get; }
    }
}
