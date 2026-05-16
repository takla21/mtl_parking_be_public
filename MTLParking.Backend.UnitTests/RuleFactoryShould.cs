using AutoFixture;
using FluentAssertions;
using MTLParking.Backend.Business;
using System;

namespace MTLParking.Backend.UnitTests;

public class RuleFactoryShould
{
    [Theory]
    [InlineData('g')]
    [InlineData('t')]
    [InlineData('w')]
    public void Return_Null_For_Unsupported_Code(char firstCharacter)
    {
        // Arrange
        var fixture = new Fixture();

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstCharacter + fixture.Create<string>())
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData('s', false)]
    [InlineData('a', false)]
    [InlineData('e', false)]
    [InlineData('p', true)]
    public void Generate_Rule_With_CanPark_To_True_Unless_If_It_Starts_With_Either_S_A_E(char firstCharacter, bool expectedCanPark)
    {
        // Arrange
        var fixture = new Fixture();

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstCharacter + fixture.Create<string>())
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();
        result.CanPark.Should().Be(expectedCanPark);
    }

    [Fact]
    public void Generate_Rule_With_IsOnlyDelivery_When_Containing_The_Letter_L()
    {
        // Arrange
        var fixture = new Fixture();

        char firstLetter;
        do
        {
            firstLetter = fixture.Create<char>();
        } while (firstLetter == 'g' || firstLetter == 't' || firstLetter == 'w'); // Ensure it's not any of the character being ignored.


        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstLetter + "l-" + fixture.Create<string>().Substring(0, 2)) // Generate a random string following this pattert {letter}l-{remaining string}
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();
        result.IsOnlyDelivery.Should().BeTrue();
    }

    [Theory]
    [InlineData("pa", null, true)]
    [InlineData("pa", "PARCOMETRE", true)]
    [InlineData("pa", "pArCoMeTrE", true)]
    [InlineData("pc", null, true)]
    [InlineData("pc", "PARCOMETRE", true)]
    [InlineData("pc", "pArCoMeTrE", true)]
    [InlineData("pr", null, true)]
    [InlineData("pr", "PARCOMETRE", true)]
    [InlineData("pr", "pArCoMeTrE", true)]
    [InlineData("xx", null, false)]
    [InlineData("xx", "PARCOMETRE", true)]
    [InlineData("xx", "pArCoMeTrE", true)]
    public void Generate_Rule_With_HaveToPay_To_True_Depending_On_Code_And_Description(string firstPartOfCode, string? description, bool expectedHaveToPay)
    {
        // Arrange
        var fixture = new Fixture();

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstPartOfCode + fixture.Create<string>())
            .With(x => x.Description, description ?? fixture.Create<string>())
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();
        result.HaveToPay.Should().Be(expectedHaveToPay);
    }

    [Theory]
    // Code that starts with'r'
    [InlineData("r", "taxi", true, true, false, false, false, false, false)]
    [InlineData("r", "Taxi", true, true, false, false, false, false, false)]
    [InlineData("r", "moto", true, false, true, false, false, false, false)]
    [InlineData("r", "Moto", true, false, true, false, false, false, false)]
    [InlineData("r", "bicyclette", true, false, false, true, false, false, false)]
    [InlineData("r", "Bicyclette", true, false, false, true, false, false, false)]
    [InlineData("r", "roulotte", true, false, false, false, true, false, false)]
    [InlineData("r", "Roulotte", true, false, false, false, true, false, false)]
    [InlineData("r", "electrique", true, false, false, false, false, true, false)]
    [InlineData("r", "Electrique", true, false, false, false, false, true, false)]
    [InlineData("r", "handicapes", true, false, false, false, false, false, true)]
    [InlineData("r", "Handicapes", true, false, false, false, false, false, true)]
    [InlineData("r", "taxi moto bicyclette roulotte electrique handicapes", true, true, true, true, true, true, true)]
    // Description with word seulement
    [InlineData("x", "seulement taxi", true, true, false, false, false, false, false)]
    [InlineData("x", "Seulement Taxi", true, true, false, false, false, false, false)]
    [InlineData("x", "seulement moto", true, false, true, false, false, false, false)]
    [InlineData("x", "Seulement Moto", true, false, true, false, false, false, false)]
    [InlineData("x", "seulement bicyclette", true, false, false, true, false, false, false)]
    [InlineData("x", "Seulement Bicyclette", true, false, false, true, false, false, false)]
    [InlineData("x", "seulement roulotte", true, false, false, false, true, false, false)]
    [InlineData("x", "Seulement Roulotte", true, false, false, false, true, false, false)]
    [InlineData("x", "seulement electrique", true, false, false, false, false, true, false)]
    [InlineData("x", "Seulement Electrique", true, false, false, false, false, true, false)]
    [InlineData("x", "seulement handicapes", true, false, false, false, false, false, true)]
    [InlineData("x", "Seulement Handicapes", true, false, false, false, false, false, true)]
    [InlineData("x", "seulement taxi moto bicyclette roulotte electrique handicapes", true, true, true, true, true, true, true)]
    // Description with word reserv(e)
    [InlineData("x", "reserv taxi", true, true, false, false, false, false, false)]
    [InlineData("x", "Reserv Taxi", true, true, false, false, false, false, false)]
    [InlineData("x", "reserv moto", true, false, true, false, false, false, false)]
    [InlineData("x", "Reserv Moto", true, false, true, false, false, false, false)]
    [InlineData("x", "reserv bicyclette", true, false, false, true, false, false, false)]
    [InlineData("x", "Reserv Bicyclette", true, false, false, true, false, false, false)]
    [InlineData("x", "reserv roulotte", true, false, false, false, true, false, false)]
    [InlineData("x", "Reserv Roulotte", true, false, false, false, true, false, false)]
    [InlineData("x", "reserv electrique", true, false, false, false, false, true, false)]
    [InlineData("x", "Reserv Electrique", true, false, false, false, false, true, false)]
    [InlineData("x", "reserv handicapes", true, false, false, false, false, false, true)]
    [InlineData("x", "Reserv Handicapes", true, false, false, false, false, false, true)]
    [InlineData("x", "reserv taxi moto bicyclette roulotte electrique handicapes", true, true, true, true, true, true, true)]
    [InlineData("x", "reserve taxi", true, true, false, false, false, false, false)]
    [InlineData("x", "Reserve Taxi", true, true, false, false, false, false, false)]
    [InlineData("x", "reserve moto", true, false, true, false, false, false, false)]
    [InlineData("x", "Reserve Moto", true, false, true, false, false, false, false)]
    [InlineData("x", "reserve bicyclette", true, false, false, true, false, false, false)]
    [InlineData("x", "Reserve Bicyclette", true, false, false, true, false, false, false)]
    [InlineData("x", "reserve roulotte", true, false, false, false, true, false, false)]
    [InlineData("x", "Reserve Roulotte", true, false, false, false, true, false, false)]
    [InlineData("x", "reserve electrique", true, false, false, false, false, true, false)]
    [InlineData("x", "Reserve Electrique", true, false, false, false, false, true, false)]
    [InlineData("x", "reserve handicapes", true, false, false, false, false, false, true)]
    [InlineData("x", "Reserve Handicapes", true, false, false, false, false, false, true)]
    [InlineData("x", "reserve taxi moto bicyclette roulotte electrique handicapes", true, true, true, true, true, true, true)]
    // All false
    [InlineData("x", null, false, false, false, false, false, false, false)]
    public void Generate_Rule_With_Exemptions_Depending_On_Code_And_Description(
        string firstPartOfCode,
        string? description,
        bool expectedHasExemptions,
        bool shouldContainTaxi,
        bool shouldContainMotorBike,
        bool shouldContainBike,
        bool shouldContainRV,
        bool shouldContainElectric,
        bool shouldContainHandicap)
    {
        // Arrange
        var fixture = new Fixture();

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstPartOfCode + fixture.Create<string>())
            .With(x => x.Description, description ?? fixture.Create<string>())
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();
        result.HasExemptions.Should().Be(expectedHasExemptions);

        if (expectedHasExemptions)
        {
            result.CanPark.Should().BeFalse();
            result.HasExemptions.Should().BeTrue();
            if (shouldContainTaxi)
            {
                result.ExcludedVehicleType.Should().Contain(ParkingExclusionType.Taxi);
            }
            if (shouldContainMotorBike)
            {
                result.ExcludedVehicleType.Should().Contain(ParkingExclusionType.MotorBike);
            }
            if (shouldContainBike)
            {
                result.ExcludedVehicleType.Should().Contain(ParkingExclusionType.Bike);
            }
            if (shouldContainRV)
            {
                result.ExcludedVehicleType.Should().Contain(ParkingExclusionType.RV);
            }
            if (shouldContainElectric)
            {
                result.ExcludedVehicleType.Should().Contain(ParkingExclusionType.Electric);
            }
            if (shouldContainHandicap)
            {
                result.ExcludedVehicleType.Should().Contain(ParkingExclusionType.Handicap);
            }
        }
    }

    [Theory]
    [InlineData("\\P 08h-09h LUN. JEU. 1 MARS AU 1 DEC.", 8, 0, 9, 0)]
    [InlineData("\\P 08h15-09h LUN. JEU. 1 MARS AU 1 DEC.", 8, 15, 9, 0)]
    [InlineData("\\P 08h-09h01 LUN. JEU. 1 MARS AU 1 DEC.", 8, 0, 9, 1)]
    [InlineData("\\P 08h15-09h01 LUN. JEU. 1 MARS AU 1 DEC.", 8, 15, 9, 1)]
    [InlineData("\\P 08h -09h LUN. JEU. 1 MARS AU 1 DEC.", 8, 0, 9, 0)]
    [InlineData("\\P 08h15- 09h LUN. JEU. 1 MARS AU 1 DEC.", 8, 15, 9, 0)]
    [InlineData("\\P 08h - 09h25 LUN. JEU. 1 MARS AU 1 DEC.", 8, 0, 9, 25)]
    [InlineData("\\P 08ha09h LUN. JEU. 1 MARS AU 1 DEC.", 8, 0, 9, 0)]
    [InlineData("\\P 08h15a09h LUN. JEU. 1 MARS AU 1 DEC.", 8, 15, 9, 0)]
    [InlineData("\\P 08ha09h25 LUN. JEU. 1 MARS AU 1 DEC.", 8, 0, 9, 25)]
    [InlineData("\\P 08h15a09h25 LUN. JEU. 1 MARS AU 1 DEC.", 8, 15, 9, 25)]
    [InlineData("\\P 08h15 a09h LUN. JEU. 1 MARS AU 1 DEC.", 8, 15, 9, 0)]
    [InlineData("\\P 08ha 09h25 LUN. JEU. 1 MARS AU 1 DEC.", 8, 0, 9, 25)]
    [InlineData("\\P 08h15 a 09h25 LUN. JEU. 1 MARS AU 1 DEC.", 8, 15, 9, 25)]
    [InlineData("\\P 08hà09h LUN. JEU. 1 MARS AU 1 DEC.", 8, 0, 9, 0)]
    [InlineData("\\P 08h15à09h LUN. JEU. 1 MARS AU 1 DEC.", 8, 15, 9, 0)]
    [InlineData("\\P 08hà09h25 LUN. JEU. 1 MARS AU 1 DEC.", 8, 0, 9, 25)]
    [InlineData("\\P 08h15à09h25 LUN. JEU. 1 MARS AU 1 DEC.", 8, 15, 9, 25)]
    [InlineData("\\P 08h15 à09h LUN. JEU. 1 MARS AU 1 DEC.", 8, 15, 9, 0)]
    [InlineData("\\P 08hà 09h25 LUN. JEU. 1 MARS AU 1 DEC.", 8, 0, 9, 25)]
    [InlineData("\\P 08h15 à 09h25 LUN. JEU. 1 MARS AU 1 DEC.", 8, 15, 9, 25)]
    [InlineData("\\P 08h@09h LUN. JEU. 1 MARS AU 1 DEC.", 8, 0, 9, 0)]
    [InlineData("\\P 08h15@09h LUN. JEU. 1 MARS AU 1 DEC.", 8, 15, 9, 0)]
    [InlineData("\\P 08h@09h25 LUN. JEU. 1 MARS AU 1 DEC.", 8, 0, 9, 25)]
    [InlineData("\\P 08h15@09h25 LUN. JEU. 1 MARS AU 1 DEC.", 8, 15, 9, 25)]
    [InlineData("\\P 08h15 @09h LUN. JEU. 1 MARS AU 1 DEC.", 8, 15, 9, 0)]
    [InlineData("\\P 08h@ 09h25 LUN. JEU. 1 MARS AU 1 DEC.", 8, 0, 9, 25)]
    [InlineData("\\P 08h15 @ 09h25 LUN. JEU. 1 MARS AU 1 DEC.", 8, 15, 9, 25)]
    public void Generate_Rule_With_Extracted_Single_Time(string description, int expectedStartHour, int expectedStartMinute, int expectedEndHour, int expectedEndMinute)
    {
        // Arrange
        var fixture = new Fixture();

        var canPark = fixture.Create<bool>();
        var firstLetter = canPark ? 'p' : 's';

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstLetter + fixture.Create<string>().Substring(0, 4))
            .With(x => x.Description, description)
            .Without(x => x.AdditionalSign) // Avoid introducing noise in test.
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();
        result.Times.Should().NotBeEmpty();

        var times = result.Times.First();
        times.Start.Hour.Should().Be(expectedStartHour);
        times.Start.Minute.Should().Be(expectedStartMinute);
        times.End.Hour.Should().Be(expectedEndHour);
        times.End.Minute.Should().Be(expectedEndMinute);
    }

    [Fact]
    public void Generate_Rule_With_Extracted_Times()
    {
        // Arrange
        var fixture = new Fixture();

        var canPark = fixture.Create<bool>();
        var firstLetter = canPark ? 'p' : 's';

        var description = "07h30-9h ET 14h30-16h30";

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstLetter + fixture.Create<string>().Substring(0, 4))
            .With(x => x.Description, description)
            .Without(x => x.AdditionalSign) // Avoid introducing noise in test.
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();
        result.Times.Should().NotBeEmpty();

        var times = result.Times.ToList();
        times[0].Start.Hour.Should().Be(7);
        times[0].Start.Minute.Should().Be(30);
        times[0].End.Hour.Should().Be(9);
        times[0].End.Minute.Should().Be(0);
        times[1].Start.Hour.Should().Be(14);
        times[1].Start.Minute.Should().Be(30);
        times[1].End.Hour.Should().Be(16);
        times[1].End.Minute.Should().Be(30);
    }

    [Theory]
    [InlineData("ecole", true)]
    [InlineData("Ecole", true)]
    [InlineData("école", true)]
    [InlineData("ÉCOLE", true)]
    [InlineData("classe", true)]
    [InlineData("Classe", true)]
    [InlineData("jrs classe", true)]
    [InlineData("jours classe", true)]
    [InlineData("jours ecole", true)]
    [InlineData("jrs ecole", true)]
    [InlineData("nope", false)]
    public void Generate_Rule_With_Days_From_1st_September_Until_1st_July_When_School_In_Description(string keyword, bool expectedSchoolDays)
    {
        // Arrange
        var fixture = new Fixture();

        var canPark = fixture.Create<bool>();
        var firstLetter = canPark ? 'p' : 's';

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstLetter + fixture.Create<string>().Substring(0, 4))
            .With(x => x.Description, keyword)
            .Without(x => x.AdditionalSign) // Avoid introducing noise in test.
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();
        result.IsSchoolDays.Should().Be(expectedSchoolDays);

        if (expectedSchoolDays)
        {
            result.StartDate.Should().NotBeNull();
            result.EndDate.Should().NotBeNull();

            result.StartDate.Month.Should().Be(9);
            result.StartDate.Day.Should().Be(1);
            result.EndDate.Month.Should().Be(7);
            result.EndDate.Day.Should().Be(1);
        }
    }

    [Theory]
    [InlineData("\\P 08h-09h LUN. 1 MARS AU 1 DEC.", Business.DayOfWeek.Monday)]
    [InlineData("\\P 08h-09h lun. 1 MARS AU 1 DEC.", Business.DayOfWeek.Monday)]
    [InlineData("\\P 08h-09h LUN 1 MARS AU 1 DEC.", Business.DayOfWeek.Monday)]
    [InlineData("\\P 08h-09h lun 1 MARS AU 1 DEC.", Business.DayOfWeek.Monday)]
    [InlineData("\\P 08h-09h lundi 1 MARS AU 1 DEC.", Business.DayOfWeek.Monday)]
    [InlineData("\\P 08h-09h LUNDI 1 MARS AU 1 DEC.", Business.DayOfWeek.Monday)]
    [InlineData("\\P 08h-09h MAR. 1 MARS AU 1 DEC.", Business.DayOfWeek.Tuesday)]
    [InlineData("\\P 08h-09h mar. 1 MARS AU 1 DEC.", Business.DayOfWeek.Tuesday)]
    [InlineData("\\P 08h-09h MAR 1 MARS AU 1 DEC.", Business.DayOfWeek.Tuesday)]
    [InlineData("\\P 08h-09h mar 1 MARS AU 1 DEC.", Business.DayOfWeek.Tuesday)]
    [InlineData("\\P 08h-09h MARDI 1 MARS AU 1 DEC.", Business.DayOfWeek.Tuesday)]
    [InlineData("\\P 08h-09h mardi 1 MARS AU 1 DEC.", Business.DayOfWeek.Tuesday)]
    [InlineData("\\P 08h-09h MER. 1 MARS AU 1 DEC.", Business.DayOfWeek.Wednesday)]
    [InlineData("\\P 08h-09h mer. 1 MARS AU 1 DEC.", Business.DayOfWeek.Wednesday)]
    [InlineData("\\P 08h-09h MER 1 MARS AU 1 DEC.", Business.DayOfWeek.Wednesday)]
    [InlineData("\\P 08h-09h mer 1 MARS AU 1 DEC.", Business.DayOfWeek.Wednesday)]
    [InlineData("\\P 08h-09h mercredi 1 MARS AU 1 DEC.", Business.DayOfWeek.Wednesday)]
    [InlineData("\\P 08h-09h MERCREDI 1 MARS AU 1 DEC.", Business.DayOfWeek.Wednesday)]
    [InlineData("\\P 08h-09h JEU. 1 MARS AU 1 DEC.", Business.DayOfWeek.Thursday)]
    [InlineData("\\P 08h-09h jeu. 1 MARS AU 1 DEC.", Business.DayOfWeek.Thursday)]
    [InlineData("\\P 08h-09h JEU 1 MARS AU 1 DEC.", Business.DayOfWeek.Thursday)]
    [InlineData("\\P 08h-09h jeu 1 MARS AU 1 DEC.", Business.DayOfWeek.Thursday)]
    [InlineData("\\P 08h-09h jeudi 1 MARS AU 1 DEC.", Business.DayOfWeek.Thursday)]
    [InlineData("\\P 08h-09h JEUDI 1 MARS AU 1 DEC.", Business.DayOfWeek.Thursday)]
    [InlineData("\\P 08h-09h VEN. 1 MARS AU 1 DEC.", Business.DayOfWeek.Friday)]
    [InlineData("\\P 08h-09h ven. 1 MARS AU 1 DEC.", Business.DayOfWeek.Friday)]
    [InlineData("\\P 08h-09h VEN 1 MARS AU 1 DEC.", Business.DayOfWeek.Friday)]
    [InlineData("\\P 08h-09h ven 1 MARS AU 1 DEC.", Business.DayOfWeek.Friday)]
    [InlineData("\\P 08h-09h vendredi 1 MARS AU 1 DEC.", Business.DayOfWeek.Friday)]
    [InlineData("\\P 08h-09h VENDREDI 1 MARS AU 1 DEC.", Business.DayOfWeek.Friday)]
    [InlineData("\\P 08h-09h SAM. 1 MARS AU 1 DEC.", Business.DayOfWeek.Saturday)]
    [InlineData("\\P 08h-09h sam. 1 MARS AU 1 DEC.", Business.DayOfWeek.Saturday)]
    [InlineData("\\P 08h-09h SAM 1 MARS AU 1 DEC.", Business.DayOfWeek.Saturday)]
    [InlineData("\\P 08h-09h sam 1 MARS AU 1 DEC.", Business.DayOfWeek.Saturday)]
    [InlineData("\\P 08h-09h samedi 1 MARS AU 1 DEC.", Business.DayOfWeek.Saturday)]
    [InlineData("\\P 08h-09h SAMEDI 1 MARS AU 1 DEC.", Business.DayOfWeek.Saturday)]
    [InlineData("\\P 08h-09h DIM. 1 MARS AU 1 DEC.", Business.DayOfWeek.Sunday)]
    [InlineData("\\P 08h-09h dim. 1 MARS AU 1 DEC.", Business.DayOfWeek.Sunday)]
    [InlineData("\\P 08h-09h DIM 1 MARS AU 1 DEC.", Business.DayOfWeek.Sunday)]
    [InlineData("\\P 08h-09h dim 1 MARS AU 1 DEC.", Business.DayOfWeek.Sunday)]
    [InlineData("\\P 08h-09h dimanche 1 MARS AU 1 DEC.", Business.DayOfWeek.Sunday)]
    [InlineData("\\P 08h-09h DIMANCHE 1 MARS AU 1 DEC.", Business.DayOfWeek.Sunday)]
    public void Generate_Rule_With_Extracted_One_DayOfWeeks(string description, Business.DayOfWeek expectedDayOfWeek)
    {
        // Arrange
        var fixture = new Fixture();

        var canPark = fixture.Create<bool>();
        var firstLetter = canPark ? 'p' : 's';

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstLetter + fixture.Create<string>().Substring(0, 4))
            .With(x => x.Description, description)
            .Without(x => x.AdditionalSign) // Avoid introducing noise in test.
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();
        result.DayOfWeekApplied.Should().NotBeEmpty();
        result.DayOfWeekApplied.Should().OnlyContain(x => x == expectedDayOfWeek);
    }

    [Theory]
    [InlineData("\\P 02h 07h-22h SAMEDI ET DIMANCHE", Business.DayOfWeek.Saturday, Business.DayOfWeek.Sunday)]
    [InlineData("\\P 02h 07h-22h mar ET JEUDI", Business.DayOfWeek.Tuesday, Business.DayOfWeek.Thursday)]
    [InlineData("\\P 02h 07h-22h lun. ET vendredi", Business.DayOfWeek.Monday, Business.DayOfWeek.Friday)]
    [InlineData("\\P 02h 07h-22h mer. dim", Business.DayOfWeek.Wednesday, Business.DayOfWeek.Sunday)]
    [InlineData("\\P 02h 07h-22h jeu mardi", Business.DayOfWeek.Thursday, Business.DayOfWeek.Tuesday)]
    public void Generate_Rule_With_Extracted_Multiple_DayOfWeeks(string description, Business.DayOfWeek firstDayOfWeek, Business.DayOfWeek secondDayOfWeek)
    {
        // Arrange
        var fixture = new Fixture();

        var canPark = fixture.Create<bool>();
        var firstLetter = canPark ? 'p' : 's';

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstLetter + fixture.Create<string>().Substring(0, 4))
            .With(x => x.Description, description)
            .Without(x => x.AdditionalSign) // Avoid introducing noise in test.
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();
        result.DayOfWeekApplied!.Count().Should().Be(2);
        result.DayOfWeekApplied.Should().Contain(firstDayOfWeek);
        result.DayOfWeekApplied.Should().Contain(secondDayOfWeek);
    }

    [Theory]
    [InlineData("\\P 02h 07h-22h lun. a ven", Business.DayOfWeek.Monday, Business.DayOfWeek.Friday)]
    [InlineData("\\P 02h 07h-22h jeudi A ven", Business.DayOfWeek.Thursday, Business.DayOfWeek.Friday)]
    [InlineData("\\P 02h 07h-22h mardi à JEU", Business.DayOfWeek.Tuesday, Business.DayOfWeek.Thursday)]
    [InlineData("\\P 02h 07h-22h Mar. À Sam", Business.DayOfWeek.Tuesday, Business.DayOfWeek.Saturday)]
    [InlineData("\\P 02h 07h-22h vendredi AU samedi", Business.DayOfWeek.Friday, Business.DayOfWeek.Saturday)]
    [InlineData("\\P 02h 07h-22h vendredi au DIM.", Business.DayOfWeek.Friday, Business.DayOfWeek.Sunday)]
    public void Generate_Rule_With_Extracted_Range_DayOfWeeks(string description, Business.DayOfWeek startDayOfWeek, Business.DayOfWeek endDayOfWeek)
    {
        // Arrange
        var fixture = new Fixture();

        var canPark = fixture.Create<bool>();
        var firstLetter = canPark ? 'p' : 's';

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstLetter + fixture.Create<string>().Substring(0, 4))
            .With(x => x.Description, description)
            .Without(x => x.AdditionalSign) // Avoid introducing noise in test.
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();
        result.DayOfWeekApplied!.Count().Should().Be(endDayOfWeek - startDayOfWeek + 1);
        result.DayOfWeekApplied.Should().Contain(startDayOfWeek);
        result.DayOfWeekApplied.Should().Contain(endDayOfWeek);
        for (var i = (int)startDayOfWeek; i < (int)endDayOfWeek; i++)
        {
            result.DayOfWeekApplied.Should().Contain((Business.DayOfWeek)i);
        }
    }

    [Theory]
    [InlineData("\\P 08h-09h LUN. 1 jan", 1, 1)]
    [InlineData("\\P 08h-09h LUN. 10 JAN.", 1, 10)]
    [InlineData("\\P 08h-09h LUN. 5 fev", 2, 5)]
    [InlineData("\\P 08h-09h LUN. 11 FEV", 2, 11)]
    [InlineData("\\P 08h-09h LUN. 14 fév.", 2, 14)]
    [InlineData("\\P 08h-09h LUN. 29 FÉV", 2, 29)]
    [InlineData("\\P 08h-09h LUN. 3 mars", 3, 3)]
    [InlineData("\\P 08h-09h LUN. 21 mars", 3, 21)]
    [InlineData("\\P 08h-09h LUN. 30 avril", 4, 30)]
    [InlineData("\\P 08h-09h LUN. 2 AVRIL", 4, 2)]
    [InlineData("\\P 08h-09h LUN. 6 mai", 5, 6)]
    [InlineData("\\P 08h-09h LUN. 12 MAI", 5, 12)]
    [InlineData("\\P 08h-09h LUN. 7 JUIN", 6, 7)]
    [InlineData("\\P 08h-09h LUN. 24 juin", 6, 24)]
    [InlineData("\\P 08h-09h LUN. 8 juil.", 7, 8)]
    [InlineData("\\P 08h-09h LUN. 13 JUIL", 7, 13)]
    [InlineData("\\P 08h-09h LUN. 7 août", 8, 7)]
    [InlineData("\\P 08h-09h LUN. 17 AOÛT", 8, 17)]
    [InlineData("\\P 08h-09h LUN. 9 aout", 8, 9)]
    [InlineData("\\P 08h-09h LUN. 25 AOUT", 8, 25)]
    [InlineData("\\P 08h-09h LUN. 16 sept", 9, 16)]
    [InlineData("\\P 08h-09h LUN. 28 SEPT.", 9, 28)]
    [InlineData("\\P 08h-09h LUN. 12 oct.", 10, 12)]
    [InlineData("\\P 08h-09h LUN. 31 OCT", 10, 31)]
    [InlineData("\\P 08h-09h LUN. 19 nov.", 11, 19)]
    [InlineData("\\P 08h-09h LUN. 24 novembre", 11, 24)]
    [InlineData("\\P 08h-09h LUN. 22 NOV", 11, 22)]
    [InlineData("\\P 08h-09h LUN. 25 dec.", 12, 25)]
    [InlineData("\\P 08h-09h LUN. 25 DEC", 12, 25)]
    [InlineData("\\P 08h-09h LUN. 24 déc.", 12, 24)]
    [InlineData("\\P 08h-09h LUN. 24 DÉC", 12, 24)]
    public void Generate_Rule_With_Extracted_Single_Date(string description, int expectedMonth, int expectedDay)
    {
        // Arrange
        var fixture = new Fixture();

        var canPark = fixture.Create<bool>();
        var firstLetter = canPark ? 'p' : 's';

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstLetter + fixture.Create<string>().Substring(0, 4))
            .With(x => x.Description, description)
            .Without(x => x.AdditionalSign) // Avoid introducing noise in test.
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();
        result.StartDate.Should().NotBeNull();
        result.EndDate.Should().BeNull();

        result.StartDate.Month.Should().Be(expectedMonth);
        result.StartDate.Day.Should().Be(expectedDay);
    }

    [Theory]
    [InlineData("\\P 13h30-15h30 MERCREDI 10 AVRIL AU 19 DEC.", 4, 10, 12, 19)]
    [InlineData("\\P 13h30-15h30 MERCREDI mai a DEC.", 5, 1, 12, 1)]
    public void Generate_Rule_With_Extracted_Range_Date(string description, int expectedStartMonth, int expectedStartDay, int expectedEndMonth, int expectedEndDay)
    {
        // Arrange
        var fixture = new Fixture();

        var canPark = fixture.Create<bool>();
        var firstLetter = canPark ? 'p' : 's';

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstLetter + fixture.Create<string>().Substring(0, 4))
            .With(x => x.Description, description)
            .Without(x => x.AdditionalSign) // Avoid introducing noise in test.
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();
        result.StartDate.Should().NotBeNull();
        result.EndDate.Should().NotBeNull();

        result.StartDate.Month.Should().Be(expectedStartMonth);
        result.StartDate.Day.Should().Be(expectedStartDay);
        result.EndDate.Month.Should().Be(expectedEndMonth);
        result.EndDate.Day.Should().Be(expectedEndDay);
    }

    [Theory]
    [InlineData("\\P 08h-09h LUN. 6 mai", true)]
    [InlineData("\\P 08h-09h LUN. 6 mai", false)]
    public void Generate_Rule_Without_Extracted_Date_When_Code_Ends_With_Tx(string description, bool shouldApplyAllTime)
    {
        // Arrange
        var fixture = new Fixture();

        var canPark = fixture.Create<bool>();
        var firstLetter = canPark ? 'p' : 's';

        var lastLetter = fixture.Create<char>();

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstLetter + fixture.Create<string>().Substring(0, 4) + (shouldApplyAllTime ? 't' : 'z') + lastLetter)
            .With(x => x.Description, description)
            .Without(x => x.AdditionalSign) // Avoid introducing noise in test.
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();
        if (shouldApplyAllTime)
        {
            result.StartDate.Should().BeNull();
        }
        else
        {
            result.StartDate.Should().NotBeNull();
        }
    }

    [Theory]
    [InlineData("P 15 min 07h-09 ET 15h-18h LUN A VEN SEPT. A JUIN", 15)]
    [InlineData("P30 min 07h-09 ET 15h-18h LUN A VEN SEPT. A JUIN", 30)]
    [InlineData("P45min 07h-09 ET 15h-18h LUN A VEN SEPT. A JUIN", 45)]
    [InlineData("P 5min 07h-09 ET 15h-18h LUN A VEN SEPT. A JUIN", 5)]
    [InlineData("P 1h 8h - 22h", 60)]
    [InlineData("P2h 8h - 22h", 60 * 2)]
    [InlineData("P4h8h - 22h", 60 * 4)]
    [InlineData("P 3h8h - 22h", 60 * 3)]
    public void Generate_Rule_With_Parking_Limiting_Time_Extracted(string description, int expectedMinutes)
    {
        // Arrange
        var fixture = new Fixture();

        var canPark = fixture.Create<bool>();
        var firstLetter = canPark ? 'p' : 's';

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstLetter + fixture.Create<string>().Substring(0, 4))
            .With(x => x.Description, description)
            .Without(x => x.AdditionalSign) // Avoid introducing noise in test.
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();
        result.MaxTimeToStay.Should().Be(TimeSpan.FromMinutes(expectedMinutes));
    }

    [Theory]
    [InlineData("px-ph", true)]
    [InlineData("PX-PH", true)]
    [InlineData("xx-xx", false)]
    public void Generate_Rule_With_HasProhibitedPeriods_To_True_When_AdditionalSign_Has_Specific_Code(string additionalCode, bool expected)
    {
        // Arrange
        var fixture = new Fixture();

        var canPark = fixture.Create<bool>();
        var firstLetter = canPark ? 'p' : 's';

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstLetter + fixture.Create<string>().Substring(0, 4))
            .With(x => x.AdditionalSign, fixture.Build<AdditionalParkingSign>().With(x => x.Code, additionalCode).Create())
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();
        result.HasProhibitedPeriods.Should().Be(expected);
    }

    [Theory]
    [InlineData("seulement taxi", ParkingExclusionType.Taxi)]
    [InlineData("SEULEMENT BICYCLETTE", ParkingExclusionType.Bike)]
    [InlineData("EXCEPTE HANDICAPES", ParkingExclusionType.Handicap)]
    [InlineData("excepte electrique", ParkingExclusionType.Electric)]
    [InlineData("reserv MOTO", ParkingExclusionType.MotorBike)]
    [InlineData("RESERV roulotte", ParkingExclusionType.RV)]
    public void Generate_Rule_With_AdditionalSign_ExemptionRules(string description, ParkingExclusionType expected)
    {
        // Arrange
        var fixture = new Fixture();

        var canPark = fixture.Create<bool>();
        var firstLetter = canPark ? 'p' : 's';

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstLetter + fixture.Create<string>().Substring(0, 4))
            .With(x => x.AdditionalSign, fixture.Build<AdditionalParkingSign>().With(x => x.Description, description).Create())
            .Without(x => x.AdditionalSign) // Avoid introducing noise in test.
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();
        result.HasExemptions.Should().Be(true);
        result.ExcludedVehicleType.Should().Contain(expected);
    }

    [Fact]
    public void Generate_Rule_With_AdditionalSign_Description()
    {
        // Arrange
        var fixture = new Fixture();

        var canPark = fixture.Create<bool>();
        var firstLetter = canPark ? 'p' : 's';

        var description = "\\P 08h30-11h30 MER. 1 AVRIL AU 1 DEC.";

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstLetter + fixture.Create<string>().Substring(0, 4))
            .With(x => x.AdditionalSign, fixture.Build<AdditionalParkingSign>().With(x => x.Description, description).Create())
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();

        result.StartDate!.Month.Should().Be(4);
        result.StartDate.Day.Should().Be(1);
        result.EndDate!.Month.Should().Be(12);
        result.EndDate.Day.Should().Be(1);

        var times = result.Times!.First();
        times.Start.Hour.Should().Be(8);
        times.Start.Minute.Should().Be(30);
        times.End.Hour.Should().Be(11);
        times.End.Minute.Should().Be(30);
    }

    [Fact]
    public void Generate_Rule_With_AdditionalSign_TimeLimit()
    {
        // Arrange
        var fixture = new Fixture();

        var canPark = fixture.Create<bool>();
        var firstLetter = canPark ? 'p' : 's';

        var description = "P 2h 8h - 22h";

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, firstLetter + fixture.Create<string>().Substring(0, 4))
            .With(x => x.AdditionalSign, fixture.Build<AdditionalParkingSign>().With(x => x.Description, description).Create())
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();
        result.MaxTimeToStay.Should().Be(TimeSpan.FromHours(2));
    }

    [Fact]
    public void Generate_Rule_With_DeliveryOnly_And_With_Exemption()
    {
        // Arrange
        var fixture = new Fixture();

        var parkingSign = fixture.Build<ParkingSign>()
            .With(x => x.Code, "SL-TT")
            .With(x => x.Description, "\\P LIVRAISON SEULEMENT EN TOUT TEMPS")
            .Without(x => x.AdditionalSign) // Avoid introducing noise in test.
            .Create();

        var SUT = new RuleFactory();

        // Act
        var result = SUT.Create(parkingSign);

        // Assert
        result.Should().NotBeNull();
        result.CanPark.Should().BeFalse();
        result.IsOnlyDelivery.Should().BeTrue();
    }
}
