using FluentAssertions;
using MTLParking.Backend.Business;
using MTLParking.Backend.Database;
using NSubstitute;

namespace MTLParking.Backend.UnitTests;

public class MobileVersionCheckServiceShould
{
    [Theory]
    [InlineData("1.0.0", "1.0.0", false, true)]
    [InlineData("1.0.0", "1.0.0", true, true)]
    [InlineData("1.0.0", "1.0.0", null, true)]
    [InlineData("1.0.0", "1.0.1", true, false)]
    [InlineData("1.0.0", "1.0.1", false, true)]
    [InlineData("1.0.0", "1.0.1", null, true)]
    [InlineData("1.0.1", "1.0.0", true, true)]
    [InlineData("1.0.1", "1.0.0", false, true)]
    [InlineData("1.0.1", "1.0.0", null, true)]
    public async Task Be_False_When_Version_In_Input_Is_Lower_Than_Applicable_Versions(string inputVersion, string minVersion, bool? isMinimalVersionApplicable, bool expectedResult)
    {
        // Arrange
        var versionRepositoryMock = Substitute.For<IMobileVersionRepository>();

        var mockedVersion = new MobileVersionModel()
        {
            Version = minVersion,
            StartDate = isMinimalVersionApplicable == null ? null
            : isMinimalVersionApplicable.Value ?
                DateTimeOffset.UtcNow.Subtract(TimeSpan.FromMinutes(30))
                : DateTimeOffset.UtcNow.Add(TimeSpan.FromMinutes(30)),
        };
        versionRepositoryMock.GetLatest(Arg.Any<CancellationToken>()).ReturnsForAnyArgs(Task.FromResult<IEnumerable<MobileVersionModel>>([mockedVersion]));

        var SUT = new MobileVersionCheckService(versionRepositoryMock);

        // Act
        var result = await SUT.IsVersionValid(CancellationToken.None, inputVersion);

        // Assert
        result.Should().Be(expectedResult);
    }
}
