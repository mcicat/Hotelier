using System;

namespace Hotelier.Core.Utils;

public readonly struct Option<T>
{
    private readonly T? _value;
    public bool HasValue { get; }
    public T Value => HasValue ? _value! : throw new InvalidOperationException("Option has no value.");

    private Option(T? value, bool hasValue)
    {
        _value = value;
        HasValue = hasValue;
    }

    public static Option<T> Some(T value) => new(value, true);
    public static Option<T> None() => new(default, false);

    public Option<TResult> Map<TResult>(Func<T, TResult> mapper) =>
        HasValue ? Option<TResult>.Some(mapper(Value)) : Option<TResult>.None();

    public Option<TResult> Bind<TResult>(Func<T, Option<TResult>> binder) =>
        HasValue ? binder(Value) : Option<TResult>.None();

    public T UnwrapOr(T fallback) => HasValue ? Value : fallback;
    public T UnwrapOrDefault() => HasValue ? Value : default!;

    public TResult Match<TResult>(Func<T, TResult> some, Func<TResult> none) =>
        HasValue ? some(Value) : none();

    public override string ToString() => HasValue ? $"Some({Value})" : "None";

    public static implicit operator Option<T>(T value) => value is null ? None() : Some(value);
}

public static class Option
{
    public static Option<T> Some<T>(T value) => Option<T>.Some(value);
    public static Option<T> None<T>() => Option<T>.None();
}
