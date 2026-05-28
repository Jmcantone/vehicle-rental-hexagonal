using System;
using FluentAssertions;
using GtMotive.Estimate.Microservice.Domain;
using Xunit;

namespace GtMotive.Estimate.Microservice.UnitTests.Domain
{
    public class VehicleAgeValidatorTests
    {
        [Fact]
        public void CalculateAgeInYearsSameYearReturnsZero()
        {
            var manufacturingDate = new DateTime(2023, 6, 15, 0, 0, 0, DateTimeKind.Utc);
            var referenceDate = new DateTime(2023, 12, 1, 0, 0, 0, DateTimeKind.Utc);

            var age = VehicleAgeValidator.CalculateAgeInYears(manufacturingDate, referenceDate);

            age.Should().Be(0);
        }

        [Fact]
        public void CalculateAgeInYearsOneYearApartReturnsOne()
        {
            var manufacturingDate = new DateTime(2022, 3, 10, 0, 0, 0, DateTimeKind.Utc);
            var referenceDate = new DateTime(2023, 5, 20, 0, 0, 0, DateTimeKind.Utc);

            var age = VehicleAgeValidator.CalculateAgeInYears(manufacturingDate, referenceDate);

            age.Should().Be(1);
        }

        [Fact]
        public void CalculateAgeInYearsFiveYearsApartReturnsFive()
        {
            var manufacturingDate = new DateTime(2018, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var referenceDate = new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            var age = VehicleAgeValidator.CalculateAgeInYears(manufacturingDate, referenceDate);

            age.Should().Be(5);
        }

        [Fact]
        public void CalculateAgeInYearsAnniversaryNotYetPassedReturnsOneLess()
        {
            var manufacturingDate = new DateTime(2020, 8, 15, 0, 0, 0, DateTimeKind.Utc);
            var referenceDate = new DateTime(2023, 7, 10, 0, 0, 0, DateTimeKind.Utc);

            var age = VehicleAgeValidator.CalculateAgeInYears(manufacturingDate, referenceDate);

            age.Should().Be(2);
        }

        [Fact]
        public void IsWithinMaxAgeExactlyFiveYearsReturnsTrue()
        {
            var manufacturingDate = new DateTime(2018, 6, 15, 0, 0, 0, DateTimeKind.Utc);
            var referenceDate = new DateTime(2023, 6, 15, 0, 0, 0, DateTimeKind.Utc);

            var result = VehicleAgeValidator.IsWithinMaxAge(manufacturingDate, referenceDate);

            result.Should().BeTrue();
        }

        [Fact]
        public void IsWithinMaxAgeFiveYearsPlusOneDayStillReturnsTrue()
        {
            // 5 years + 1 day means 5 complete years have passed (not yet 6), so still valid
            var manufacturingDate = new DateTime(2018, 6, 15, 0, 0, 0, DateTimeKind.Utc);
            var referenceDate = new DateTime(2023, 6, 16, 0, 0, 0, DateTimeKind.Utc);

            var result = VehicleAgeValidator.IsWithinMaxAge(manufacturingDate, referenceDate);

            result.Should().BeTrue();
        }

        [Fact]
        public void IsWithinMaxAgeSixYearsReturnsFalse()
        {
            // Exactly 6 complete years means age exceeds MaxAgeYears (5)
            var manufacturingDate = new DateTime(2017, 6, 15, 0, 0, 0, DateTimeKind.Utc);
            var referenceDate = new DateTime(2023, 6, 15, 0, 0, 0, DateTimeKind.Utc);

            var result = VehicleAgeValidator.IsWithinMaxAge(manufacturingDate, referenceDate);

            result.Should().BeFalse();
        }

        [Fact]
        public void IsWithinMaxAgeFourYearsReturnsTrue()
        {
            var manufacturingDate = new DateTime(2019, 6, 15, 0, 0, 0, DateTimeKind.Utc);
            var referenceDate = new DateTime(2023, 6, 15, 0, 0, 0, DateTimeKind.Utc);

            var result = VehicleAgeValidator.IsWithinMaxAge(manufacturingDate, referenceDate);

            result.Should().BeTrue();
        }

        [Fact]
        public void CalculateAgeInYearsFutureManufacturingDateReturnsNegativeAge()
        {
            var manufacturingDate = new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc);
            var referenceDate = new DateTime(2023, 6, 15, 0, 0, 0, DateTimeKind.Utc);

            var age = VehicleAgeValidator.CalculateAgeInYears(manufacturingDate, referenceDate);

            age.Should().BeNegative();
        }
    }
}
