using System.Diagnostics.CodeAnalysis;
using FsCheck;
using FsCheck.Fluent;
using Funcky.FsCheck;
using Funcky.Test.TestUtilities;
using Xunit.Sdk;

namespace Funcky.Test.Monads;

public sealed class ValidationTest
{
    [Fact]
    public void TheCasesConvertToAValidationOfAnyType()
    {
        Validation<string, int> valid = Validation.Valid(42);
        Validation<string, int> invalid = Validation.Invalid("missing");
        Validation<string, int> severalErrors = Validation.Invalid(NonEmpty.Create("missing", "too long"));

        Assert.Equal(Validation<string, int>.Valid(42), valid);
        Assert.Equal(Validation<string, int>.Invalid("missing"), invalid);
        Assert.Equal(Validation<string, int>.Invalid(NonEmpty.Create("missing", "too long")), severalErrors);
    }

    [Fact]
    public void ASwitchOverTheCasesIsExhaustive()
    {
        Assert.Equal("42", Describe(Validation.Valid(42)));
        Assert.Equal("a, b", Describe(Validation.Invalid(NonEmpty.Create("a", "b"))));

        static string Describe(Validation<string, int> validation)
            => validation switch
            {
                Valid<int>(var number) => number.ToString(),
                Invalid<string>(var errors) => string.Join(", ", errors),
            };
    }

    [Fact]
    public void MatchSelectsTheCase()
    {
        Assert.Equal(42, Validation<string, int>.Valid(42).Match(invalid: _ => 0, valid: Identity));
        Assert.Equal(2, Validation<string, int>.Invalid(NonEmpty.Create("a", "b")).Match(invalid: errors => errors.Count, valid: _ => 0));
    }

    [Fact]
    [SuppressMessage("Funcky", "λ1009:Do not use default to instantiate this type", Justification = "Intentionally creating an invalid instance.")]
    public void ADefaultValidationThrowsButComparesAndPrints()
    {
        var validation = default(Validation<string, int>);

        Assert.Throws<NotSupportedException>(() => validation.Match(invalid: _ => 0, valid: Identity));
        Assert.Throws<NotSupportedException>(() => validation.Select(Identity));
        Assert.Equal(default, validation);
        Assert.Equal(0, validation.GetHashCode());
        Assert.Equal("Uninitialized", validation.ToString());
    }

    [Fact]
    public void ValidationsWithEqualContentAreEqual()
    {
        Assert.Equal(Validation<string, int>.Valid(1), Validation<string, int>.Valid(1));
        Assert.Equal(Validation<string, int>.Invalid(NonEmpty.Create("a", "b")).GetHashCode(), Validation<string, int>.Invalid(NonEmpty.Create("a", "b")).GetHashCode());
        Assert.NotEqual(Validation<string, int>.Invalid("a"), Validation<string, int>.Invalid(NonEmpty.Create("a", "b")));
        Assert.True(Validation<string, string>.Valid("a") != Validation<string, string>.Invalid("a"));
    }

    [Fact]
    public void ToStringShowsTheCase()
    {
        Assert.Equal("Valid(42)", Validation<string, int>.Valid(42).ToString());
        Assert.Equal("Invalid(a, b)", Validation<string, int>.Invalid(NonEmpty.Create("a", "b")).ToString());
    }

    [Fact]
    public void ThenStopsAtTheFirstError()
    {
        var invalid = Validation<string, int>.Invalid("not a number");

        Assert.Equal(invalid.Select(number => number * 2), invalid.Then<int>(_ => throw new XunitException("next was called")));
        Assert.Equal(Validation<string, int>.Invalid("too large"), Validation<string, int>.Valid(1000).Then(CheckRange));
        Assert.Equal(Validation<string, int>.Valid(10), Validation<string, int>.Valid(10).Then(CheckRange));
    }

    [Fact]
    public void ZipCollectsTheErrorsOfBothInOrder()
    {
        var name = Validation<string, string>.Invalid("name missing");
        var age = Validation<string, int>.Invalid(NonEmpty.Create("age negative", "age not a number"));

        Assert.Equal(
            Validation<string, (string, int)>.Invalid(NonEmpty.Create("name missing", "age negative", "age not a number")),
            name.Zip(age));
        Assert.Equal(Validation<string, string>.Invalid("name missing"), name.Zip(Validation<string, int>.Valid(3), (n, a) => n + a));
        Assert.Equal(Validation<string, string>.Valid("Ann3"), Validation<string, string>.Valid("Ann").Zip(Validation<string, int>.Valid(3), (n, a) => n + a));
    }

    [Fact]
    public void TheZipTupleIsNamedLikeLinqZip()
        => Assert.Equal("Ann", Validation<string, string>.Valid("Ann").Zip(Validation<string, int>.Valid(3)).Select(pair => pair.First).GetOrElse(string.Empty));

    [Fact]
    public void ZipOfEightValidationsCollectsEveryError()
    {
        var result = Validation.Zip(
            Invalid<int>("1"),
            Invalid<int>("2"),
            Invalid<int>("3"),
            Invalid<int>("4"),
            Invalid<int>("5"),
            Invalid<int>("6"),
            Invalid<int>("7"),
            Invalid<int>("8"),
            (_, _, _, _, _, _, _, _) => 0);

        Assert.Equal(Validation<string, int>.Invalid(NonEmpty.Create("1", "2", "3", "4", "5", "6", "7", "8")), result);
    }

    [Fact]
    public void ZipOfValidValidationsPassesThemInOrder()
    {
        Assert.Equal(Validation<string, string>.Valid("12"), Validation.Zip(Valid(1), Valid(2), (a, b) => $"{a}{b}"));
        Assert.Equal(Validation<string, string>.Valid("123"), Validation.Zip(Valid(1), Valid(2), Valid(3), (a, b, c) => $"{a}{b}{c}"));
        Assert.Equal(Validation<string, string>.Valid("1234"), Validation.Zip(Valid(1), Valid(2), Valid(3), Valid(4), (a, b, c, d) => $"{a}{b}{c}{d}"));
        Assert.Equal(Validation<string, string>.Valid("12345"), Validation.Zip(Valid(1), Valid(2), Valid(3), Valid(4), Valid(5), (a, b, c, d, e) => $"{a}{b}{c}{d}{e}"));
        Assert.Equal(Validation<string, string>.Valid("123456"), Validation.Zip(Valid(1), Valid(2), Valid(3), Valid(4), Valid(5), Valid(6), (a, b, c, d, e, f) => $"{a}{b}{c}{d}{e}{f}"));
        Assert.Equal(Validation<string, string>.Valid("1234567"), Validation.Zip(Valid(1), Valid(2), Valid(3), Valid(4), Valid(5), Valid(6), Valid(7), (a, b, c, d, e, f, g) => $"{a}{b}{c}{d}{e}{f}{g}"));
        Assert.Equal(Validation<string, string>.Valid("12345678"), Validation.Zip(Valid(1), Valid(2), Valid(3), Valid(4), Valid(5), Valid(6), Valid(7), Valid(8), (a, b, c, d, e, f, g, h) => $"{a}{b}{c}{d}{e}{f}{g}{h}"));
    }

    [Fact]
    public void SequenceCollectsTheErrorsOfAllElements()
    {
        Validation<string, int>[] validations = [Valid(1), Invalid<int>("a"), Valid(3), Invalid<int>("b")];

        var result = validations.Sequence();

        Assert.Equal(NonEmpty.Create("a", "b"), result.ErrorsOrNone().GetOrElse(NonEmpty.Create("none")));
    }

    [Fact]
    public void TraverseReturnsAllValidValues()
    {
        var result = new[] { "1", "2", "3" }.Traverse(text => int.ParseOrNone(text).ToValidation("not a number"));

        Assert.Equal([1, 2, 3], result.GetOrElse([]));
    }

    [Fact]
    public void ConversionsKeepTheCase()
    {
        Assert.Equal(Either<NonEmpty<string>, int>.Right(1), Validation<string, int>.Valid(1).ToEither());
        Assert.Equal(Either<NonEmpty<string>, int>.Left(NonEmpty.Create("a")), Validation<string, int>.Invalid("a").ToEither());
        Assert.Equal(Validation<string, int>.Invalid("a"), Either<string, int>.Left("a").ToValidation());
        Assert.Equal(Validation<string, int>.Valid(1), Either<string, int>.Right(1).ToValidation());
        Assert.Equal(Validation<string, int>.Invalid("missing"), Option<int>.None.ToValidation("missing"));
        Assert.Equal(Validation<string, int>.Valid(1), Option.Some(1).ToValidation<string, int>(() => throw new XunitException("error factory was called")));
        Assert.Some(1, Validation<string, int>.Valid(1).ValidOrNone());
        Assert.None(Validation<string, int>.Valid(1).ErrorsOrNone());
        Assert.None(Validation<string, int>.Invalid("a").ValidOrNone());
    }

    [Fact]
    public void GetOrElseAndInspect()
    {
        var invalid = Validation<string, int>.Invalid(NonEmpty.Create("a", "b"));
        var inspected = new List<string>();

        Assert.Equal(7, invalid.GetOrElse(7));
        Assert.Equal(2, invalid.GetOrElse(errors => errors.Count));
        invalid.Inspect(_ => inspected.Add("valid")).InspectErrors(errors => inspected.AddRange(errors));

        Assert.Equal(["a", "b"], inspected);
    }

    [Fact]
    public void SelectErrorsTransformsEveryError()
        => Assert.Equal(
            Validation<int, string>.Invalid(NonEmpty.Create(1, 2)),
            Validation<string, string>.Invalid(NonEmpty.Create("a", "bb")).SelectErrors(error => error.Length));

    [Fact]
    public void SelectErrorsRejectsANullError()
        => Assert.Throws<InvalidOperationException>(() => Validation<string, int>.Invalid("a").SelectErrors(_ => (string)null!));

    [Fact]
    public void ANullErrorIsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => Validation<string, int>.Invalid((string)null!));
        Assert.Throws<ArgumentNullException>(() => Validation.Invalid((string)null!));
    }

    [Fact]
    [SuppressMessage("Funcky", "λ1009:Do not use default to instantiate this type", Justification = "Intentionally creating an invalid instance.")]
    public void EqualityOnlyComparesTheActiveCase()
    {
        // The equality of NeedsInitialization throws for its default value, which an invalid validation holds as its unused valid value.
        Assert.Equal(Validation<string, NeedsInitialization>.Invalid("a"), Validation<string, NeedsInitialization>.Invalid("a"));
        Assert.Equal(default(Validation<string, NeedsInitialization>), default);
        Assert.Equal(Validation<string, NeedsInitialization>.Valid(new("x")), Validation<string, NeedsInitialization>.Valid(new("x")));
    }

    [Fact]
    public void InspectReturnsTheInspectedValidationEvenWhenTheInspectorReassignsIt()
    {
        var validation = Validation<string, int>.Valid(1);
        Assert.Equal(Validation<string, int>.Valid(1), validation.Inspect(_ => validation = Validation<string, int>.Valid(2)));

        var invalid = Validation<string, int>.Invalid("a");
        Assert.Equal(Validation<string, int>.Invalid("a"), invalid.InspectErrors(_ => invalid = Validation<string, int>.Invalid("b")));
    }

    [Fact]
    public void SequenceIgnoresValidValuesAfterAnError()
        => Assert.Equal(
            Validation<string, IReadOnlyList<int>>.Invalid(NonEmpty.Create("a", "b")),
            new[] { Valid(1), Invalid<int>("a"), Valid(2), Invalid<int>("b"), Valid(3) }.Sequence());

    [FunckyProperty]
    public Property SelectWithIdentityChangesNothing(Validation<string, int> validation)
        => CheckAssert.Equal(validation, validation.Select(Identity));

    [FunckyProperty]
    public Property SelectComposes(Validation<string, int> validation, Func<int, int> first, Func<int, int> second)
        => CheckAssert.Equal(validation.Select(first).Select(second), validation.Select(x => second(first(x))));

    [FunckyProperty]
    public Property ZipHasTheErrorsOfBothInOrder(Validation<string, int> left, Validation<string, int> right)
        => CheckAssert.Equal(
            Errors(left).Concat(Errors(right)).ToNonEmptyOrNone(),
            left.Zip(right).ErrorsOrNone());

    [FunckyProperty]
    public Property ZipIsAssociative(Validation<string, int> a, Validation<string, int> b, Validation<string, int> c)
        => CheckAssert.Equal(
            a.Zip(b).Zip(c, (ab, c) => (ab.First, ab.Second, c)),
            a.Zip(b.Zip(c), (a, bc) => (a, bc.First, bc.Second)));

    [FunckyProperty]
    public Property ZipWithAValidValueOnlyProjects(Validation<string, int> validation, int value)
        => CheckAssert.Equal(validation.Select(x => x + value), validation.Zip(Validation<string, int>.Valid(value), (x, y) => x + y));

    [FunckyProperty]
    public Property ThenWithValidIsSelect(Validation<string, int> validation, Func<int, int> selector)
        => CheckAssert.Equal(validation.Select(selector), validation.Then(x => Validation<string, int>.Valid(selector(x))));

    [FunckyProperty]
    public Property SequenceHasTheErrorsOfAllElements(List<Validation<string, int>> validations)
        => CheckAssert.Equal(
            validations.SelectMany(Errors).ToNonEmptyOrNone(),
            validations.Sequence().ErrorsOrNone());

    private static IEnumerable<string> Errors(Validation<string, int> validation)
        => validation.Match(invalid: errors => errors, valid: _ => Enumerable.Empty<string>());

    private static Validation<string, int> CheckRange(int number)
        => number <= 100
            ? Validation<string, int>.Valid(number)
            : Validation<string, int>.Invalid("too large");

    private static Validation<string, int> Valid(int value) => Validation<string, int>.Valid(value);

    private static Validation<string, T> Invalid<T>(string error)
        where T : notnull
        => Validation<string, T>.Invalid(error);

    private readonly struct NeedsInitialization(string value) : IEquatable<NeedsInitialization>
    {
        private readonly string _value = value;

        public bool Equals(NeedsInitialization other)
            => _value.Equals(other._value, StringComparison.Ordinal);

        public override bool Equals(object? obj) => obj is NeedsInitialization other && Equals(other);

        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(_value);
    }
}
