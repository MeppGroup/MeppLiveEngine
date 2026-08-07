using System;
using System.Buffers;
using System.Text;
using System.Text.Json;
using MeppLiveEngine.Core;

namespace MeppLiveEngine.Serialization
{
    /// <summary>
    /// Protocol Version 2の姿勢WindowをJSONへ変換します。
    /// </summary>
    public static class PresentationMotionWindowJsonSerializer
    {
        private const int CurrentVersion = 2;

        public static string Serialize(PresentationMotionWindow window)
        {
            if (window == null)
            {
                throw new ArgumentNullException(nameof(window));
            }

            ArrayBufferWriter<byte> buffer = new ArrayBufferWriter<byte>();
            using (Utf8JsonWriter writer = new Utf8JsonWriter(buffer))
            {
                writer.WriteStartObject();
                writer.WriteNumber("version", CurrentVersion);
                writer.WriteString("streamId", window.StreamId);
                writer.WriteNumber("generation", window.Generation);
                writer.WriteNumber("sequence", window.Sequence);
                writer.WriteNumber("presentationStartUnixMs", window.PresentationStartUnixMilliseconds);
                WriteFrameTimes(writer, window);
                WriteTargetIds(writer, window);
                WritePositions(writer, window);
                WriteRotations(writer, window);
                writer.WriteBoolean("isFinal", window.IsFinal);
                writer.WriteEndObject();
            }

            return Encoding.UTF8.GetString(buffer.WrittenSpan);
        }

        public static PresentationMotionWindow Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("Presentation window JSON is required.", nameof(json));
            }

            try
            {
                using (JsonDocument document = JsonDocument.Parse(json))
                {
                    JsonElement root = document.RootElement;
                    if (root.ValueKind != JsonValueKind.Object)
                    {
                        throw new ArgumentException("Presentation window JSON root must be an object.", nameof(json));
                    }

                    int version = ReadRequiredProperty(root, "version").GetInt32();
                    if (version != CurrentVersion)
                    {
                        throw new ArgumentException("Unsupported presentation window JSON version.", nameof(json));
                    }

                    string? streamId = ReadRequiredProperty(root, "streamId").GetString();
                    if (streamId == null)
                    {
                        throw new ArgumentException("Presentation window stream ID is required.", nameof(json));
                    }

                    int generation = ReadRequiredProperty(root, "generation").GetInt32();
                    int sequence = ReadRequiredProperty(root, "sequence").GetInt32();
                    long presentationStartUnixMilliseconds =
                        ReadRequiredProperty(root, "presentationStartUnixMs").GetInt64();
                    int[] frameTimesMilliseconds = ReadIntegerArray(root, "frameTimesMs");
                    int[] targetIds = ReadIntegerArray(root, "targetIds");
                    if (frameTimesMilliseconds.Length > PresentationMotionWindow.MaximumFrameCount)
                    {
                        throw new ArgumentException("Frame count exceeds the PoC profile maximum.", nameof(json));
                    }

                    if (targetIds.Length != PresentationMotionWindow.RequiredTargetCount)
                    {
                        throw new ArgumentException("The PoC profile requires exactly two target IDs.", nameof(json));
                    }

                    PositionValue[] positions = ReadPositions(
                        root,
                        frameTimesMilliseconds.Length,
                        targetIds.Length);
                    RotationValue[] rotations = ReadRotations(
                        root,
                        frameTimesMilliseconds.Length,
                        targetIds.Length);
                    bool isFinal = ReadRequiredProperty(root, "isFinal").GetBoolean();

                    return new PresentationMotionWindow(
                        streamId,
                        generation,
                        sequence,
                        presentationStartUnixMilliseconds,
                        frameTimesMilliseconds,
                        targetIds,
                        positions,
                        rotations,
                        isFinal);
                }
            }
            catch (JsonException exception)
            {
                throw new ArgumentException("Presentation window JSON is invalid.", nameof(json), exception);
            }
            catch (InvalidOperationException exception)
            {
                throw new ArgumentException("Presentation window JSON contains an invalid value type.", nameof(json), exception);
            }
            catch (FormatException exception)
            {
                throw new ArgumentException("Presentation window JSON contains an invalid number.", nameof(json), exception);
            }
            catch (OverflowException exception)
            {
                throw new ArgumentException("Presentation window JSON contains a number outside the supported range.", nameof(json), exception);
            }
        }

        private static void WriteFrameTimes(Utf8JsonWriter writer, PresentationMotionWindow window)
        {
            writer.WritePropertyName("frameTimesMs");
            writer.WriteStartArray();
            for (int frameIndex = 0; frameIndex < window.FrameCount; frameIndex++)
            {
                writer.WriteNumberValue(window.GetFrameTimeMilliseconds(frameIndex));
            }

            writer.WriteEndArray();
        }

        private static void WriteTargetIds(Utf8JsonWriter writer, PresentationMotionWindow window)
        {
            writer.WritePropertyName("targetIds");
            writer.WriteStartArray();
            for (int targetIndex = 0; targetIndex < window.TargetCount; targetIndex++)
            {
                writer.WriteNumberValue(window.GetTargetId(targetIndex));
            }

            writer.WriteEndArray();
        }

        private static void WritePositions(Utf8JsonWriter writer, PresentationMotionWindow window)
        {
            writer.WritePropertyName("positions");
            writer.WriteStartArray();
            for (int frameIndex = 0; frameIndex < window.FrameCount; frameIndex++)
            {
                for (int targetIndex = 0; targetIndex < window.TargetCount; targetIndex++)
                {
                    PositionValue value = window.GetPosition(frameIndex, targetIndex);
                    writer.WriteNumberValue(value.X);
                    writer.WriteNumberValue(value.Y);
                    writer.WriteNumberValue(value.Z);
                }
            }

            writer.WriteEndArray();
        }

        private static void WriteRotations(Utf8JsonWriter writer, PresentationMotionWindow window)
        {
            writer.WritePropertyName("rotations");
            writer.WriteStartArray();
            for (int frameIndex = 0; frameIndex < window.FrameCount; frameIndex++)
            {
                for (int targetIndex = 0; targetIndex < window.TargetCount; targetIndex++)
                {
                    RotationValue value = window.GetRotation(frameIndex, targetIndex);
                    writer.WriteNumberValue(value.X);
                    writer.WriteNumberValue(value.Y);
                    writer.WriteNumberValue(value.Z);
                    writer.WriteNumberValue(value.W);
                }
            }

            writer.WriteEndArray();
        }

        private static int[] ReadIntegerArray(JsonElement root, string name)
        {
            JsonElement values = ReadRequiredArray(root, name);
            int[] result = new int[values.GetArrayLength()];
            for (int index = 0; index < result.Length; index++)
            {
                result[index] = values[index].GetInt32();
            }

            return result;
        }

        private static PositionValue[] ReadPositions(JsonElement root, int frameCount, int targetCount)
        {
            JsonElement values = ReadRequiredArray(root, "positions");
            int sampleCount = frameCount * targetCount;
            if (values.GetArrayLength() != sampleCount * 3)
            {
                throw new ArgumentException("Position value count does not match frames and targets.");
            }

            PositionValue[] result = new PositionValue[sampleCount];
            for (int sampleIndex = 0; sampleIndex < sampleCount; sampleIndex++)
            {
                int valueIndex = sampleIndex * 3;
                result[sampleIndex] = new PositionValue(
                    values[valueIndex].GetSingle(),
                    values[valueIndex + 1].GetSingle(),
                    values[valueIndex + 2].GetSingle());
            }

            return result;
        }

        private static RotationValue[] ReadRotations(JsonElement root, int frameCount, int targetCount)
        {
            JsonElement values = ReadRequiredArray(root, "rotations");
            int sampleCount = frameCount * targetCount;
            if (values.GetArrayLength() != sampleCount * 4)
            {
                throw new ArgumentException("Rotation value count does not match frames and targets.");
            }

            RotationValue[] result = new RotationValue[sampleCount];
            for (int sampleIndex = 0; sampleIndex < sampleCount; sampleIndex++)
            {
                int valueIndex = sampleIndex * 4;
                result[sampleIndex] = new RotationValue(
                    values[valueIndex].GetSingle(),
                    values[valueIndex + 1].GetSingle(),
                    values[valueIndex + 2].GetSingle(),
                    values[valueIndex + 3].GetSingle());
            }

            return result;
        }

        private static JsonElement ReadRequiredArray(JsonElement root, string name)
        {
            JsonElement property = ReadRequiredProperty(root, name);
            if (property.ValueKind != JsonValueKind.Array)
            {
                throw new ArgumentException($"Property '{name}' must be an array.");
            }

            return property;
        }

        private static JsonElement ReadRequiredProperty(JsonElement root, string name)
        {
            if (!root.TryGetProperty(name, out JsonElement property))
            {
                throw new ArgumentException($"Required property '{name}' is missing.");
            }

            return property;
        }
    }
}
