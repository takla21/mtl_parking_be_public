using AutoFixture;
using FluentAssertions;
using FluentAssertions.Execution;
using MTLParking.Backend.Business;
using MTLParking.Backend.ExternalApis;

namespace MTLParking.Backend.UnitTests;

public class StreetMergerServiceShould
{
    [Theory]
    // No Collisions
    [InlineData(false, false, false, false, false, false, false)]
    [InlineData(false, false, false, false, false, true, false)]
    [InlineData(false, false, false, false, true, false, false)]
    [InlineData(false, false, false, false, true, true, false)]
    // Left side collision
    [InlineData(true, false, false, false, false, true, false)]
    [InlineData(true, false, false, false, false, false, false)]
    [InlineData(true, false, false, false, true, true, false)]
    [InlineData(true, false, false, false, true, false, false)]
    [InlineData(true, false, false, true, false, true, true)]
    [InlineData(true, false, false, true, false, false, true)]
    [InlineData(true, false, false, true, true, false, true)]
    [InlineData(true, false, false, true, true, true, true)]
    [InlineData(true, false, true, false, false, false, false)]
    [InlineData(true, false, true, false, false, true, false)]
    [InlineData(true, false, true, false, true, false, false)]
    [InlineData(true, false, true, false, true, true, false)]
    [InlineData(true, false, true, true, false, false, true)]
    [InlineData(true, false, true, true, false, true, true)]
    [InlineData(true, false, true, true, true, false, true)]
    [InlineData(true, false, true, true, true, true, true)]
    // Right side collision
    [InlineData(false, true, false, false, false, false, false)]
    [InlineData(false, true, false, false, false, true, false)]
    [InlineData(false, true, false, false, true, false, false)]
    [InlineData(false, true, false, false, true, true, false)]
    [InlineData(false, true, false, true, false, false, true)]
    [InlineData(false, true, false, true, false, true, true)]
    [InlineData(false, true, false, true, true, false, true)]
    [InlineData(false, true, false, true, true, true, true)]
    [InlineData(false, true, true, false, false, false, false)]
    [InlineData(false, true, true, false, false, true, false)]
    [InlineData(false, true, true, false, true, false, false)]
    [InlineData(false, true, true, false, true, true, false)]
    [InlineData(false, true, true, true, false, false, true)]
    [InlineData(false, true, true, true, false, true, true)]
    [InlineData(false, true, true, true, true, false, true)]
    [InlineData(false, true, true, true, true, true, true)]
    public void Merge_Streets_With_A_Common_Side_Coordinate_And_Name(bool hasCommonCoordinateOnLeft, bool hasCommonCoordinateOnRight, bool isIntersectionOnFirstStart, bool isOnSameStreet, bool isTwoWay, bool isAscending, bool shouldStreetBeMerged)
    {
        // Arrange
        var fixture = new Fixture();
        var random = new Random();

        var shouldCollide = hasCommonCoordinateOnLeft || hasCommonCoordinateOnRight;

        var currentLeftLatitude = fixture.Create<double>();
        var currentLeftLongitude = fixture.Create<double>();

        var currentRightLatitude = currentLeftLatitude + 2;
        var currentRightLongitude = currentLeftLongitude;
        var direction = isTwoWay ? 0 : 1;

        var streetsToProcess = new List<StreetData>();

        var streetCount = 100;

        var streetNameCount = 0;
        var currentStreetName = fixture.Create<string>();

        List<CollidedItem> collidedStreets = [];
        bool isColliding = false;
        bool hasJustCollided = false;
        var factor = isAscending ? 1 : -1;

        for (var i = 0; i < streetCount; i++)
        {
            var leftCoordinates = new List<Coordinates>();
            var rightCoordinates = new List<Coordinates>();
            var coordinatesCount = random.Next(5) + 2;
            var identifier = Guid.NewGuid().ToString();

            for (var j = 0; j < coordinatesCount; j++)
            {
                leftCoordinates.Add(new Coordinates(latitude: currentLeftLatitude, longitude: currentLeftLongitude));
                rightCoordinates.Add(new Coordinates(latitude: currentRightLatitude, longitude: currentRightLongitude));

                currentLeftLatitude += 0.5 * factor;
                currentLeftLongitude += 0.5 * factor;
                currentRightLatitude += 0.5 * factor;
                currentRightLongitude += 0.5 * factor;
            }

            var createdStreet = fixture.Build<StreetData>()
                .With(x => x.Identifier, identifier)
                .With(x => x.Name, currentStreetName)
                .With(x => x.Left, new StreetSideData(leftCoordinates, fixture.Create<bool>(), fixture.Create<int>(), fixture.Create<int>(), fixture.Create<int>()))
                .With(x => x.Right, new StreetSideData(isTwoWay ? rightCoordinates : (rightCoordinates as IEnumerable<Coordinates>).Reverse(), fixture.Create<bool>(), fixture.Create<int>(), fixture.Create<int>(), fixture.Create<int>()))
                .With(x => x.IsAscending, isAscending)
                .With(x => x.Direction, direction)
                // It doesn't really matter the exact coordinates, it just has to align with the sides coordinates for the initial sorting in the merger implementation
                .With(x => x.Coordinates, leftCoordinates)
                .With(x => x.MergedStreets, []) // This is required in order to make the test work. Maybe I shoudl redesign this in the future.
                .Create();

            if (isColliding)
            {
                collidedStreets[collidedStreets.Count - 1] = collidedStreets[collidedStreets.Count - 1] with { SecondIdentifier = identifier };
                isColliding = false;
                hasJustCollided = true;
            }

            streetNameCount++;
            if (streetNameCount % 10 == 0)
            {
                currentStreetName = fixture.Create<string>();

                currentLeftLatitude += 1.5 * factor;
                currentLeftLongitude += 1.5 * factor;
                currentRightLatitude += 1.5 * factor;
                currentRightLongitude += 1.5 * factor;

                if (!hasJustCollided && shouldCollide && !isOnSameStreet)
                {
                    HandleCollision(2);
                }
            }
            else
            {
                if (!hasJustCollided && shouldCollide && isOnSameStreet)
                {
                    if ((isIntersectionOnFirstStart && i % 2 == 0) || (!isIntersectionOnFirstStart && i % 2 != 0))
                    {
                        HandleCollision(0.5);
                    }
                }
            }

            streetsToProcess.Add(createdStreet);
            hasJustCollided = false;

            void HandleCollision(double decreasingFactor)
            {
                if (!collidedStreets.Any() && streetCount - i <= 5)
                {
                    isColliding = true;
                }
                else
                {
                    isColliding = random.Next(2) == 0;
                }

                if (isColliding)
                {
                    collidedStreets.Add(new CollidedItem() { FirstIdentifier = identifier });

                    if (hasCommonCoordinateOnLeft)
                    {
                        currentLeftLatitude -= decreasingFactor * factor;
                        currentLeftLongitude -= decreasingFactor * factor;
                    }
                    else
                    {
                        currentRightLatitude -= decreasingFactor * factor;
                        currentRightLongitude -= decreasingFactor * factor;
                    }
                }
            }
        }

        // Act
        var SUT = new StreetMergerService();
        var results = SUT.MergeStreets(streetsToProcess);
        var resultCount = results.Count();

        // Assert
        if (shouldStreetBeMerged)
        {
            var actualCollisions = collidedStreets.Where(x => !string.IsNullOrEmpty(x.SecondIdentifier)); // In case, the last index was about to go to collision.
            resultCount.Should().Be(streetsToProcess.Count + actualCollisions.Count()); // Street count + each merged item created.

            using (new AssertionScope())
            {
                foreach (var collision in actualCollisions)
                {
                    var first = results.First(x => x.Identifier == collision.FirstIdentifier);
                    var second = results.First(x => x.Identifier == collision.SecondIdentifier);
                    var merged = results.First(x => x.MergedStreets.Contains(collision.FirstIdentifier) && x.MergedStreets.Contains(collision.SecondIdentifier));

                    var firstPreProcessedItem = streetsToProcess.First(x => x.Identifier == collision.FirstIdentifier);
                    var secondPreProcessedItem = streetsToProcess.First(x => x.Identifier == collision.SecondIdentifier);

                    merged.Coordinates.Should().ContainInConsecutiveOrder(firstPreProcessedItem.Coordinates.Concat(secondPreProcessedItem.Coordinates).Distinct());
                    if (hasCommonCoordinateOnLeft)
                    {
                        first.Left.Should().BeNull();
                        second.Left.Should().BeNull();
                        merged.Left.Should().NotBeNull();
                        merged.Left!.Coordinates.Should().ContainInConsecutiveOrder(firstPreProcessedItem.Left!.Coordinates.Concat(secondPreProcessedItem.Left!.Coordinates).Distinct());
                    }
                    else
                    {
                        first.Right.Should().BeNull();
                        second.Right.Should().BeNull();
                        merged.Right.Should().NotBeNull();
                        IEnumerable<Coordinates> expectedRightCoordinates = [];
                        if (direction == 0)
                        {
                            expectedRightCoordinates = firstPreProcessedItem.Right!.Coordinates.Concat(secondPreProcessedItem.Right!.Coordinates).Distinct();
                        }
                        else
                        {
                            expectedRightCoordinates = secondPreProcessedItem.Right!.Coordinates.Concat(firstPreProcessedItem.Right!.Coordinates).Distinct();
                        }
                        merged.Right!.Coordinates.Should().ContainInConsecutiveOrder(expectedRightCoordinates);
                    }
                }
            }
        }
        else
        {
            resultCount.Should().Be(streetsToProcess.Count);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Not_Collide_When_One_Side_Is_Not_Defined(bool shouldNotDefinedLeft)
    {
        // Arrange
        var fixture = new Fixture();
        var random = new Random();

        var currentLatitude = fixture.Create<double>();
        var currentLongitude = fixture.Create<double>();

        var streetsToProcess = new List<StreetData>();

        var streetCount = fixture.Create<int>();
        var streetName = fixture.Create<string>();
        var direction = random.Next(3) - 1;

        for (var i = 0; i < streetCount; i++)
        {
            var coordinates = new List<Coordinates>();
            var coordinatesCount = random.Next(5) + 2;

            for (var j = 0; j < coordinatesCount; j++)
            {
                coordinates.Add(new Coordinates(latitude: currentLatitude, longitude: currentLongitude));

                currentLatitude += 0.5;
                currentLongitude += 0.5;
            }

            var createdStreet = fixture.Build<StreetData>()
                .With(x => x.Name, streetName)
                .With(x => x.Left, shouldNotDefinedLeft ? null : new StreetSideData(coordinates, fixture.Create<bool>(), fixture.Create<int>(), fixture.Create<int>(), fixture.Create<int>()))
                .With(x => x.Right, shouldNotDefinedLeft ? new StreetSideData(direction == 0 ? coordinates : (coordinates as IEnumerable<Coordinates>).Reverse(), fixture.Create<bool>(), fixture.Create<int>(), fixture.Create<int>(), fixture.Create<int>()) : null)
                .With(x => x.IsAscending, true)
                .With(x => x.Direction, direction)
                // It doesn't really matter the exact coordinates, it just has to align with the sides coordinates for the initial sorting in the merger implementation
                .With(x => x.Coordinates, coordinates)
                .With(x => x.MergedStreets, []) // This is required in order to make the test work. Maybe I shoudl redesign this in the future.
                .Create();

            streetsToProcess.Add(createdStreet);
        }

        // Act
        var SUT = new StreetMergerService();
        var results = SUT.MergeStreets(streetsToProcess);

        // Assert
        results.Count().Should().Be(streetsToProcess.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Collide_Even_When_One_Side_Is_Not_Defined(bool shouldDefineLeft)
    {
        // Arrange
        var fixture = new Fixture();
        var random = new Random();

        var currentLatitude = fixture.Create<double>();
        var currentLongitude = fixture.Create<double>();

        var streetsToProcess = new List<StreetData>();

        var streetCount = fixture.Create<int>();
        var streetName = fixture.Create<string>();
        var direction = random.Next(3) - 1;

        List<CollidedItem> collidedStreets = [];
        bool isColliding = false;
        bool hasJustCollided = false;

        for (var i = 0; i < streetCount; i++)
        {
            var coordinates = new List<Coordinates>();
            var coordinatesCount = random.Next(5) + 2;
            var identifier = Guid.NewGuid().ToString();

            for (var j = 0; j < coordinatesCount; j++)
            {
                coordinates.Add(new Coordinates(latitude: currentLatitude, longitude: currentLongitude));

                currentLatitude += 0.5;
                currentLongitude += 0.5;
            }

            if (isColliding)
            {
                collidedStreets[collidedStreets.Count - 1] = collidedStreets[collidedStreets.Count - 1] with { SecondIdentifier = identifier };
                isColliding = false;
                hasJustCollided = true;
            }

            var createdStreet = fixture.Build<StreetData>()
                .With(x => x.Identifier, identifier)
                .With(x => x.Name, streetName)
                .With(x => x.Left, shouldDefineLeft ? new StreetSideData(coordinates, fixture.Create<bool>(), fixture.Create<int>(), fixture.Create<int>(), fixture.Create<int>()) : null)
                .With(x => x.Right, shouldDefineLeft ? null : new StreetSideData(direction == 0 ? coordinates : (coordinates as IEnumerable<Coordinates>).Reverse(), fixture.Create<bool>(), fixture.Create<int>(), fixture.Create<int>(), fixture.Create<int>()))
                .With(x => x.IsAscending, true)
                .With(x => x.Direction, direction)
                // It doesn't really matter the exact coordinates, it just has to align with the sides coordinates for the initial sorting in the merger implementation
                .With(x => x.Coordinates, coordinates)
                .With(x => x.MergedStreets, []) // This is required in order to make the test work. Maybe I shoudl redesign this in the future.
                .Create();

            streetsToProcess.Add(createdStreet);
            if (!hasJustCollided)
            {
                if (!collidedStreets.Any() && streetCount - i <= 5)
                {
                    isColliding = true;
                }
                else
                {
                    isColliding = random.Next(2) == 0;
                }

                if (isColliding)
                {
                    collidedStreets.Add(new CollidedItem() { FirstIdentifier = identifier });

                    currentLatitude -= 0.5;
                    currentLongitude -= 0.5;
                }
            }
            hasJustCollided = false;
        }

        // Act
        var SUT = new StreetMergerService();
        var results = SUT.MergeStreets(streetsToProcess);

        // Assert
        var actualCollisions = collidedStreets.Where(x => !string.IsNullOrEmpty(x.SecondIdentifier)); // In case, the last index was about to go to collision.
        results.Count().Should().Be(streetsToProcess.Count - actualCollisions.Count()); // This time, it's the streets count minus the collisions.

        using (new AssertionScope())
        {
            foreach (var collision in actualCollisions)
            {
                var first = results.FirstOrDefault(x => x.Identifier == collision.FirstIdentifier);
                var second = results.FirstOrDefault(x => x.Identifier == collision.SecondIdentifier);
                first.Should().BeNull();
                second.Should().BeNull();

                var merged = results.First(x => x.MergedStreets.Contains(collision.FirstIdentifier) && x.MergedStreets.Contains(collision.SecondIdentifier));

                var firstPreProcessedItem = streetsToProcess.First(x => x.Identifier == collision.FirstIdentifier);
                var secondPreProcessedItem = streetsToProcess.First(x => x.Identifier == collision.SecondIdentifier);

                merged.Coordinates.Should().ContainInConsecutiveOrder(firstPreProcessedItem.Coordinates.Concat(secondPreProcessedItem.Coordinates).Distinct());
                if (shouldDefineLeft)
                {
                    merged.Left.Should().NotBeNull();
                    merged.Left!.Coordinates.Should().ContainInConsecutiveOrder(firstPreProcessedItem.Left!.Coordinates.Concat(secondPreProcessedItem.Left!.Coordinates).Distinct());
                }
                else
                {
                    merged.Right.Should().NotBeNull();
                    IEnumerable<Coordinates> expectedRightCoordinates = [];
                    if (direction == 0)
                    {
                        expectedRightCoordinates = firstPreProcessedItem.Right!.Coordinates.Concat(secondPreProcessedItem.Right!.Coordinates).Distinct();
                    }
                    else
                    {
                        expectedRightCoordinates = secondPreProcessedItem.Right!.Coordinates.Concat(firstPreProcessedItem.Right!.Coordinates).Distinct();
                    }
                    merged.Right!.Coordinates.Should().ContainInConsecutiveOrder(expectedRightCoordinates);
                }
            }
        }
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void All_Merged_Into_One_If_They_All_Collide(bool shouldDefineLeft, bool shuffleOrder)
    {
        // Arrange
        var fixture = new Fixture();
        var random = new Random();

        var currentLatitude = fixture.Create<double>();
        var currentLongitude = fixture.Create<double>();

        var streetsToProcess = new List<StreetData>();

        var streetCount = fixture.Create<int>();
        var streetName = fixture.Create<string>();

        var direction = random.Next(3) - 1;

        for (var i = 0; i < streetCount; i++)
        {
            var coordinates = new List<Coordinates>();
            var coordinatesCount = random.Next(5) + 2;

            for (var j = 0; j < coordinatesCount; j++)
            {
                coordinates.Add(new Coordinates(latitude: currentLatitude, longitude: currentLongitude));

                currentLatitude += 0.5;
                currentLongitude += 0.5;
            }

            currentLatitude -= 0.5;
            currentLongitude -= 0.5;

            var createdStreet = fixture.Build<StreetData>()
                .With(x => x.Identifier, Guid.NewGuid().ToString())
                .With(x => x.Name, streetName)
                .With(x => x.Left, shouldDefineLeft ? new StreetSideData(coordinates, fixture.Create<bool>(), fixture.Create<int>(), fixture.Create<int>(), fixture.Create<int>()) : null)
                .With(x => x.Right, shouldDefineLeft ? null : new StreetSideData(direction == 0 ? coordinates : (coordinates as IEnumerable<Coordinates>).Reverse(), fixture.Create<bool>(), fixture.Create<int>(), fixture.Create<int>(), fixture.Create<int>()))
                .With(x => x.IsAscending, true)
                .With(x => x.Direction, direction)
                // It doesn't really matter the exact coordinates, it just has to align with the sides coordinates for the initial sorting in the merger implementation
                .With(x => x.Coordinates, coordinates)
                .With(x => x.MergedStreets, []) // This is required in order to make the test work. Maybe I shoudl redesign this in the future.
                .Create();

            streetsToProcess.Add(createdStreet);
        }

        // Act
        var SUT = new StreetMergerService();

        if (shuffleOrder)
        {
            streetsToProcess = streetsToProcess.OrderBy(a => Guid.NewGuid()).ToList();
        }

        var results = SUT.MergeStreets(streetsToProcess);

        // Assert
        results.Count().Should().Be(1);
        var targetStreet = results.First();

        using (new AssertionScope())
        {
            foreach (var street in streetsToProcess)
            {
                targetStreet.MergedStreets.Should().Contain(street.Identifier);
                targetStreet.Coordinates.Should().ContainInConsecutiveOrder(street.Coordinates);
                if (shouldDefineLeft)
                {
                    targetStreet.Left!.Coordinates.Should().ContainInConsecutiveOrder(street.Left!.Coordinates);
                }
                else
                {
                    targetStreet.Right!.Coordinates.Should().ContainInConsecutiveOrder(street.Right!.Coordinates);
                }
            }
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Merge_Both_Sides_When_They_All_Collide(bool shuffleOrder)
    {
        // Arrange
        var fixture = new Fixture();
        var random = new Random();

        var currentLatitude = fixture.Create<double>();
        var currentLongitude = fixture.Create<double>();

        var streetsToProcess = new List<StreetData>();

        var streetCount = fixture.Create<int>();
        var streetName = fixture.Create<string>();
        var direction = random.Next(3) - 1;

        for (var i = 0; i < streetCount; i++)
        {
            var coordinates = new List<Coordinates>();
            var coordinatesCount = random.Next(5) + 2;

            for (var j = 0; j < coordinatesCount; j++)
            {
                coordinates.Add(new Coordinates(latitude: currentLatitude, longitude: currentLongitude));

                currentLatitude += 0.5;
                currentLongitude += 0.5;
            }

            currentLatitude -= 0.5;
            currentLongitude -= 0.5;

            var createdStreet = fixture.Build<StreetData>()
                .With(x => x.Identifier, Guid.NewGuid().ToString())
                .With(x => x.Name, streetName)
                .With(x => x.Left, new StreetSideData(coordinates, fixture.Create<bool>(), fixture.Create<int>(), fixture.Create<int>(), fixture.Create<int>()))
                .With(x => x.Right, new StreetSideData(direction == 0 ? coordinates : (coordinates as IEnumerable<Coordinates>).Reverse(), fixture.Create<bool>(), fixture.Create<int>(), fixture.Create<int>(), fixture.Create<int>()))
                .With(x => x.IsAscending, true)
                .With(x => x.Direction, direction)
                // It doesn't really matter the exact coordinates, it just has to align with the sides coordinates for the initial sorting in the merger implementation
                .With(x => x.Coordinates, coordinates)
                .With(x => x.MergedStreets, []) // This is required in order to make the test work. Maybe I shoudl redesign this in the future.
                .Create();

            streetsToProcess.Add(createdStreet);
        }

        // Act
        var SUT = new StreetMergerService();

        if (shuffleOrder)
        {
            streetsToProcess = streetsToProcess.OrderBy(a => Guid.NewGuid()).ToList();
        }

        var results = SUT.MergeStreets(streetsToProcess);

        // Assert
        results.Count().Should().Be(1);
        var targetStreet = results.First();

        using (new AssertionScope())
        {
            foreach (var street in streetsToProcess)
            {
                targetStreet.MergedStreets.Should().Contain(street.Identifier);
                targetStreet.Coordinates.Should().ContainInConsecutiveOrder(street.Coordinates);
                targetStreet.Left!.Coordinates.Should().ContainInConsecutiveOrder(street.Left!.Coordinates);
                targetStreet.Right!.Coordinates.Should().ContainInConsecutiveOrder(street.Right!.Coordinates);
            }
        }
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, true)]
    public void Not_Collide_If_Way_Or_Ordering_Are_Not_Same(bool sameOrder, bool sameWay, bool shouldMerge)
    {
        // Arrange
        var fixture = new Fixture();
        var random = new Random();

        var currentLatitude = fixture.Create<double>();
        var currentLongitude = fixture.Create<double>();

        var streetsToProcess = new List<StreetData>();

        var streetName = fixture.Create<string>();
        var firstIsAscending = fixture.Create<bool>();
        var firstDirection = random.Next(3) - 1;

        var firstCoordinates = new List<Coordinates>();
        var firstCoordinatesCount = random.Next(5) + 2;

        var firstFactor = firstIsAscending ? 1 : -1;
        for (var j = 0; j < firstCoordinatesCount; j++)
        {
            firstCoordinates.Add(new Coordinates(latitude: currentLatitude, longitude: currentLongitude));

            currentLatitude += 0.5 * firstFactor;
            currentLongitude += 0.5 * firstFactor;
        }

        currentLatitude -= 0.5 * firstFactor;
        currentLongitude -= 0.5 * firstFactor;

        streetsToProcess.Add(fixture.Build<StreetData>()
            .With(x => x.Identifier, Guid.NewGuid().ToString())
            .With(x => x.Name, streetName)
            .With(x => x.Left, new StreetSideData(firstCoordinates, fixture.Create<bool>(), fixture.Create<int>(), fixture.Create<int>(), fixture.Create<int>()))
            .With(x => x.Right, new StreetSideData(firstDirection == 0 ? firstCoordinates : (firstCoordinates as IEnumerable<Coordinates>).Reverse(), fixture.Create<bool>(), fixture.Create<int>(), fixture.Create<int>(), fixture.Create<int>()))
            .With(x => x.IsAscending, firstIsAscending)
            .With(x => x.Direction, firstDirection)
            // It doesn't really matter the exact coordinates, it just has to align with the sides coordinates for the initial sorting in the merger implementation
            .With(x => x.Coordinates, firstCoordinates)
            .With(x => x.MergedStreets, []) // This is required in order to make the test work. Maybe I shoudl redesign this in the future.
            .Create());

        var secondCoordinates = new List<Coordinates>();
        var secondCoordinatesCount = random.Next(5) + 2;
        var secondIsAscending = sameOrder ? firstIsAscending : !firstIsAscending;

        var secondFactor = secondIsAscending ? 1 : -1;
        for (var j = 0; j < secondCoordinatesCount; j++)
        {
            secondCoordinates.Add(new Coordinates(latitude: currentLatitude, longitude: currentLongitude));

            currentLatitude += 0.5 * secondFactor;
            currentLongitude += 0.5 * secondFactor;
        }

        var secondDirection = sameWay ? firstDirection : (firstDirection == 0 ? 1 : 0);
        streetsToProcess.Add(fixture.Build<StreetData>()
            .With(x => x.Identifier, Guid.NewGuid().ToString())
            .With(x => x.Name, streetName)
            .With(x => x.Left, new StreetSideData(secondCoordinates, fixture.Create<bool>(), fixture.Create<int>(), fixture.Create<int>(), fixture.Create<int>()))
            .With(x => x.Right, new StreetSideData(secondDirection == 0 ? secondCoordinates : (secondCoordinates as IEnumerable<Coordinates>).Reverse(), fixture.Create<bool>(), fixture.Create<int>(), fixture.Create<int>(), fixture.Create<int>()))
            .With(x => x.IsAscending, secondIsAscending)
            .With(x => x.Direction, secondDirection)
            // It doesn't really matter the exact coordinates, it just has to align with the sides coordinates for the initial sorting in the merger implementation
            .With(x => x.Coordinates, secondCoordinates)
            .With(x => x.MergedStreets, []) // This is required in order to make the test work. Maybe I shoudl redesign this in the future.
            .Create());

        // Act
        var SUT = new StreetMergerService();
        var results = SUT.MergeStreets(streetsToProcess);

        // Assert
        if (shouldMerge)
        {
            results.Count().Should().Be(1);
            var targetStreet = results.First();

            using (new AssertionScope())
            {
                foreach (var street in streetsToProcess)
                {
                    targetStreet.MergedStreets.Should().Contain(street.Identifier);
                    targetStreet.Coordinates.Should().ContainInConsecutiveOrder(street.Coordinates);
                    targetStreet.Left!.Coordinates.Should().ContainInConsecutiveOrder(street.Left!.Coordinates);
                    targetStreet.Right!.Coordinates.Should().ContainInConsecutiveOrder(street.Right!.Coordinates);
                }
            }
        }
        else
        {
            results.Count().Should().Be(2);
        }

    }

    private record CollidedItem
    {
        public string FirstIdentifier { get; init; } = string.Empty;

        public string SecondIdentifier { get; init; } = string.Empty;
    }
}
