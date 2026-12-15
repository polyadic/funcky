using System.Text.Json;

namespace Funcky.Test.TestUtilities;

/// <summary>Counts how often serializing through a <see cref="Utf8JsonWriter"/> over a stream flushes that stream: every
/// <c>JsonSerializer.Serialize</c> call on the writer flushes it when it ends, so a converter that serializes its content with calls of
/// its own flushes once per call (#1116).</summary>
internal static class StreamFlushes
{
    public static int Count(Action<Utf8JsonWriter> serialize)
    {
        using var stream = new FlushCountingStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            serialize(writer);
        }

        return stream.Flushes;
    }

    private sealed class FlushCountingStream : MemoryStream
    {
        public int Flushes { get; private set; }

        public override void Flush()
        {
            Flushes++;
            base.Flush();
        }

        public override Task FlushAsync(CancellationToken cancellationToken)
        {
            Flushes++;
            return base.FlushAsync(cancellationToken);
        }
    }
}
