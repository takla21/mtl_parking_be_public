namespace MTLParking.Backend.Business;

public class MostRestrictiveRuleComparer : IComparer<Rule?>
{
    public int Compare(Rule? x, Rule? y)
    {
        // If both are null, they are equal.
        if (x is null && y is null)
        {
            return 0;
        }

        // If x is null, y is the item to take by default
        if (x is null)
        {
            return 1;
        }

        // If y is null, x is the item to take by default
        if (y is null)
        {
            return -1;
        }

        // If one distinct itself with that driver's can't park, it's more restrictive.
        if (x.CanPark != y.CanPark)
        {
            return x.CanPark ? 1 : -1;
        }

        if (x.CanPark)
        {
            var exemptionsResults = CheckExemptions(x, y);
            if (exemptionsResults != 0)
            {
                return exemptionsResults;
            }

            var dateTimeResults = CheckDateTimeRestrictions(x, y, true);
            if (dateTimeResults != 0)
            {
                return dateTimeResults;
            }
        }
        else
        {
            var dateTimeResults = CheckDateTimeRestrictions(x, y, false);
            if (dateTimeResults != 0)
            {
                return -1 * dateTimeResults; // Add -1 as it's inverted when it's not parked.
            }

            var exemptionsResults = CheckExemptions(x, y);
            if (exemptionsResults != 0)
            {
                return -1 * exemptionsResults; // Add -1 as it's inverted when it's not parked.
            }
        }

        // At this point, both are equally restrictives.
        return 0;
    }

    private int CheckExemptions(Rule x, Rule y)
    {
        // If one distinct itself with exemptions, the one with exemptions is more restrictive (When a driver can park).
        if (x.HasExemptions != y.HasExemptions)
        {
            return x.HasExemptions ? -1 : 1;
        }

        // If one distinct itself with delivery only parking spot, it's more restrictive. (It's assumed that only parkable spot can have this flag.)
        if (x.IsOnlyDelivery != y.IsOnlyDelivery)
        {
            return x.IsOnlyDelivery ? -1 : 1;
        }

        return 0;
    }

    private int CheckDateTimeRestrictions(Rule x, Rule y, bool canPark)
    {
        // If one distinct itself with date & time restrictions, it's more restrictive.
        var hasXTimeRestrictions = x.StartDate is not null || x.EndDate is not null || x.Times is not null || x.MaxTimeToStay is not null || x.DayOfWeekApplied is not null;
        var hasYTimeRestrictions = y.StartDate is not null || y.EndDate is not null || y.Times is not null || y.MaxTimeToStay is not null || x.DayOfWeekApplied is not null;
        if (hasXTimeRestrictions != hasYTimeRestrictions)
        {
            return hasXTimeRestrictions ? -1 : 1;
        }
        else
        {
            if (hasXTimeRestrictions)
            {
                if (canPark)
                {
                    var maxTimeStayResult = CheckMaxTimeStayDifference(xMaxTimeToStay: x.MaxTimeToStay, yMaxTimeToStay: y.MaxTimeToStay);
                    if (maxTimeStayResult != 0)
                    {
                        return maxTimeStayResult;
                    }

                    var timesResult = CheckTimesDifference(xTimes: x.Times, yTimes: y.Times);
                    if (timesResult != 0)
                    {
                        return timesResult;
                    }

                    var dayOfWeekResult = CheckDayOfWeeksDifference(xDayOfWeek: x.DayOfWeekApplied, yDayOfWeek: y.DayOfWeekApplied);
                    if (dayOfWeekResult != 0)
                    {
                        return dayOfWeekResult;
                    }

                    var datesResult = CheckDateDifference(xStartDate: x.StartDate, xEndDate: x.EndDate, yStartDate: y.StartDate, y.EndDate);
                    if (datesResult != 0)
                    {
                        return datesResult;
                    }
                }
                else
                {
                    var datesResult = CheckDateDifference(xStartDate: x.StartDate, xEndDate: x.EndDate, yStartDate: y.StartDate, y.EndDate);
                    if (datesResult != 0)
                    {
                        return datesResult;
                    }

                    var dayOfWeekResult = CheckDayOfWeeksDifference(xDayOfWeek: x.DayOfWeekApplied, yDayOfWeek: y.DayOfWeekApplied);
                    if (dayOfWeekResult != 0)
                    {
                        return dayOfWeekResult;
                    }

                    var timesResult = CheckTimesDifference(xTimes: x.Times, yTimes: y.Times);
                    if (timesResult != 0)
                    {
                        return timesResult;
                    }

                    var maxTimeStayResult = CheckMaxTimeStayDifference(xMaxTimeToStay: x.MaxTimeToStay, yMaxTimeToStay: y.MaxTimeToStay);
                    if (maxTimeStayResult != 0)
                    {
                        return maxTimeStayResult;
                    }
                }
            }
        }

        return 0;
    }

    private int CheckDateDifference(RuleDate? xStartDate, RuleDate? xEndDate, RuleDate? yStartDate, RuleDate? yEndDate)
    {
        int? xDateDifference = null;
        if (xStartDate is not null && xEndDate is not null)
        {
            xDateDifference = CalculateDayDifference(xStartDate, xEndDate);
        }

        int? yDateDifference = null;
        if (yStartDate is not null && yEndDate is not null)
        {
            yDateDifference = CalculateDayDifference(yStartDate, yEndDate);
        }


        if (xDateDifference != yDateDifference)
        {
            if (xDateDifference is null)
            {
                return 1;
            }
            if (yDateDifference is null)
            {
                return -1;
            }

            return xDateDifference < yDateDifference ? -1 : 1;
        }

        return 0;

        int CalculateDayDifference(RuleDate start, RuleDate end)
        {
            DateOnly startDate;
            DateOnly endDate;
            var offsetDayCount = 0;

            var currentYear = DateTimeOffset.UtcNow.Year;
            if (start.Month > end.Month)
            {
                // If dates goes through the next year, first calculate the difference in between the start and end of year.
                offsetDayCount = new DateOnly(year: currentYear, month: start.Month, day: start.Day).DayNumber - new DateOnly(year: currentYear, month: 12, day: 31).DayNumber;

                // Then, calculates from the first day of the next year until the end date.
                startDate = new DateOnly(year: currentYear + 1, month: 1, day: 1);
                endDate = new DateOnly(year: currentYear + 1, month: end.Month, day: end.Day);
            }
            else
            {
                startDate = new DateOnly(year: currentYear, month: start.Month, day: start.Day);
                endDate = new DateOnly(year: currentYear, month: end.Month, day: end.Day);
            }

            return offsetDayCount + endDate.DayNumber - startDate.DayNumber;
        }
    }

    private int CheckTimesDifference(IEnumerable<RulesTimes>? xTimes, IEnumerable<RulesTimes>? yTimes)
    {
        var xTimeDifference = xTimes is null ? TimeSpan.Zero : TimeSpan.FromMinutes(xTimes.Select(time => time.Difference).Sum(t => t.Minutes + t.Hours * 60));
        var yTimeDifference = yTimes is null ? TimeSpan.Zero : TimeSpan.FromMinutes(yTimes.Select(time => time.Difference).Sum(t => t.Minutes + t.Hours * 60));
        if (xTimeDifference != yTimeDifference)
        {
            if (xTimeDifference == TimeSpan.Zero)
            {
                return 1;
            }
            if (yTimeDifference == TimeSpan.Zero)
            {
                return -1;
            }

            return xTimeDifference < yTimeDifference ? -1 : 1;
        }

        return 0;
    }

    private int CheckMaxTimeStayDifference(TimeSpan? xMaxTimeToStay, TimeSpan? yMaxTimeToStay)
    {
        if (xMaxTimeToStay != yMaxTimeToStay)
        {
            if (xMaxTimeToStay == null)
            {
                return 1;
            }
            if (yMaxTimeToStay == null)
            {
                return -1;
            }

            return xMaxTimeToStay < yMaxTimeToStay ? -1 : 1;
        }

        return 0;
    }

    private int CheckDayOfWeeksDifference(IEnumerable<DayOfWeek>? xDayOfWeek, IEnumerable<DayOfWeek>? yDayOfWeek)
    {
        if (xDayOfWeek != yDayOfWeek)
        {
            if (xDayOfWeek == null)
            {
                return 1;
            }
            if (yDayOfWeek == null)
            {
                return -1;
            }

            var countDifference = xDayOfWeek.Count() - yDayOfWeek.Count();

            if (countDifference == 0)
            {
                return 0;
            }

            return countDifference / Math.Abs(countDifference); // Normally it should return either 1 or -1
        }

        return 0;
    }
}
