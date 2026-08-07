using System;
using System.Buffers;
using System.Text;
using System.Text.Json;
using MeppLiveEngine.Core;

namespace MeppLiveEngine.Serialization
{
    /// <summary>
    /// PerformerTimelineを外部保存・送信可能なJSONに変換します。
    /// このクラスはUdonSharpでは使用せず、制作ツールまたは将来の中継層で使用します。
    /// </summary>
    public static class PerformerTimelineJsonSerializer
    {
        private const int CurrentVersion = 1;

        public static string Serialize(PerformerTimeline timeline)
        {
            if (timeline == null)
            {
                throw new ArgumentNullException(nameof(timeline));
            }

            ArrayBufferWriter<byte> buffer = new ArrayBufferWriter<byte>();
            using (Utf8JsonWriter writer = new Utf8JsonWriter(buffer))
            {
                writer.WriteStartObject();
                writer.WriteNumber("version", CurrentVersion);
                WritePositionTracks(writer, timeline.GetPositionTracks());
                WriteRotationTracks(writer, timeline.GetRotationTracks());
                writer.WriteEndObject();
            }

            return Encoding.UTF8.GetString(buffer.WrittenSpan);
        }

        public static PerformerTimeline Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("Timeline JSON is required.", nameof(json));
            }

            using (JsonDocument document = JsonDocument.Parse(json))
            {
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    throw new ArgumentException("Timeline JSON root must be an object.", nameof(json));
                }

                int version = ReadRequiredProperty(root, "version").GetInt32();
                if (version != CurrentVersion)
                {
                    throw new ArgumentException("Unsupported timeline JSON version.", nameof(json));
                }

                PositionTrack[] positionTracks = ReadPositionTracks(ReadRequiredProperty(root, "positionTracks"));
                RotationTrack[] rotationTracks = ReadRotationTracks(ReadRequiredProperty(root, "rotationTracks"));
                return new PerformerTimeline(positionTracks, rotationTracks);
            }
        }

        private static void WritePositionTracks(Utf8JsonWriter writer, PositionTrack[] tracks)
        {
            writer.WritePropertyName("positionTracks");
            writer.WriteStartArray();

            for (int index = 0; index < tracks.Length; index++)
            {
                writer.WriteStartObject();
                writer.WriteNumber("targetId", tracks[index].TargetId);
                writer.WritePropertyName("keyframes");
                writer.WriteStartArray();

                PositionKeyframe[] keyframes = tracks[index].GetKeyframes();
                for (int keyframeIndex = 0; keyframeIndex < keyframes.Length; keyframeIndex++)
                {
                    writer.WriteStartObject();
                    writer.WriteNumber("time", keyframes[keyframeIndex].Time);
                    writer.WriteNumber("x", keyframes[keyframeIndex].Value.X);
                    writer.WriteNumber("y", keyframes[keyframeIndex].Value.Y);
                    writer.WriteNumber("z", keyframes[keyframeIndex].Value.Z);
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        private static void WriteRotationTracks(Utf8JsonWriter writer, RotationTrack[] tracks)
        {
            writer.WritePropertyName("rotationTracks");
            writer.WriteStartArray();

            for (int index = 0; index < tracks.Length; index++)
            {
                writer.WriteStartObject();
                writer.WriteNumber("targetId", tracks[index].TargetId);
                writer.WritePropertyName("keyframes");
                writer.WriteStartArray();

                RotationKeyframe[] keyframes = tracks[index].GetKeyframes();
                for (int keyframeIndex = 0; keyframeIndex < keyframes.Length; keyframeIndex++)
                {
                    writer.WriteStartObject();
                    writer.WriteNumber("time", keyframes[keyframeIndex].Time);
                    writer.WriteNumber("x", keyframes[keyframeIndex].Value.X);
                    writer.WriteNumber("y", keyframes[keyframeIndex].Value.Y);
                    writer.WriteNumber("z", keyframes[keyframeIndex].Value.Z);
                    writer.WriteNumber("w", keyframes[keyframeIndex].Value.W);
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        private static PositionTrack[] ReadPositionTracks(JsonElement tracksElement)
        {
            EnsureArray(tracksElement, "positionTracks");
            PositionTrack[] tracks = new PositionTrack[tracksElement.GetArrayLength()];

            for (int index = 0; index < tracks.Length; index++)
            {
                JsonElement trackElement = tracksElement[index];
                int targetId = ReadRequiredProperty(trackElement, "targetId").GetInt32();
                JsonElement keyframesElement = ReadRequiredProperty(trackElement, "keyframes");
                EnsureArray(keyframesElement, "position keyframes");
                PositionKeyframe[] keyframes = new PositionKeyframe[keyframesElement.GetArrayLength()];

                for (int keyframeIndex = 0; keyframeIndex < keyframes.Length; keyframeIndex++)
                {
                    JsonElement keyframeElement = keyframesElement[keyframeIndex];
                    keyframes[keyframeIndex] = new PositionKeyframe(
                        ReadRequiredProperty(keyframeElement, "time").GetSingle(),
                        new PositionValue(
                            ReadRequiredProperty(keyframeElement, "x").GetSingle(),
                            ReadRequiredProperty(keyframeElement, "y").GetSingle(),
                            ReadRequiredProperty(keyframeElement, "z").GetSingle()));
                }

                tracks[index] = new PositionTrack(targetId, keyframes);
            }

            return tracks;
        }

        private static RotationTrack[] ReadRotationTracks(JsonElement tracksElement)
        {
            EnsureArray(tracksElement, "rotationTracks");
            RotationTrack[] tracks = new RotationTrack[tracksElement.GetArrayLength()];

            for (int index = 0; index < tracks.Length; index++)
            {
                JsonElement trackElement = tracksElement[index];
                int targetId = ReadRequiredProperty(trackElement, "targetId").GetInt32();
                JsonElement keyframesElement = ReadRequiredProperty(trackElement, "keyframes");
                EnsureArray(keyframesElement, "rotation keyframes");
                RotationKeyframe[] keyframes = new RotationKeyframe[keyframesElement.GetArrayLength()];

                for (int keyframeIndex = 0; keyframeIndex < keyframes.Length; keyframeIndex++)
                {
                    JsonElement keyframeElement = keyframesElement[keyframeIndex];
                    keyframes[keyframeIndex] = new RotationKeyframe(
                        ReadRequiredProperty(keyframeElement, "time").GetSingle(),
                        new RotationValue(
                            ReadRequiredProperty(keyframeElement, "x").GetSingle(),
                            ReadRequiredProperty(keyframeElement, "y").GetSingle(),
                            ReadRequiredProperty(keyframeElement, "z").GetSingle(),
                            ReadRequiredProperty(keyframeElement, "w").GetSingle()));
                }

                tracks[index] = new RotationTrack(targetId, keyframes);
            }

            return tracks;
        }

        private static JsonElement ReadRequiredProperty(JsonElement element, string name)
        {
            JsonElement value;
            if (!element.TryGetProperty(name, out value))
            {
                throw new ArgumentException("Timeline JSON is missing a required property: " + name);
            }

            return value;
        }

        private static void EnsureArray(JsonElement element, string name)
        {
            if (element.ValueKind != JsonValueKind.Array)
            {
                throw new ArgumentException("Timeline JSON property must be an array: " + name);
            }
        }
    }
}
