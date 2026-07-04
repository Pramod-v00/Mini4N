using System;
using System.Collections.Generic;
using System.Text;

namespace MinigamePlatform.Networking
{
    public class StompFrame
    {
        public string Command { get; set; }
        public Dictionary<string, string> Headers { get; } = new Dictionary<string, string>();
        public string Body { get; set; }

        public StompFrame() { }

        public StompFrame(string command)
        {
            Command = command;
        }

        public void SetHeader(string key, string value)
        {
            Headers[key] = value;
        }

        public string GetHeader(string key)
        {
            return Headers.TryGetValue(key, out string value) ? value : null;
        }

        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(Command).Append('\n');
            
            foreach (var header in Headers)
            {
                sb.Append(header.Key).Append(':').Append(header.Value).Append('\n');
            }
            
            sb.Append('\n'); // blank line between headers and body
            
            if (!string.IsNullOrEmpty(Body))
            {
                sb.Append(Body);
            }
            
            sb.Append('\0'); // null character to terminate STOMP frame
            return sb.ToString();
        }

        public static List<StompFrame> ParseFrames(string rawData)
        {
            List<StompFrame> frames = new List<StompFrame>();
            if (string.IsNullOrEmpty(rawData)) return frames;

            // Split by the null character which terminates each STOMP frame
            string[] rawFrames = rawData.Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string rawFrame in rawFrames)
            {
                if (string.IsNullOrWhiteSpace(rawFrame)) continue;

                StompFrame frame = ParseSingleFrame(rawFrame);
                if (frame != null)
                {
                    frames.Add(frame);
                }
            }

            return frames;
        }

        private static StompFrame ParseSingleFrame(string rawFrame)
        {
            // Normalize line endings
            string normalized = rawFrame.Replace("\r\n", "\n");
            
            // Read lines
            string[] lines = normalized.Split('\n');
            if (lines.Length == 0) return null;

            int lineIndex = 0;
            // Find command (skip leading newlines if any)
            string command = "";
            while (lineIndex < lines.Length)
            {
                string line = lines[lineIndex].Trim();
                if (!string.IsNullOrEmpty(line))
                {
                    command = line;
                    lineIndex++;
                    break;
                }
                lineIndex++;
            }

            if (string.IsNullOrEmpty(command)) return null;

            StompFrame frame = new StompFrame(command);

            // Read headers
            while (lineIndex < lines.Length)
            {
                string line = lines[lineIndex];
                if (string.IsNullOrEmpty(line))
                {
                    // Empty line marks end of headers
                    lineIndex++;
                    break;
                }

                int colonIndex = line.IndexOf(':');
                if (colonIndex > 0)
                {
                    string key = line.Substring(0, colonIndex).Trim();
                    string value = line.Substring(colonIndex + 1).Trim();
                    frame.SetHeader(key, value);
                }
                lineIndex++;
            }

            // Read body
            if (lineIndex < lines.Length)
            {
                StringBuilder bodyBuilder = new StringBuilder();
                for (int i = lineIndex; i < lines.Length; i++)
                {
                    bodyBuilder.Append(lines[i]);
                    if (i < lines.Length - 1)
                    {
                        bodyBuilder.Append('\n');
                    }
                }
                frame.Body = bodyBuilder.ToString().TrimEnd('\n');
            }

            return frame;
        }
    }
}
