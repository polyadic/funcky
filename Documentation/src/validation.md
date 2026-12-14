# Validation

*Since Funcky 4.1.0.*

`Validation<TError, TValid>` is either a valid value or at least one error. It looks like
[`Either<TError, TValid>`](./either.md), with one difference that matters: it does not stop at the first error.

A form with a missing name, an invalid email address and a negative quantity should report all three problems, not
just the first one. With `Either` the user fixes the name, submits again, learns about the email address, submits
again, and so on. `Validation` checks independent fields independently and collects every error.

```cs
Validation<string, Person> person = Validation.Zip(
    ValidateName(input.Name),        // Validation<string, string>
    ValidateEmail(input.Email),      // Validation<string, Email>
    ValidateAge(input.Age),          // Validation<string, int>
    (name, email, age) => new Person(name, email, age));

// Invalid(name is missing, 'ann.example.com' is not an email address, age must not be negative)
```

## Creating one

Like `Either`, the cases convert to a validation of any type, so the factory only needs the type of its own case:

```cs
Validation<string, int> Check(int quantity)
    => quantity > 0
        ? Validation.Valid(quantity)
        : Validation.Invalid("The quantity must be at least 1");
```

| Factory                                  | Result                                      |
|------------------------------------------|---------------------------------------------|
| `Validation.Valid(value)`                | valid                                       |
| `Validation.Invalid(error)`              | invalid with one error                      |
| `Validation.Invalid(nonEmptyErrors)`     | invalid with several errors                 |
| `option.ToValidation(error)`             | `None` becomes invalid with `error`         |
| `either.ToValidation()`                  | the left value becomes the only error       |

The errors are a [`NonEmpty<TError>`](./non-empty.md): an invalid validation has at least one error, and the type
says so.

## Independent checks: `Zip`

`Zip` combines validations that do not depend on each other. The result is valid if all of them are; otherwise it has
the errors of all invalid ones, in the order of the arguments, and the function is not called.

```cs
var pair = name.Zip(email);                                    // Validation<string, (string First, Email Second)>
var person = name.Zip(email, (n, e) => new Contact(n, e));     // projects both values
var order = Validation.Zip(customer, lines, address, (c, l, a) => new Order(c, l, a));   // up to 8 validations
```

For a sequence there is `Sequence`, and `Traverse` for a function applied to every element. Both collect the errors of
every element:

```cs
Validation<string, IReadOnlyList<OrderLine>> lines = input.Lines.Traverse(ValidateLine);
```

## Dependent checks: `Then`

Some checks need the result of another one: a date can only be compared once it is parsed. `Then` continues with the
valid value, and stops at the first error, because without a value there is nothing to continue with:

```cs
Validation<string, DateTime> ValidateDate(string text)
    => DateTime.ParseOrNone(text)
        .ToValidation($"'{text}' is not a date")
        .Then(date => date > now
            ? Validation<string, DateTime>.Valid(date)
            : Validation.Invalid("The date lies in the past"));
```

So use `Zip` across fields, and `Then` within one field.

### Why there is no `SelectMany`

A `SelectMany` would have to stop at the first error, just like `Then`. With it, LINQ query syntax would compile, but
silently stop collecting errors:

```cs
// Does not compile, on purpose:
var person = from name in ValidateName(input.Name)
             from email in ValidateEmail(input.Email)   // would only run when the name is valid
             select new Contact(name, email);
```

That is the classic pitfall of validation types. Funcky leaves `SelectMany` out, so independent checks have to use
`Zip`, and a dependent step says that it is one with `Then`. `Select` exists and transforms the valid value.

## Using the result

| Member                                   | Result                                                          |
|------------------------------------------|-----------------------------------------------------------------|
| `Match(invalid: …, valid: …)`, `Switch`  | handles both cases                                              |
| `switch` with `Valid<T>` / `Invalid<E>`  | the same as a pattern match; it is exhaustive                   |
| `GetOrElse(fallback)`                    | the valid value, or a fallback (computed from the errors)       |
| `ValidOrNone()`, `ErrorsOrNone()`        | one side as an `Option`                                         |
| `SelectErrors(selector)`                 | transforms every error, for example into a message              |
| `ToEither()`                             | `Either<NonEmpty<TError>, TValid>`, to continue with `Either`    |
| `Inspect`, `InspectErrors`               | side effects, for example logging                               |

```cs
return Validate(request).Match(
    invalid: errors => Results.BadRequest(errors.Select(error => error.ToString())),
    valid: reservation => Results.Created($"/reservations/{reservation.Id}", reservation));
```

## Serializing to JSON

System.Text.Json writes a validation as an object with one property named after the case; the errors are an array. On
.NET 11 nothing has to be registered; on older frameworks register `ValidationJsonConverter` as described for
[Option](./option.md#serializing-to-json).

```cs
JsonSerializer.Serialize(Validation<string, int>.Valid(42));                                  // {"Valid":42}
JsonSerializer.Serialize(Validation<string, int>.Invalid(NonEmpty.Create("sold out", "late"))); // {"Invalid":["sold out","late"]}
```

This is the shape of the [Either](./either.md#serializing-to-json) format with an array on the invalid side. The property
names follow the options' `PropertyNamingPolicy` and honour `PropertyNameCaseInsensitive`. Anything other than an object
with exactly one of the two properties, and an empty error array, throws a `JsonException`. With a source generated
context, list the error type and the valid type in it; below .NET 11 also add `ValidationJsonConverter<TError, TValid>`.
`ReferenceHandler.Preserve` is not supported, as for [NonEmpty](./non-empty.md#serializing-to-json).

## `Either` or `Validation`?

Use `Validation` where the user should learn about every problem at once: input from forms, requests, configuration
files and imports. Use `Either` (or `Result`) where each step needs the previous one, or where the first error makes
the rest pointless, as in a chain of database calls. `ToEither` and `ToValidation` convert at the boundary.

The [reservation case study](./case-studies/reservation-validation.md) validates a complete request and shows both
kinds of checks together. Mark Seemann explains the idea behind it, the applicative functor, in
[Applicative validation](https://blog.ploeh.dk/2018/11/05/applicative-validation/) and
[An applicative reservation validation example in C#](https://blog.ploeh.dk/2022/07/25/an-applicative-reservation-validation-example-in-c/).
