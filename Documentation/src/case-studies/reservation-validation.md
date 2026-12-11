# Validating a reservation

*Since Funcky 4.1.0.*

A restaurant accepts table reservations over HTTP. A request arrives as four strings, and the code should turn it into
a `Reservation` or answer with `400 Bad Request`, listing **every** problem with the request, not just the first one.
The idea and the domain follow Mark Seemann's
[applicative reservation validation example](https://blog.ploeh.dk/2022/07/25/an-applicative-reservation-validation-example-in-c/);
this is how it looks with Funcky's [`Validation`](../validation.md).

```cs
public sealed record ReservationRequest(string At, string Email, string Name, string Quantity);

public sealed record Reservation(DateTime At, Email Email, string Name, int Quantity);
```

The rules: `At` is a date in the future, `Email` contains an `@`, `Quantity` is a whole number of at least 1. `Name` may
be anything, also empty.

## Errors with a field

A plain `string` would do as error type, but an error that names its field lets the client show it next to the input:

```cs
public sealed record ValidationError(string Field, string Message)
{
    public override string ToString() => $"{Field}: {Message}";
}
```

## One field: dependent checks with `Then`

The date has two checks, and the second one needs the result of the first: a text that is not a date cannot lie in the
past. `ParseOrNone` gives an `Option`, `ToValidation` names the error for `None`, and `Then` continues with the parsed
date. If parsing failed, `Then` does not call the range check, so a field reports at most one error here:

```cs
private static Validation<ValidationError, DateTime> ValidateAt(string at, DateTime now)
    => DateTime.ParseOrNone(at, CultureInfo.InvariantCulture)
        .ToValidation(new ValidationError("at", $"'{at}' is not a date"))
        .Then(date => date > now
            ? Validation<ValidationError, DateTime>.Valid(date)
            : Validation.Invalid(new ValidationError("at", "lies in the past")));
```

The quantity works the same way, and the email address has a single check:

```cs
private static Validation<ValidationError, Email> ValidateEmail(string email)
    => email.Contains('@')
        ? Validation<ValidationError, Email>.Valid(new Email(email))
        : Validation.Invalid(new ValidationError("email", $"'{email}' is not an email address"));
```

## All fields: independent checks with `Zip`

The fields do not depend on each other, so all of them are checked, and `Zip` collects the errors of every invalid
one. Only if all are valid does it call the function that builds the reservation:

```cs
public static Validation<ValidationError, Reservation> Validate(ReservationRequest request, DateTime now)
    => Validation.Zip(
        ValidateAt(request.At, now),
        ValidateEmail(request.Email),
        ValidateQuantity(request.Quantity),
        (at, email, quantity) => new Reservation(at, email, request.Name, quantity));
```

With `Either` and LINQ query syntax the same method would look almost identical, but it would stop at the first
invalid field. `Validation` has no `SelectMany`, so that version does not even compile: the choice between "stop" and
"collect" is visible in the code, as `Then` or `Zip`.

## The answer

```text
201 Created: Reservation { At = 14.03.2027 19:00:00, Email = Email { Address = ann@example.com }, Name = Ann, Quantity = 4 }
400 Bad Request:
  at: lies in the past
  email: 'ann.example.com' is not an email address
  quantity: must be at least 1
400 Bad Request:
  at: 'tomorrow' is not a date
  email: '' is not an email address
  quantity: 'many' is not a number
```

The second request breaks a rule in every field and gets all three errors in one answer. The third shows `Then` at
work: `'tomorrow'` is not a date, so there is no "lies in the past" error for it.

## The full program

```cs
using System.Globalization;
using Funcky;
using Funcky.Extensions;
using Funcky.Monads;

var requests = new ReservationRequest[]
{
    new("2027-03-14 19:00", "ann@example.com", "Ann", "4"),
    new("2020-01-01 19:00", "ann.example.com", "Ann", "0"),
    new("tomorrow", "", "", "many"),
};

foreach (var request in requests)
{
    Console.WriteLine(ReservationValidation.Validate(request, now: new DateTime(2027, 1, 1)).Match(
        invalid: errors => $"400 Bad Request:{Environment.NewLine}  {errors.JoinToString($"{Environment.NewLine}  ")}",
        valid: reservation => $"201 Created: {reservation}"));
}

public sealed record ReservationRequest(string At, string Email, string Name, string Quantity);

public sealed record Reservation(DateTime At, Email Email, string Name, int Quantity);

public sealed record Email(string Address);

public sealed record ValidationError(string Field, string Message)
{
    public override string ToString() => $"{Field}: {Message}";
}

public static class ReservationValidation
{
    public static Validation<ValidationError, Reservation> Validate(ReservationRequest request, DateTime now)
        => Validation.Zip(
            ValidateAt(request.At, now),
            ValidateEmail(request.Email),
            ValidateQuantity(request.Quantity),
            (at, email, quantity) => new Reservation(at, email, request.Name, quantity));

    private static Validation<ValidationError, DateTime> ValidateAt(string at, DateTime now)
        => DateTime.ParseOrNone(at, CultureInfo.InvariantCulture)
            .ToValidation(new ValidationError("at", $"'{at}' is not a date"))
            .Then(date => date > now
                ? Validation<ValidationError, DateTime>.Valid(date)
                : Validation.Invalid(new ValidationError("at", "lies in the past")));

    private static Validation<ValidationError, Email> ValidateEmail(string email)
        => email.Contains('@')
            ? Validation<ValidationError, Email>.Valid(new Email(email))
            : Validation.Invalid(new ValidationError("email", $"'{email}' is not an email address"));

    private static Validation<ValidationError, int> ValidateQuantity(string quantity)
        => int.ParseOrNone(quantity)
            .ToValidation(new ValidationError("quantity", $"'{quantity}' is not a number"))
            .Then(number => number > 0
                ? Validation<ValidationError, int>.Valid(number)
                : Validation.Invalid(new ValidationError("quantity", "must be at least 1")));
}
```
