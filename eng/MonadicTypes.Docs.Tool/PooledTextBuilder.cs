using System.Buffers;
using System.Diagnostics.CodeAnalysis;

namespace MonadicTypes.Tooling;

internal ref struct PooledTextBuilder(Span<char> initialBuffer)
{
    private Span<char> _buffer = initialBuffer;
    private char[]? _rented;

    public int Length { get; private set; }

    public readonly char Last => _buffer[Length - 1];

    public readonly ReadOnlySpan<char> WrittenSpan => _buffer[..Length];

    public void Append(char value)
    {
        EnsureCapacity(1);
        _buffer[Length++] = value;
    }

    public void Append(string? value)
    {
        if (value is not null)
        {
            Append(value.AsSpan());
        }
    }

    public void Append(ReadOnlySpan<char> value)
    {
        EnsureCapacity(value.Length);
        value.CopyTo(_buffer[Length..]);
        Length += value.Length;
    }

    public void Append(int value)
    {
        EnsureCapacity(11);
        _ = value.TryFormat(_buffer[Length..], out int written);
        Length += written;
    }

    public override readonly string ToString() => new(_buffer[..Length]);

    [SuppressMessage("Correctness", "IDISP008:Don't assign member with injected and created disposables", Justification = "Resetting the builder after returning its rented buffer makes a second Dispose a no-op instead of a double return.")]
    public void Dispose()
    {
        char[]? rented = _rented;
        this = default;
        if (rented is not null)
        {
            ArrayPool<char>.Shared.Return(rented);
        }
    }

    private void EnsureCapacity(int additional)
    {
        int required = Length + additional;
        if (required <= _buffer.Length)
        {
            return;
        }

        int capacity = Math.Max(required, Math.Max(256, _buffer.Length * 2));
        char[] replacement = ArrayPool<char>.Shared.Rent(capacity);
        _buffer[..Length].CopyTo(replacement);
        char[]? previous = _rented;
        _buffer = replacement;
        _rented = replacement;
        if (previous is not null)
        {
            ArrayPool<char>.Shared.Return(previous);
        }
    }
}
