using System;
using System.Buffers;
using System.Text;
using System.Text.Json;
using MeppLiveEngine.Core;

namespace MeppLiveEngine.Serialization
{
    /// <summary>
    /// 遅延表示予約を含むモーションチャンクを、配信用JSONへ変換します。
    /// </summary>
    public static class PresentationMotionChunkJsonSerializer
    {
        private const int CurrentVersion = 1;

        public static string Serialize(PresentationMotionChunk presentationChunk)
        {
            if (presentationChunk == null)
            {
                throw new ArgumentNullException(nameof(presentationChunk));
            }

            CompactMotionChunk chunk = presentationChunk.MotionChunk;
            ArrayBufferWriter<byte> buffer = new ArrayBufferWriter<byte>();
            using (Utf8JsonWriter writer = new Utf8JsonWriter(buffer))
            {
                writer.WriteStartObject();
                writer.WriteNumber("version", CurrentVersion);
                writer.WriteString("streamId", presentationChunk.StreamId);
                writer.WriteNumber("showStartMs", presentationChunk.ShowStartMilliseconds);
                writer.WriteNumber("delayMs", presentationChunk.PresentationDelayMilliseconds);
                writer.WriteNumber("sequence", chunk.Sequence);
                WriteFrameTimes(writer, chunk);
                WriteTargetIds(writer, chunk);
                WritePositions(writer, chunk);
                WriteRotations(writer, chunk);
                writer.WriteEndObject();
            }

            return Encoding.UTF8.GetString(buffer.WrittenSpan);
        }

        public static PresentationMotionChunk Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("Presentation chunk JSON is required.", nameof(json));
            }

            using (JsonDocument document = JsonDocument.Parse(json))
            {
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    throw new ArgumentException("Presentation chunk JSON root must be an object.", nameof(json));
                }

                int version = ReadRequiredProperty(root, "version").GetInt32();
                if (version != CurrentVersion)
                {
                    throw new ArgumentException("Unsupported presentation chunk JSON version.", nameof(json));
                }

                string? streamId = ReadRequiredProperty(root, "streamId").GetString();
                if (string.IsNullOrWhiteSpace(streamId))
                {
                    throw new ArgumentException("Presentation chunk stream ID is required.", nameof(json));
                }
                int showStartMilliseconds = ReadRequiredProperty(root, "showStartMs").GetInt32();
                int delayMilliseconds = ReadRequiredProperty(root, "delayMs").GetInt32();
                int sequence = ReadRequiredProperty(root, "sequence").GetInt32();
                float[] frameTimes = ReadFloatArray(root, "frameTimes");
                int[] targetIds = ReadIntegerArray(root, "targetIds");
                PositionValue[] positions = ReadPositions(root, frameTimes.Length, targetIds.Length);
                RotationValue[] rotations = ReadRotations(root, frameTimes.Length, targetIds.Length);

                CompactMotionChunk motionChunk = new CompactMotionChunk(
                    sequence,
                    frameTimes,
                    targetIds,
                    positions,
                    rotations);
                return new PresentationMotionChunk(
                    streamId,
                    showStartMilliseconds,
                    delayMilliseconds,
                    motionChunk);
            }
        }

        private static void WriteFrameTimes(Utf8JsonWriter writer, CompactMotionChunk chunk)
        {
            writer.WritePropertyName("frameTimes");
            writer.WriteStartArray();
            for (int frameIndex = 0; frameIndex < chunk.FrameCount; frameIndex++)
            {
                writer.WriteNumberValue(chunk.GetFrameTime(frameIndex));
            }

            writer.WriteEndArray();
        }

        private static void WriteTargetIds(Utf8JsonWriter writer, CompactMotionChunk chunk)
        {
            writer.WritePropertyName("targetIds");
            writer.WriteStartArray();
            for (int targetIndex = 0; targetIndex < chunk.TargetCount; targetIndex++)
            {
                writer.WriteNumberValue(chunk.GetTargetId(targetIndex));
            }

            writer.WriteEndArray();
        }

        private static void WritePositions(Utf8JsonWriter writer, CompactMotionChunk chunk)
        {
            writer.WritePropertyName("positions");
            writer.WriteStartArray();
            for (int frameIndex = 0; frameIndex < chunk.FrameCount; frameIndex++)
            {
                for (int targetIndex = 0; targetIndex < chunk.TargetCount; targetIndex++)
                {
                    PositionValue value = chunk.GetPosition(frameIndex, targetIndex);
                    writer.WriteNumberValue(value.X);
                    writer.WriteNumberValue(value.Y);
                    writer.WriteNumberValue(value.Z);
                }
            }

            writer.WriteEndArray();
        }

        private static void WriteRotations(Utf8JsonWriter writer, CompactMotionChunk chunk)
        {
            writer.WritePropertyName("rotations");
            writer.WriteStartArray();
            for (int frameIndex = 0; frameIndex < chunk.FrameCount; frameIndex++)
            {
                for (int targetIndex = 0; targetIndex < chunk.TargetCount; targetIndex++)
                {
                    RotationValue value = chunk.GetRotation(frameIndex, targetIndex);
                    writer.WriteNumberValue(value.X);
                    writer.WriteNumberValue(value.Y);
                    writer.WriteNumberValue(value.Z);
                    writer.WriteNumberValue(value.W);
                }
            }

            writer.WriteEndArray();
        }

        private static float[] ReadFloatArray(JsonElement root, string name)
        {
            JsonElement values = ReadRequiredArray(root, name);
            float[] result = new float[values.GetArrayLength()];
            for (int index = 0; index < result.Length; index++)
            {
                result[index] = values[index].GetSingle();
            }

            return result;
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
            JsonElement value = ReadRequiredProperty(root, name);
            if (value.ValueKind != JsonValueKind.Array)
            {
                throw new ArgumentException("Presentation chunk JSON property must be an array: " + name);
            }

            return value;
        }

        private static JsonElement ReadRequiredProperty(JsonElement root, string name)
        {
            if (!root.TryGetProperty(name, out JsonElement value))
            {
                throw new ArgumentException("Presentation chunk JSON is missing a required property: " + name);
            }

            return value;
        }
    }
}
