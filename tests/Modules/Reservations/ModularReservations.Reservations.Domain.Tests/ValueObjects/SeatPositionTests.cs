using ModularReservations.Reservations.Domain.Exceptions.Screenings;
using ModularReservations.Reservations.Domain.ValueObjects;

namespace ModularReservations.Reservations.Domain.Tests.ValueObjects;

public class SeatPositionTests
{
    private const int ValidRowNumber = 2;
    private const int ValidNumberInRow = 3;

    private static SeatPosition NewSeatPosition(int rowNumber = ValidRowNumber, int numberInRow = ValidNumberInRow) =>
        new(rowNumber, numberInRow);

    public class Constructor
    {
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Constructor_RowNumberNotPositive_ThrowsInvalidSeatRowNumberException(int rowNumber)
        {
            var result = () => NewSeatPosition(rowNumber: rowNumber);
            Assert.Throws<InvalidSeatRowNumberException>(result);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void Constructor_NumberInRowNotPositive_ThrowsInvalidSeatNumberInRowException(int numberInRow)
        {
            var result = () => NewSeatPosition(numberInRow: numberInRow);
            Assert.Throws<InvalidSeatNumberInRowException>(result);
        }

        [Fact]
        public void Constructor_ValidParameters_CreatesSeatPosition()
        {
            var result = NewSeatPosition();
            Assert.Equal(ValidRowNumber, result.RowNumber);
            Assert.Equal(ValidNumberInRow, result.NumberInRow);
        }
    }

    public class Equality
    {
        [Fact]
        public void Equals_SameRowAndNumberInRow_ReturnsTrue()
        {
            Assert.Equal(NewSeatPosition(), NewSeatPosition());
        }

        [Fact]
        public void Equals_DifferentNumberInRow_ReturnsFalse()
        {
            Assert.NotEqual(NewSeatPosition(), NewSeatPosition(numberInRow: ValidNumberInRow + 1));
        }

        [Fact]
        public void Equals_DifferentRowNumber_ReturnsFalse()
        {
            Assert.NotEqual(NewSeatPosition(), NewSeatPosition(rowNumber: ValidRowNumber + 1));
        }
    }
}
