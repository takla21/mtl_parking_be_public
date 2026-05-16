using FluentAssertions;
using MTLParking.Backend.Business;
using MTLParking.Backend.ExternalApis;

namespace MTLParking.Backend.UnitTests;

public class GeometryExtensionsShould
{
    private Coordinates _mtlCoordinates = new Coordinates(latitude: 45.508888, longitude: -73.561668);
    private Vector3 _mtlCartesianCoordinates = new Vector3(x: 1267081.54, y: -4294563.94, z: 4527327.74);

    [Fact]
    public void Convert_LatitudeLongitude_Coordinates_Into_Cartesian_Coordinates_Accurately()
    {
        // Arrange
        var SUT = _mtlCoordinates;

        // Act
        var result = SUT.ConvertLatLngToCartesian();

        // Assert
        result.X.Should().Be(_mtlCartesianCoordinates.X);
        result.Y.Should().Be(_mtlCartesianCoordinates.Y);
        result.Z.Should().Be(_mtlCartesianCoordinates.Z);
    }

    [Fact]
    public void Convert_Cartesian_Coordinates_Into_LatitudeLongitude_Coordinates_Accurately()
    {
        // Arrange
        var SUT = _mtlCartesianCoordinates;

        // Act
        var result = SUT.ConvertCartesianToLatLng();

        // Assert
        result.Latitude.Should().Be(_mtlCoordinates.Latitude);
        result.Longitude.Should().Be(_mtlCoordinates.Longitude);
    }

    [Fact]
    public void Convert_LatitudeLongitude_Back_And_Forth_Should_Still_Have_The_Same_Value()
    {
        // Arrange
        var SUT = _mtlCoordinates;

        // Act
        var intermediateResult = SUT.ConvertLatLngToCartesian();
        var result = intermediateResult.ConvertCartesianToLatLng();

        // Assert
        result.Latitude.Should().Be(_mtlCoordinates.Latitude);
        result.Longitude.Should().Be(_mtlCoordinates.Longitude);
    }

    [Fact]
    public void Convert_Cartesian_Back_And_Forth_Should_Still_Have_The_Same_Value()
    {
        // Arrange
        var SUT = _mtlCartesianCoordinates;

        // Act
        var intermediateResult = SUT.ConvertCartesianToLatLng();
        var result = intermediateResult.ConvertLatLngToCartesian();

        // Assert
        result.X.Should().Be(_mtlCartesianCoordinates.X);
        result.Y.Should().Be(_mtlCartesianCoordinates.Y);
        result.Z.Should().Be(_mtlCartesianCoordinates.Z);
    }
}
