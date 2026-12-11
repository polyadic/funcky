namespace Funcky.Test.Monads;

public sealed partial class EitherTest
{
    public sealed class ToResult
    {
        [Fact]
        public void ReturnsOkWhenEitherIsRight()
        {
            Assert.Ok(42, Either<InvalidOperationException, int>.Right(42).ToResult());
        }

        [Fact]
        public void ReturnsTheLeftExceptionAsErrorWhenEitherIsLeft()
        {
            var exception = new InvalidOperationException();
            Assert.Same(exception, Assert.Error(Either<InvalidOperationException, int>.Left(exception).ToResult()));
        }

        [Fact]
        public void RoundTripsAResultThroughToEither()
        {
            var exception = new InvalidOperationException();
            var result = Result<int>.Error(exception);
            Assert.Equal(result, result.ToEither().ToResult());
        }

        [Fact]
        public void ConvertsAnotherLeftTypeAfterSelectLeft()
        {
            var either = Either<string, int>.Left("not found");
            var error = Assert.Error(either.SelectLeft(message => new InvalidOperationException(message)).ToResult());
            Assert.Equal("not found", error.Message);
        }
    }
}
