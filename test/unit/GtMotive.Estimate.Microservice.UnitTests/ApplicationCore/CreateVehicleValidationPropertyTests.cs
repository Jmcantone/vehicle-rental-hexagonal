using System;
using System.Threading.Tasks;
using FsCheck;
using FsCheck.Xunit;
using GtMotive.Estimate.Microservice.ApplicationCore.UseCases.CreateVehicle;
using GtMotive.Estimate.Microservice.Domain;
using GtMotive.Estimate.Microservice.Domain.Interfaces;
using Moq;

namespace GtMotive.Estimate.Microservice.UnitTests.ApplicationCore
{
    /// <summary>
    /// Property-based tests for vehicle creation validation.
    /// </summary>
    public class CreateVehicleValidationPropertyTests
    {
        private readonly Mock<IVehicleRepository> _vehicleRepositoryMock;
        private readonly Mock<ICreateVehicleOutputPort> _outputPortMock;
        private readonly CreateVehicleUseCase _useCase;

        /// <summary>
        /// Initializes a new instance of the <see cref="CreateVehicleValidationPropertyTests"/> class.
        /// </summary>
        public CreateVehicleValidationPropertyTests()
        {
            _vehicleRepositoryMock = new Mock<IVehicleRepository>();
            _outputPortMock = new Mock<ICreateVehicleOutputPort>();
            _useCase = new CreateVehicleUseCase(_vehicleRepositoryMock.Object, _outputPortMock.Object);

            _vehicleRepositoryMock
                .Setup(r => r.GetByLicensePlateAsync(It.IsAny<string>()))
                .ReturnsAsync((Vehicle)null);
            _vehicleRepositoryMock
                .Setup(r => r.AddAsync(It.IsAny<Vehicle>()))
                .Returns(Task.CompletedTask);
        }

#pragma warning disable S2699 // Tests should include assertions - FsCheck Property return is the assertion
        /// <summary>
        /// For any combination where at least one required field (Brand, Model, LicensePlate)
        /// is null or empty or whitespace, BadRequestHandle is called.
        /// </summary>
        /// <returns>A property result.</returns>
        [Property(MaxTest = 100)]
        public Property RequiredFieldsMissingCallsBadRequestHandle()
        {
            var generator = CreateRequiredFieldsGenerator();

            return Prop.ForAll(generator.ToArbitrary(), tuple => VerifyBadRequestForRequiredFields(tuple));
        }

        /// <summary>
        /// For any combination where at least one text field (Brand, Model, LicensePlate)
        /// exceeds 50 characters, BadRequestHandle is called.
        /// </summary>
        /// <returns>A property result.</returns>
        [Property(MaxTest = 100)]
        public Property TextFieldExceedsMaxLengthCallsBadRequestHandle()
        {
            var generator = CreateOverLengthFieldsGenerator();

            return Prop.ForAll(generator.ToArbitrary(), tuple => VerifyBadRequestForOverLength(tuple));
        }
#pragma warning restore S2699

        private static Gen<Tuple<string, string, string>> CreateRequiredFieldsGenerator()
        {
            var invalidGen = Gen.OneOf(Gen.Constant((string)null), Gen.Constant(string.Empty), Gen.Constant("   "));
            var validGen = CreateValidFieldGen();

            var oneInvalid = invalidGen.SelectMany(inv => validGen.SelectMany(v1 => validGen.Select(v2 => Tuple.Create(inv, v1, v2))));
            var twoInvalid = invalidGen.SelectMany(i1 => invalidGen.SelectMany(i2 => validGen.Select(v => Tuple.Create(i1, i2, v))));
            var allInvalid = invalidGen.SelectMany(i1 => invalidGen.SelectMany(i2 => invalidGen.Select(i3 => Tuple.Create(i1, i2, i3))));
            var middleInvalid = validGen.SelectMany(v1 => invalidGen.SelectMany(inv => validGen.Select(v2 => Tuple.Create(v1, inv, v2))));
            var lastInvalid = validGen.SelectMany(v1 => validGen.SelectMany(v2 => invalidGen.Select(inv => Tuple.Create(v1, v2, inv))));

            return Gen.OneOf(oneInvalid, middleInvalid, lastInvalid, twoInvalid, allInvalid);
        }

        private static Gen<Tuple<string, string, string>> CreateOverLengthFieldsGenerator()
        {
            var overGen = CreateOverLengthFieldGen();
            var validGen = CreateValidFieldGen();

            var firstOver = overGen.SelectMany(o => validGen.SelectMany(v1 => validGen.Select(v2 => Tuple.Create(o, v1, v2))));
            var secondOver = validGen.SelectMany(v1 => overGen.SelectMany(o => validGen.Select(v2 => Tuple.Create(v1, o, v2))));
            var thirdOver = validGen.SelectMany(v1 => validGen.SelectMany(v2 => overGen.Select(o => Tuple.Create(v1, v2, o))));
            var allOver = overGen.SelectMany(o1 => overGen.SelectMany(o2 => overGen.Select(o3 => Tuple.Create(o1, o2, o3))));

            return Gen.OneOf(firstOver, secondOver, thirdOver, allOver);
        }

        private static Gen<string> CreateValidFieldGen()
        {
            return Gen.Choose(1, 50).SelectMany(len => Gen.ArrayOf(len, Gen.Elements('A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'X', 'Y', 'Z', '1', '2', '3', '4', '5')).Select(c => new string(c)));
        }

        private static Gen<string> CreateOverLengthFieldGen()
        {
            return Gen.Choose(51, 150).SelectMany(len => Gen.ArrayOf(len, Gen.Elements('A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'X', 'Y', 'Z', '1', '2', '3', '4', '5')).Select(c => new string(c)));
        }

        private bool VerifyBadRequestForRequiredFields(Tuple<string, string, string> tuple)
        {
            var input = new CreateVehicleInput(tuple.Item1, tuple.Item2, tuple.Item3, DateTime.UtcNow.AddYears(-1));
            _outputPortMock.Reset();
            _useCase.Execute(input).GetAwaiter().GetResult();

            return WasBadRequestHandleCalled();
        }

        private bool VerifyBadRequestForOverLength(Tuple<string, string, string> tuple)
        {
            var input = new CreateVehicleInput(tuple.Item1, tuple.Item2, tuple.Item3, DateTime.UtcNow.AddYears(-1));
            _outputPortMock.Reset();
            _useCase.Execute(input).GetAwaiter().GetResult();

            return WasBadRequestHandleCalled();
        }

        private bool WasBadRequestHandleCalled()
        {
            var invocations = _outputPortMock.Invocations;
            return invocations.Count > 0 &&
                   invocations[0].Method.Name == nameof(ICreateVehicleOutputPort.BadRequestHandle);
        }
    }
}
