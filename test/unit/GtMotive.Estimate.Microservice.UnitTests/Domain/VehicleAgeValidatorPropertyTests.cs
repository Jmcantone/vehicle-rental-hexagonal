using System;
using FluentAssertions;
using FsCheck;
using FsCheck.Xunit;
using GtMotive.Estimate.Microservice.Domain;

namespace GtMotive.Estimate.Microservice.UnitTests.Domain
{
    /// <summary>
    /// Property-based tests for VehicleAgeValidator domain service.
    /// </summary>
    public class VehicleAgeValidatorPropertyTests
    {
        [Property(MaxTest = 100)]
        public Property AgeValidationRejectsOldVehicles()
        {
            return Prop.ForAll(
                GenerateReferenceDateAndOldManufacturingDate(),
                tuple =>
                {
                    var (manufacturingDate, referenceDate) = tuple;
                    var result = VehicleAgeValidator.IsWithinMaxAge(manufacturingDate, referenceDate);
                    result.Should().BeFalse(
                        $"manufacturing date {manufacturingDate:yyyy-MM-dd} is more than 5 years before reference date {referenceDate:yyyy-MM-dd}");
                });
        }

        [Property(MaxTest = 100)]
        public Property FutureManufacturingDateReturnsNegativeAge()
        {
            return Prop.ForAll(
                GenerateReferenceDateAndFutureManufacturingDate(),
                tuple =>
                {
                    var (manufacturingDate, referenceDate) = tuple;
                    var age = VehicleAgeValidator.CalculateAgeInYears(manufacturingDate, referenceDate);
                    age.Should().BeNegative(
                        $"manufacturing date {manufacturingDate:yyyy-MM-dd} is after reference date {referenceDate:yyyy-MM-dd}");
                });
        }

        [Property(MaxTest = 100)]
        public Property AgeCalculationIsCorrect()
        {
            return Prop.ForAll(
                GenerateTwoOrderedDates(),
                tuple =>
                {
                    var (manufacturingDate, referenceDate) = tuple;
                    var calculatedAge = VehicleAgeValidator.CalculateAgeInYears(manufacturingDate, referenceDate);

                    // Manual calculation: count full years elapsed
                    var expectedAge = referenceDate.Year - manufacturingDate.Year;
                    if (referenceDate.Date < manufacturingDate.Date.AddYears(expectedAge))
                    {
                        expectedAge--;
                    }

                    calculatedAge.Should().Be(
                        expectedAge,
                        $"for manufacturing date {manufacturingDate:yyyy-MM-dd} and reference date {referenceDate:yyyy-MM-dd}");
                });
        }

        /// <summary>
        /// Generates a reference date and a manufacturing date that is more than 5 years before it.
        /// </summary>
        private static Arbitrary<Tuple<DateTime, DateTime>> GenerateReferenceDateAndOldManufacturingDate()
        {
            var gen = from referenceYear in Gen.Choose(2010, 2030)
                      from referenceMonth in Gen.Choose(1, 12)
                      from referenceDay in Gen.Choose(1, 28)
                      from extraYears in Gen.Choose(6, 30)
                      from extraDays in Gen.Choose(0, 364)
                      let referenceDate = new DateTime(referenceYear, referenceMonth, referenceDay, 0, 0, 0, DateTimeKind.Utc)
                      let manufacturingDate = referenceDate.AddYears(-extraYears).AddDays(-extraDays)
                      select Tuple.Create(manufacturingDate, referenceDate);

            return Arb.From(gen);
        }

        /// <summary>
        /// Generates a reference date and a manufacturing date that is in the future relative to the reference date.
        /// </summary>
        private static Arbitrary<Tuple<DateTime, DateTime>> GenerateReferenceDateAndFutureManufacturingDate()
        {
            var gen = from referenceYear in Gen.Choose(2010, 2025)
                      from referenceMonth in Gen.Choose(1, 12)
                      from referenceDay in Gen.Choose(1, 28)
                      from futureDays in Gen.Choose(1, 3650)
                      let referenceDate = new DateTime(referenceYear, referenceMonth, referenceDay, 0, 0, 0, DateTimeKind.Utc)
                      let manufacturingDate = referenceDate.AddDays(futureDays)
                      where manufacturingDate.Year <= 9999
                      select Tuple.Create(manufacturingDate, referenceDate);

            return Arb.From(gen);
        }

        /// <summary>
        /// Generates two dates where manufacturing date is before or equal to reference date.
        /// </summary>
        private static Arbitrary<Tuple<DateTime, DateTime>> GenerateTwoOrderedDates()
        {
            var gen = from manufacturingYear in Gen.Choose(1990, 2025)
                      from manufacturingMonth in Gen.Choose(1, 12)
                      from manufacturingDay in Gen.Choose(1, 28)
                      from daysBetween in Gen.Choose(0, 7300)
                      let manufacturingDate = new DateTime(manufacturingYear, manufacturingMonth, manufacturingDay, 0, 0, 0, DateTimeKind.Utc)
                      let referenceDate = manufacturingDate.AddDays(daysBetween)
                      where referenceDate.Year <= 9999
                      select Tuple.Create(manufacturingDate, referenceDate);

            return Arb.From(gen);
        }
    }
}
