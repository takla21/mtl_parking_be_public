using AutoFixture;
using FluentAssertions;
using FluentAssertions.Execution;
using MTLParking.Backend.Business;
using MTLParking.Backend.ExternalApis;

namespace MTLParking.Backend.UnitTests;

public class StreetCoordinatesInformationShould
{
    [Fact]
    public void Extrapolate_Coordinates_For_A_Simple_Street()
    {
        // Arrange
        var fixture = new Fixture();

        // Data taken from ID_TRC = 1180400
        List<Coordinates> starterCoordinates = [
            new Coordinates(longitude: -73.57883192764004, latitude: 45.57039766454391),
            new Coordinates(longitude: -73.5789096931989, latitude:  45.57043078002481),
            new Coordinates(longitude : -73.58085743023123, latitude : 45.571032903838265),
            new Coordinates(longitude : -73.58095497622988, latitude : 45.57106186334257)
        ];
        var stepDistance = new Random().Next(1, 5);

        // Act
        var SUT = new StreetCoordinatesInformation(starterCoordinates, stepDistance, fixture.Create<bool>());
        var extrapolatedCoordinates = SUT.ExtrapolatedCoordinates;
        var extrapolatedCartesianCoordinates = SUT.ExtrapolatedCartesianCoordinates;

        // Assert
        using (new AssertionScope())
        {
            extrapolatedCartesianCoordinates.Count.Should().Be(extrapolatedCoordinates.Count());
            extrapolatedCoordinates.Should().ContainInOrder(starterCoordinates);

            for (var i = 0; i < extrapolatedCartesianCoordinates.Count - 1; i++)
            {
                var first = extrapolatedCartesianCoordinates[i];
                var second = extrapolatedCartesianCoordinates[i + 1];

                var vector = second.Substract(first);
                var distance = (int)vector.Magnitude();
                distance.Should().BeLessThanOrEqualTo(stepDistance);
            }
        }
    }

    [Fact]
    public void Extrapolate_Coordinates_For_A_More_Complex_Street()
    {
        // Arrange
        var fixture = new Fixture();

        // Data taken from ID_TRC = 1180403
        List<Coordinates> starterCoordinates = [
            new Coordinates(longitude : -73.57500148647696, latitude: 45.56921778117953),
            new Coordinates(longitude : -73.57496271747502, latitude: 45.56926201315091),
            new Coordinates(longitude : -73.5746303509845, latitude: 45.569644696712174),
            new Coordinates(longitude : -73.57461516300216, latitude: 45.569666754554284),
            new Coordinates(longitude : -73.57460748123252, latitude: 45.56969141745642),
            new Coordinates(longitude : -73.57460795197724, latitude: 45.56972759378952),
            new Coordinates(longitude : -73.57462384743668, latitude: 45.56976097056672),
            new Coordinates(longitude : -73.57466003348918, latitude: 45.56979505372334),
            new Coordinates(longitude : -73.57468477625392, latitude: 45.56980619659743),
            new Coordinates(longitude : -73.57473425503872, latitude : 45.56982371254688),
            new Coordinates(longitude : -73.57653170240422, latitude : 45.570383082343994),
            new Coordinates(longitude : -73.57661628248916, latitude : 45.57041487611628)
        ];
        var stepDistance = new Random().Next(1, 5);

        // Act
        var SUT = new StreetCoordinatesInformation(starterCoordinates, stepDistance, fixture.Create<bool>());
        var extrapolatedCoordinates = SUT.ExtrapolatedCoordinates;
        var extrapolatedCartesianCoordinates = SUT.ExtrapolatedCartesianCoordinates;

        // Assert
        using (new AssertionScope())
        {
            extrapolatedCartesianCoordinates.Count.Should().Be(extrapolatedCoordinates.Count());
            extrapolatedCoordinates.Should().ContainInOrder(starterCoordinates);

            for (var i = 0; i < extrapolatedCartesianCoordinates.Count - 1; i++)
            {
                var first = extrapolatedCartesianCoordinates[i];
                var second = extrapolatedCartesianCoordinates[i + 1];

                var vector = second.Substract(first);
                var distance = (int)vector.Magnitude();
                distance.Should().BeLessThanOrEqualTo(stepDistance);
            }
        }
    }
}
