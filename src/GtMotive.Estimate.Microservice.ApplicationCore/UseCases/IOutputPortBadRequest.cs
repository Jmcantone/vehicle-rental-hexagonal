namespace GtMotive.Estimate.Microservice.ApplicationCore.UseCases
{
    /// <summary>
    /// Interface to define the Bad Request Output Port.
    /// </summary>
    public interface IOutputPortBadRequest
    {
        /// <summary>
        /// Informs the request contains invalid data.
        /// </summary>
        /// <param name="message">Text description.</param>
        void BadRequestHandle(string message);
    }
}
