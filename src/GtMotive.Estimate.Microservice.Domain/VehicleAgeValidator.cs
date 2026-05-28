using System;

namespace GtMotive.Estimate.Microservice.Domain
{
    /// <summary>
    /// Domain service that validates vehicle age constraints.
    /// </summary>
    public static class VehicleAgeValidator
    {
        /// <summary>
        /// Maximum allowed age in years for a vehicle in the fleet.
        /// </summary>
        public const int MaxAgeYears = 5;

        /// <summary>
        /// Determines whether a vehicle is within the maximum allowed age.
        /// </summary>
        /// <param name="manufacturingDate">The manufacturing date of the vehicle.</param>
        /// <param name="referenceDate">The reference date to calculate age against.</param>
        /// <returns><c>true</c> if the vehicle age is less than or equal to <see cref="MaxAgeYears"/>; otherwise, <c>false</c>.</returns>
        public static bool IsWithinMaxAge(DateTime manufacturingDate, DateTime referenceDate)
        {
            var ageInYears = CalculateAgeInYears(manufacturingDate, referenceDate);
            return ageInYears <= MaxAgeYears;
        }

        /// <summary>
        /// Calculates the age in complete years between the manufacturing date and the reference date.
        /// </summary>
        /// <param name="manufacturingDate">The manufacturing date of the vehicle.</param>
        /// <param name="referenceDate">The reference date to calculate age against.</param>
        /// <returns>The number of complete years elapsed between the manufacturing date and the reference date.</returns>
        public static int CalculateAgeInYears(DateTime manufacturingDate, DateTime referenceDate)
        {
            var age = referenceDate.Year - manufacturingDate.Year;

            if (referenceDate.Date < manufacturingDate.Date.AddYears(age))
            {
                age--;
            }

            return age;
        }
    }
}
