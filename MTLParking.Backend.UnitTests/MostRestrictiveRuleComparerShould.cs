using AutoFixture;
using FluentAssertions;
using MTLParking.Backend.Business;

namespace MTLParking.Backend.UnitTests;

public class MostRestrictiveRuleComparerShould
{
    private Fixture _fixture = new Fixture();

    public MostRestrictiveRuleComparerShould()
    {
        _fixture = new Fixture();

        _fixture.Customize<DateOnly>(o => o.FromFactory((DateTime dt) => DateOnly.FromDateTime(dt)));
        _fixture.Customize<TimeOnly>(o => o.FromFactory((DateTime dt) => TimeOnly.FromDateTime(dt)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Have_CanPark_To_False_Always_Be_More_Restrictive_Than_The_One_With_True(bool shouldTrueBeFirst)
    {
        // Arrange
        var noParkingRule = _fixture.Build<Rule>()
            .With(x => x.CanPark, false)
            .Create();
        var parkingRule = _fixture.Build<Rule>()
            .With(x => x.CanPark, true)
            .Create();

        List<Rule> rules = new List<Rule>();
        rules.Add(shouldTrueBeFirst ? parkingRule : noParkingRule);
        rules.Add(shouldTrueBeFirst ? noParkingRule : parkingRule);

        // Act
        var results = rules.OrderBy(x => x, new MostRestrictiveRuleComparer()).ToList();

        // Assert
        results[0].CanPark.Should().BeFalse();
        results[1].CanPark.Should().BeTrue();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Not_Have_Null_In_First(bool shouldNullBeFirst)
    {
        // Arrange
        var parkingRule = _fixture.Create<Rule>();

        List<Rule?> rules = new List<Rule?>();
        rules.Add(shouldNullBeFirst ? null : parkingRule);
        rules.Add(shouldNullBeFirst ? parkingRule : null);

        // Act
        var results = rules.OrderBy(x => x, new MostRestrictiveRuleComparer()).ToList();

        // Assert
        results[0].Should().NotBeNull();
        results[1].Should().BeNull();
    }

    [Theory]
    // Can park
    // Distinct by HasExemptions (first has exempts)
    [InlineData(true, true, false, true, true, true)]
    [InlineData(true, true, false, true, false, true)]
    [InlineData(true, true, false, false, false, true)]
    [InlineData(true, true, false, false, true, true)]
    // Distinct by HasExemptions (second has exempts)
    [InlineData(true, false, true, true, true, false)]
    [InlineData(true, false, true, true, false, false)]
    [InlineData(true, false, true, false, false, false)]
    [InlineData(true, false, true, false, true, false)]
    // Distinct by Delivery only (only the first rule)
    [InlineData(true, false, false, true, false, true)]
    [InlineData(true, true, true, true, false, true)]
    // Distinct by Delivery only (only the second rule)
    [InlineData(true, false, false, false, true, false)]
    [InlineData(true, true, true, false, true, false)]
    // Cannot park
    // Distinct by HasExemptions (first has exempts)
    [InlineData(false, true, false, true, true, false)]
    [InlineData(false, true, false, true, false, false)]
    [InlineData(false, true, false, false, false, false)]
    [InlineData(false, true, false, false, true, false)]
    // Distinct by HasExemptions (second has exempts)
    [InlineData(false, false, true, true, true, true)]
    [InlineData(false, false, true, true, false, true)]
    [InlineData(false, false, true, false, false, true)]
    [InlineData(false, false, true, false, true, true)]
    // Distinct by Delivery only (only the first rule)
    [InlineData(false, false, false, true, false, false)]
    [InlineData(false, true, true, true, false, false)]
    // Distinct by Delivery only (only the second rule)
    [InlineData(false, false, false, false, true, true)]
    [InlineData(false, true, true, false, true, true)]
    public void Have_The_Rule_With_Exemptions_Be_More_Restrictive_If_CanPark_Is_True(bool canPark, bool isFirstHaveExemptions, bool isSecondHaveExemptions, bool isFirstDeliveryOnly, bool isSecondDeliveryOnly, bool shouldFirstBeStillFirst)
    {
        // Arrange
        var firstParkingBuilder = _fixture.Build<Rule>()
            .With(x => x.CanPark, canPark)
            .With(x => x.HasExemptions, isFirstHaveExemptions)
            .With(x => x.IsOnlyDelivery, isFirstDeliveryOnly);

        var secondParkingBuilder = _fixture.Build<Rule>()
            .With(x => x.CanPark, canPark)
            .With(x => x.HasExemptions, isSecondHaveExemptions)
            .With(x => x.IsOnlyDelivery, isSecondDeliveryOnly);

        if (!canPark)
        {
            firstParkingBuilder = firstParkingBuilder
                .With(x => x.DayOfWeekApplied, default(IEnumerable<Business.DayOfWeek>?))
                .With(x => x.StartDate, default(RuleDate?))
                .With(x => x.EndDate, default(RuleDate?))
                .With(x => x.Times, default(IEnumerable<RulesTimes>?))
                .With(x => x.MaxTimeToStay, default(TimeSpan?));

            secondParkingBuilder = secondParkingBuilder
                .With(x => x.DayOfWeekApplied, default(IEnumerable<Business.DayOfWeek>?))
                .With(x => x.StartDate, default(RuleDate?))
                .With(x => x.EndDate, default(RuleDate?))
                .With(x => x.Times, default(IEnumerable<RulesTimes>?))
                .With(x => x.MaxTimeToStay, default(TimeSpan?));
        }

        List<Rule> rules = new List<Rule>();
        rules.Add(firstParkingBuilder.Create());
        rules.Add(secondParkingBuilder.Create());

        // Act
        var results = rules.OrderBy(x => x, new MostRestrictiveRuleComparer()).ToList();

        // Assert
        results[0].Should().Be(shouldFirstBeStillFirst ? rules[0] : rules[1]);
        results[1].Should().Be(shouldFirstBeStillFirst ? rules[1] : rules[0]);
    }

    [Theory]
    // Distinct isFirstMaxTimeDifferenceBigger (First is bigger)
    [InlineData(true, true, true, true, false)]
    [InlineData(true, true, true, false, false)]
    [InlineData(true, true, true, null, false)]
    [InlineData(true, true, false, true, false)]
    [InlineData(true, true, false, false, false)]
    [InlineData(true, true, false, null, false)]
    [InlineData(true, true, null, true, false)]
    [InlineData(true, true, null, false, false)]
    [InlineData(true, true, null, null, false)]
    [InlineData(true, false, true, true, false)]
    [InlineData(true, false, true, false, false)]
    [InlineData(true, false, true, null, false)]
    [InlineData(true, false, false, true, false)]
    [InlineData(true, false, false, false, false)]
    [InlineData(true, false, false, null, false)]
    [InlineData(true, false, null, true, false)]
    [InlineData(true, false, null, false, false)]
    [InlineData(true, false, null, null, false)]
    [InlineData(true, null, true, true, false)]
    [InlineData(true, null, true, false, false)]
    [InlineData(true, null, true, null, false)]
    [InlineData(true, null, false, true, false)]
    [InlineData(true, null, false, false, false)]
    [InlineData(true, null, false, null, false)]
    [InlineData(true, null, null, true, false)]
    [InlineData(true, null, null, false, false)]
    [InlineData(true, null, null, null, false)]
    // Distinct isFirstMaxTimeDifferenceBigger (Second is bigger)
    [InlineData(false, true, true, true, true)]
    [InlineData(false, true, true, false, true)]
    [InlineData(false, true, true, null, true)]
    [InlineData(false, true, false, true, true)]
    [InlineData(false, true, false, false, true)]
    [InlineData(false, true, false, null, true)]
    [InlineData(false, true, null, true, true)]
    [InlineData(false, true, null, false, true)]
    [InlineData(false, true, null, null, true)]
    [InlineData(false, false, true, true, true)]
    [InlineData(false, false, true, false, true)]
    [InlineData(false, false, true, null, true)]
    [InlineData(false, false, false, true, true)]
    [InlineData(false, false, false, false, true)]
    [InlineData(false, false, false, null, true)]
    [InlineData(false, false, null, true, true)]
    [InlineData(false, false, null, false, true)]
    [InlineData(false, false, null, null, true)]
    [InlineData(false, null, true, true, true)]
    [InlineData(false, null, true, false, true)]
    [InlineData(false, null, true, null, true)]
    [InlineData(false, null, false, true, true)]
    [InlineData(false, null, false, false, true)]
    [InlineData(false, null, false, null, true)]
    [InlineData(false, null, null, true, true)]
    [InlineData(false, null, null, false, true)]
    [InlineData(false, null, null, null, true)]
    // Distinct isFirstTimeDifferenceBigger (First is bigger)
    [InlineData(null, true, true, true, false)]
    [InlineData(null, true, true, false, false)]
    [InlineData(null, true, true, null, false)]
    [InlineData(null, true, false, true, false)]
    [InlineData(null, true, false, false, false)]
    [InlineData(null, true, false, null, false)]
    [InlineData(null, true, null, true, false)]
    [InlineData(null, true, null, false, false)]
    [InlineData(null, true, null, null, false)]
    // Distinct isFirstTimeDifferenceBigger (Second is bigger)
    [InlineData(null, false, true, true, true)]
    [InlineData(null, false, true, false, true)]
    [InlineData(null, false, true, null, true)]
    [InlineData(null, false, false, true, true)]
    [InlineData(null, false, false, false, true)]
    [InlineData(null, false, false, null, true)]
    [InlineData(null, false, null, true, true)]
    [InlineData(null, false, null, false, true)]
    [InlineData(null, false, null, null, true)]
    // Distinct isFirstDayOfWeekBigger progression (First is bigger)
    [InlineData(null, null, true, true, false)]
    [InlineData(null, null, true, false, false)]
    [InlineData(null, null, true, null, false)]
    // Distinct isFirstDayOfWeekBigger progression (Second is bigger)
    [InlineData(null, null, false, true, true)]
    [InlineData(null, null, false, false, true)]
    [InlineData(null, null, false, null, true)]
    // isFirstDayDifferenceBigger progression
    [InlineData(null, null, null, true, false)]
    [InlineData(null, null, null, false, true)]
    public void Have_The_Rule_With_Smaller_Value_Be_More_Restrictive_If_CanPark_Is_True(bool? isFIrstMaxTimeDifferenceBigger, bool? isFirstTimeDifferenceBigger, bool? isFirstDayOfWeekBigger, bool? isFirstDayDifferenceBigger, bool shouldFirstBeStillFirst)
    {
        TestTimeRestrictions(
            canPark: true,
            isFirstMaxTimeDifferenceBigger: isFIrstMaxTimeDifferenceBigger,
            isFirstTimeDifferenceBigger: isFirstTimeDifferenceBigger,
            isFirstDayOfWeekBigger: isFirstDayOfWeekBigger,
            isFirstDayDifferenceBigger: isFirstDayDifferenceBigger,
            shouldFirstBeStillFirst: shouldFirstBeStillFirst
        );
    }

    [Theory]
    // Distinct isFirstDayDifferenceBigger (First is bigger)
    [InlineData(true, true, true, true, true)]
    [InlineData(true, true, true, false, true)]
    [InlineData(true, true, true, null, true)]
    [InlineData(true, true, false, true, true)]
    [InlineData(true, true, false, false, true)]
    [InlineData(true, true, false, null, true)]
    [InlineData(true, true, null, true, true)]
    [InlineData(true, true, null, false, true)]
    [InlineData(true, true, null, null, true)]
    [InlineData(true, false, true, true, true)]
    [InlineData(true, false, true, false, true)]
    [InlineData(true, false, true, null, true)]
    [InlineData(true, false, false, true, true)]
    [InlineData(true, false, false, false, true)]
    [InlineData(true, false, false, null, true)]
    [InlineData(true, false, null, true, true)]
    [InlineData(true, false, null, false, true)]
    [InlineData(true, false, null, null, true)]
    [InlineData(true, null, true, true, true)]
    [InlineData(true, null, true, false, true)]
    [InlineData(true, null, true, null, true)]
    [InlineData(true, null, false, true, true)]
    [InlineData(true, null, false, false, true)]
    [InlineData(true, null, false, null, true)]
    [InlineData(true, null, null, true, true)]
    [InlineData(true, null, null, false, true)]
    [InlineData(true, null, null, null, true)]
    // Distinct isFirstDayDifferenceBigger (Second is bigger)
    [InlineData(false, true, true, true, false)]
    [InlineData(false, true, true, false, false)]
    [InlineData(false, true, true, null, false)]
    [InlineData(false, true, false, true, false)]
    [InlineData(false, true, false, false, false)]
    [InlineData(false, true, false, null, false)]
    [InlineData(false, true, null, true, false)]
    [InlineData(false, true, null, false, false)]
    [InlineData(false, true, null, null, false)]
    [InlineData(false, false, true, true, false)]
    [InlineData(false, false, true, false, false)]
    [InlineData(false, false, true, null, false)]
    [InlineData(false, false, false, true, false)]
    [InlineData(false, false, false, false, false)]
    [InlineData(false, false, false, null, false)]
    [InlineData(false, false, null, true, false)]
    [InlineData(false, false, null, false, false)]
    [InlineData(false, false, null, null, false)]
    [InlineData(false, null, true, true, false)]
    [InlineData(false, null, true, false, false)]
    [InlineData(false, null, true, null, false)]
    [InlineData(false, null, false, true, false)]
    [InlineData(false, null, false, false, false)]
    [InlineData(false, null, false, null, false)]
    [InlineData(false, null, null, true, false)]
    [InlineData(false, null, null, false, false)]
    [InlineData(false, null, null, null, false)]
    // Distinct isFirstDayOfWeekBigger (First is bigger)
    [InlineData(null, true, true, true, true)]
    [InlineData(null, true, true, false, true)]
    [InlineData(null, true, true, null, true)]
    [InlineData(null, true, false, true, true)]
    [InlineData(null, true, false, false, true)]
    [InlineData(null, true, false, null, true)]
    [InlineData(null, true, null, true, true)]
    [InlineData(null, true, null, false, true)]
    [InlineData(null, true, null, null, true)]
    // Distinct isFirstDayOfWeekBigger (Second is bigger)
    [InlineData(null, false, true, true, false)]
    [InlineData(null, false, true, false, false)]
    [InlineData(null, false, true, null, false)]
    [InlineData(null, false, false, true, false)]
    [InlineData(null, false, false, false, false)]
    [InlineData(null, false, false, null, false)]
    [InlineData(null, false, null, true, false)]
    [InlineData(null, false, null, false, false)]
    [InlineData(null, false, null, null, false)]
    // Distinct isFirstTimeDifferenceBigger progression (First is bigger)
    [InlineData(null, null, true, true, true)]
    [InlineData(null, null, true, false, true)]
    [InlineData(null, null, true, null, true)]
    // Distinct isFirstTimeDifferenceBigger progression (Second is bigger)
    [InlineData(null, null, false, true, false)]
    [InlineData(null, null, false, false, false)]
    [InlineData(null, null, false, null, false)]
    // isFirstMaxTimeDifferenceBigger
    [InlineData(null, null, null, true, true)]
    [InlineData(null, null, null, false, false)]

    public void Have_The_Rule_With_Bigger_Time_Be_More_Restrictive_If_CanPark_Is_False(bool? isFirstDayDifferenceBigger, bool? isFirstDayOfWeekBigger, bool? isFirstTimeDifferenceBigger, bool? isFirstMaxTimeDifferenceBigger, bool shouldFirstBeStillFirst)
    {
        TestTimeRestrictions(
            canPark: false,
            isFirstDayDifferenceBigger: isFirstDayDifferenceBigger,
            isFirstDayOfWeekBigger: isFirstDayOfWeekBigger,
            isFirstTimeDifferenceBigger: isFirstTimeDifferenceBigger,
            isFirstMaxTimeDifferenceBigger: isFirstMaxTimeDifferenceBigger,
            shouldFirstBeStillFirst: shouldFirstBeStillFirst
        );
    }

    private void TestTimeRestrictions(bool canPark, bool? isFirstDayDifferenceBigger, bool? isFirstDayOfWeekBigger, bool? isFirstTimeDifferenceBigger, bool? isFirstMaxTimeDifferenceBigger, bool shouldFirstBeStillFirst)
    {
        // Arrange
        DateOnly? startDate = isFirstDayDifferenceBigger == null ? null : DateOnly.FromDateTime(DateTime.Now);
        DateOnly? endDate = isFirstDayDifferenceBigger == null ? null : DateOnly.FromDateTime(DateTime.Now.AddDays(30));
        TimeOnly? startTime = isFirstTimeDifferenceBigger == null ? null : TimeOnly.FromDateTime(DateTime.Now);
        TimeOnly? endTime = isFirstTimeDifferenceBigger == null ? null : TimeOnly.FromDateTime(DateTime.Now).AddMinutes(30);
        TimeSpan? maxTime = isFirstMaxTimeDifferenceBigger == null ? null : TimeSpan.FromMinutes(_fixture.Create<int>());

        var firstDayOfWeeeks = default(IEnumerable<Business.DayOfWeek>?);
        var secondDayOfWeeeks = default(IEnumerable<Business.DayOfWeek>?);
        if (isFirstDayOfWeekBigger is not null)
        {
            var rand = new Random();
            var firstCount = rand.Next(isFirstDayOfWeekBigger == true ? 5 : 6) + (isFirstDayOfWeekBigger == true ? 2 : 0);
            int secondCount;
            if ((firstCount == 2 && isFirstDayOfWeekBigger == true) || (firstCount == 5 && isFirstDayOfWeekBigger == false))
            {
                secondCount = isFirstDayOfWeekBigger == true ? 1 : 6;
            }
            else
            {
                if (isFirstDayOfWeekBigger == true)
                {
                    do
                    {
                        secondCount = rand.Next(firstCount);
                    } while (firstCount <= secondCount);
                }
                else
                {
                    do
                    {
                        secondCount = rand.Next(7 - firstCount) + firstCount;
                    } while (firstCount >= secondCount);
                }
            }
            firstDayOfWeeeks = _fixture.CreateMany<Business.DayOfWeek>(firstCount);
            secondDayOfWeeeks = _fixture.CreateMany<Business.DayOfWeek>(secondCount);
        }

        var firstParkingBuilder = _fixture.Build<Rule>()
            .With(x => x.CanPark, canPark)
            .With(x => x.DayOfWeekApplied, firstDayOfWeeeks)
            .With(x => x.StartDate, startDate is null ? null : new RuleDate(Month: startDate.Value.Month, Day: startDate.Value.Day))
            .With(x => x.EndDate, endDate is null ? null : new RuleDate(Month: endDate.Value.Month, Day: endDate.Value.Day))
            .With(x => x.Times, startTime is null ? null : [new RulesTimes(startTime!.Value, endTime!.Value)])
            .With(x => x.MaxTimeToStay, maxTime);

        TimeSpan? secondMaxTime = null;
        if (isFirstMaxTimeDifferenceBigger is not null)
        {
            secondMaxTime = isFirstMaxTimeDifferenceBigger == true ? maxTime!.Value.Subtract(TimeSpan.FromMinutes(10)) : maxTime!.Value.Add(TimeSpan.FromMinutes(10));
        }

        RuleDate? secondEndDate = null;
        if (isFirstDayDifferenceBigger is not null)
        {
            var secondEnd = isFirstDayDifferenceBigger == true ? endDate!.Value.AddDays(-15) : endDate!.Value.AddDays(15);
            secondEndDate = new RuleDate(Month: secondEnd.Month, Day: secondEnd.Day);
        }

        var secondParkingBuilder = _fixture.Build<Rule>()
            .With(x => x.CanPark, canPark)
            .With(x => x.DayOfWeekApplied, secondDayOfWeeeks)
            .With(x => x.StartDate, startDate is null ? null : new RuleDate(Month: startDate.Value.Month, Day: startDate.Value.Day))
            .With(x => x.EndDate, secondEndDate)
            .With(x => x.Times, startTime == null ? null : [new RulesTimes(startTime!.Value, isFirstTimeDifferenceBigger == true ? endTime!.Value.AddMinutes(-10) : endTime!.Value.AddMinutes(10))])
            .With(x => x.MaxTimeToStay, secondMaxTime);

        // Setting all exemptions related values to null to ensure it hits the times section. The order will be tested on another test.
        if (canPark)
        {
            var hasExemptions = _fixture.Create<bool>();
            var isDelivery = _fixture.Create<bool>();

            firstParkingBuilder = firstParkingBuilder
                .With(x => x.HasExemptions, hasExemptions)
                .With(x => x.IsOnlyDelivery, isDelivery);

            secondParkingBuilder = secondParkingBuilder
                .With(x => x.HasExemptions, hasExemptions)
                .With(x => x.IsOnlyDelivery, isDelivery);
        }

        List<Rule> rules = new List<Rule>();
        rules.Add(firstParkingBuilder.Create());
        rules.Add(secondParkingBuilder.Create());

        // Act
        var results = rules.OrderBy(x => x, new MostRestrictiveRuleComparer()).ToList();

        // Assert
        results[0].Should().Be(shouldFirstBeStillFirst ? rules[0] : rules[1]);
        results[1].Should().Be(shouldFirstBeStillFirst ? rules[1] : rules[0]);
    }
}
