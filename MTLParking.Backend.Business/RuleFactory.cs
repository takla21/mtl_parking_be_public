using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace MTLParking.Backend.Business;

public interface IRuleFactory
{
    Rule? Create(ParkingSign signs);
}

public class RuleFactory : IRuleFactory
{
    public Rule? Create(ParkingSign sign)
    {
        var currentCode = sign.Code.ToLower();

        char[] skippableCharacters = ['g', 't', 'w'];
        if (skippableCharacters.Contains(currentCode[0]))
        {
            return null;
        }

        var currentDate = DateTimeOffset.Now;

        var description = sign.Description.ToLower();
        var rule = new Rule()
        {
            ParkingCode = sign.Code,
        };

        if (currentCode[0] == 'r' || description.Contains("reserv") || description.Contains("seulement"))
        {
            rule = rule with { CanPark = false };
            // Ensuring that it is not caused by the delivery conditions.
            if (currentCode.Contains("l-") || description.Contains("livraison"))
            {
                rule = rule with { IsOnlyDelivery = true };
            }
            else
            {
                rule = CheckForExemptions(rule, description);
            }
        }
        else
        {
            char[] notParkableCharacters = ['s', 'a', 'e'];
            rule = rule with { CanPark = !notParkableCharacters.Contains(currentCode[0]) };
        }

        // Delivery conditions.
        if (currentCode.Contains("l-") && !rule.IsOnlyDelivery) // Avoid setting this twice.
        {
            rule = rule with { IsOnlyDelivery = true };
        }

        // Non free conditions.
        if (currentCode.StartsWith("pa") || currentCode.StartsWith("pc") || currentCode.StartsWith("pr") || description.Equals("parcometre", StringComparison.OrdinalIgnoreCase))
        {
            rule = rule with { HaveToPay = true };
        }

        // All time cases (T*)
        var shouldAlwaysApply = false;
        if (currentCode[currentCode.Length - 2] == 't')
        {
            shouldAlwaysApply = true;
            switch (currentCode[currentCode.Length - 1])
            {
                case 'c':
                    rule = rule with { ApplyRulesToOtherSide = true };
                    break;
            }
        }

        // Process the description of the sign unless we know for certainty that this rule should always be applied.
        if (!shouldAlwaysApply)
        {
            rule = ProcessDescription(rule, description, currentDate);
        }

        rule = HandleParkingLimit(rule, description);

        // If there's an additional sign, process its description as well.
        if (sign.AdditionalSign is not null)
        {
            // "PX-PH" means that there may be time where it may be prohibited which may be useful to display to the user somehow.
            if (sign.AdditionalSign.Code.ToLower() == "px-ph")
            {
                rule = rule with { HasProhibitedPeriods = true };
            }
            else
            {
                var additionalDescription = sign.AdditionalSign.Description.ToLower();

                rule = ProcessDescription(rule, additionalDescription, currentDate, isAlreadySchoolDays: rule.IsSchoolDays);
                if (additionalDescription.Contains("excepte") || additionalDescription.Contains("reserv") || additionalDescription.Contains("seulement"))
                {
                    rule = rule with { CanPark = false, };
                    rule = CheckForExemptions(rule, additionalDescription);
                }

                rule = HandleParkingLimit(rule, additionalDescription);
            }
        }

        return rule;
    }

    private Rule CheckForExemptions(Rule currentRule, string description)
    {
        var exemptions = currentRule.ExcludedVehicleType?.ToImmutableList() ?? ImmutableList<ParkingExclusionType>.Empty;
        if (description.Contains("taxi"))
        {
            exemptions = exemptions.Add(ParkingExclusionType.Taxi);
        }

        if (description.Contains("moto"))
        {
            exemptions = exemptions.Add(ParkingExclusionType.MotorBike);
        }

        if (description.Contains("bicyclette"))
        {
            exemptions = exemptions.Add(ParkingExclusionType.Bike);
        }

        if (description.Contains("roulotte"))
        {
            exemptions = exemptions.Add(ParkingExclusionType.RV);
        }

        if (description.Contains("electrique"))
        {
            exemptions = exemptions.Add(ParkingExclusionType.Electric);
        }

        if (description.Contains("handicapes"))
        {
            exemptions = exemptions.Add(ParkingExclusionType.Handicap);
        }

        return currentRule with { HasExemptions = true, ExcludedVehicleType = exemptions, };
    }

    private Rule ProcessDescription(Rule currentRule, string description, DateTimeOffset currentDate, bool isAlreadySchoolDays = false)
    {
        // Handle time rules.
        var hourRegex = new Regex(
            @"(\d{1,2})h(\d{2})?\s?(?:-|a|à|@)\s?(\d{1,2})h(\d{2})?",
            RegexOptions.IgnoreCase
        );

        List<RulesTimes> times = [];
        foreach (Match match in hourRegex.Matches(description))
        {
            var startHour = match.Groups[1].Value; // Group 1: Start hour
            var startMinutes = match.Groups[2].Value; // Group 2: Start minutes (optional)
            var endHour = match.Groups[3].Value; // Group 3: End hour
            var endMinutes = match.Groups[4].Value; // Group 4: End minutes (optional)

            var startTime = new TimeOnly(
                hour: int.Parse(startHour) % 24,
                minute: string.IsNullOrEmpty(startMinutes) ? 0 : int.Parse(startMinutes),
                second: 0
            );

            var endTime = new TimeOnly(
                hour: int.Parse(endHour) % 24,
                minute: string.IsNullOrEmpty(endMinutes) ? 0 : int.Parse(endMinutes),
                second: 0
            );

            times.Add(new RulesTimes(startTime, endTime));
        }

        if (times.Count > 0)
        {
            currentRule = currentRule with { Times = times.ToImmutableList() };
        }

        if (isAlreadySchoolDays || description.Contains("ecole") || description.Contains("classe") || description.Contains("école"))
        {
            currentRule = currentRule with
            {
                IsSchoolDays = true,
                // This is an approximation of a school year based on other parking signs that actually put dates in description.
                StartDate = new RuleDate(Month: 9, Day: 1),
                EndDate = new RuleDate(Month: 7, Day: 1),
            };
        }
        else
        {
            // Handle day of the week rules.
            var daysPattern = new Regex(
                @"\b("
                + @"((lundi|lun\.?|mardi|mar\.?|mercredi|mer\.?|jeudi|jeu\.?|vendredi|ven\.?|samedi|sam\.?|dimanche|dim\.?)\s?(à|a|au)\s?"
                + @"(lundi|lun\.?|mardi|mar\.?|mercredi|mer\.?|jeudi|jeu\.?|vendredi|ven\.?|samedi|sam\.?|dimanche|dim\.?))"
                + @"|"
                + @"(lundi|lun\.?|mardi|mar\.?|mercredi|mer\.?|jeudi|jeu\.?|vendredi|ven\.?|samedi|sam\.?|dimanche|dim\.?)"
                + @")\b",
                RegexOptions.IgnoreCase
            );

            List<DayOfWeek> dayOfWeeks = [];
            foreach (Match match in daysPattern.Matches(description))
            {
                var fullMatch = match.Value; // Get the full match
                var splitRules = new Regex(@"(?:\b|\.)(à|a|au)(?:\b|\.)", RegexOptions.IgnoreCase);

                if (splitRules.IsMatch(fullMatch))
                {
                    var parts = splitRules.Split(fullMatch);
                    var start = GetDayOfWeek(parts[0]);
                    var end = GetDayOfWeek(parts[2]);

                    // Assuming `DayOfWeek` values are declared in order.
                    for (var i = (int)start; i <= (int)end; i++)
                    {
                        dayOfWeeks.Add((DayOfWeek)i);
                    }
                }
                else
                {
                    dayOfWeeks.Add(GetDayOfWeek(fullMatch));
                }
            }

            if (dayOfWeeks.Count > 0)
            {
                currentRule = currentRule with { DayOfWeekApplied = dayOfWeeks.ToImmutableList() };
            }

            // Handle day/month
            var monthsRules = new Regex(
                @"(\d{1,2})?\s?(jan|fév|fev|mars|avril|mai|juin|juil|août|aout|sept|oct|nov|dec|déc)",
                RegexOptions.IgnoreCase
            );

            List<RuleDate> dates = [];

            foreach (Match match in monthsRules.Matches(description))
            {
                string? day = match.Groups[1].Value;
                string month = match.Groups[2].Value;

                // Convert start date
                dates.Add(new RuleDate(
                    Month: ConvertMonthTextToInt(month),
                    Day: string.IsNullOrEmpty(day) ? 1 : int.Parse(day)
                ));
            }

            if (dates.Count > 0)
            {
                currentRule = currentRule with { StartDate = dates[0] };

                if (dates.Count > 1)
                {
                    currentRule = currentRule with
                    {
                        EndDate = new RuleDate(
                            Month: dates[1].Month,
                            Day: dates[1].Day
                        )
                    };
                }
            }
        }

        return currentRule;
    }

    private Rule HandleParkingLimit(Rule currentRule, string description)
    {
        // Handle parking time limit
        if (description[0] == 'p' || char.IsDigit(description[0]))
        {
            var index = description[0] == 'p' ? 1 : 0;
            var digitRaw = string.Empty;
            var digit = -1;
            var isHour = false;
            var isValid = false;
            while (index < description.Length)
            {
                var currentCharacter = description[index++];
                if (currentCharacter == ' ')
                {
                    if (digit == -1 && !string.IsNullOrEmpty(digitRaw))
                    {
                        digit = int.Parse(digitRaw);
                    }

                    continue;
                }

                if (char.IsDigit(currentCharacter))
                {
                    // If it goes there again, it means that it's not the right sequence, unless we confirmed that it's an hour which would mean that it's for something else..
                    if (digit != -1)
                    {
                        isValid = isHour;
                        break;
                    }

                    digitRaw += currentCharacter;
                    continue;
                }

                var shouldStop = true;
                switch (currentCharacter)
                {
                    case 'm':
                        isValid = !string.IsNullOrEmpty(digitRaw); // In case it goes straight to another letter which would mean it's not valid.
                        if (isValid && digit == -1)
                        {
                            digit = int.Parse(digitRaw);
                        }
                        break;
                    case 'h':
                        isHour = !string.IsNullOrEmpty(digitRaw); // In case it goes straight to another letter which would mean it's not valid.
                        shouldStop = !isHour;
                        if (isHour && digit == -1)
                        {
                            digit = int.Parse(digitRaw);
                        } // We need to continue to validate that it's not inside a range of hours.
                        break;
                    // If those characters appear, it means that it supposed to be processed in the range of hours section..
                    case '-':
                    case 'a':
                        break;
                    // if it has been determined to be hours, it means that the serialization has been completed.
                    default:
                        isValid = isHour;
                        break;
                }

                if (shouldStop)
                {
                    break;
                }
            }

            if (isValid)
            {
                currentRule = currentRule with { MaxTimeToStay = isHour ? TimeSpan.FromHours(digit) : TimeSpan.FromMinutes(digit), };
            }
        }

        return currentRule;
    }

    private DayOfWeek GetDayOfWeek(string value)
    {
        var sanatizeValue = value.ToLower().Trim().Substring(0, 3);
        switch (sanatizeValue)
        {
            case "dim":
                return DayOfWeek.Sunday;
            case "lun":
                return DayOfWeek.Monday;
            case "mar":
                return DayOfWeek.Tuesday;
            case "mer":
                return DayOfWeek.Wednesday;
            case "jeu":
                return DayOfWeek.Thursday;
            case "ven":
                return DayOfWeek.Friday;
            case "sam":
                return DayOfWeek.Saturday;
            default:
                throw new ArgumentException("invalid input " + sanatizeValue);
        }
    }

    private int ConvertMonthTextToInt(string value)
    {
        switch (value.ToLower().Trim())
        {
            case "jan":
                return 1;
            case "fév":
            case "fev":
                return 2;
            case "mars":
                return 3;
            case "avril":
                return 4;
            case "mai":
                return 5;
            case "juin":
                return 6;
            case "juil":
                return 7;
            case "août":
            case "aout":
                return 8;
            case "sept":
                return 9;
            case "oct":
                return 10;
            case "nov":
                return 11;
            case "déc":
            case "dec":
                return 12;
            default:
                throw new ArgumentException("invalid input " + value);
        }
    }
}
