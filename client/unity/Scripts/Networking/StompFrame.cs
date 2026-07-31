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

            int index = 0;
            int length = rawData.Length;

            while (index < length)
            {
                int nullIndex = rawData.IndexOf('\0', index);
                if (nullIndex == -1)
                {
                    string lastFrame = rawData.Substring(index);
                    if (!string.IsNullOrWhiteSpace(lastFrame))
                    {
                        StompFrame frame = ParseSingleFrame(lastFrame);
                        if (frame != null) frames.Add(frame);
                    }
                    break;
                }

                string frameStr = rawData.Substring(index, nullIndex - index);
                if (!string.IsNullOrWhiteSpace(frameStr))
                {
                    StompFrame frame = ParseSingleFrame(frameStr);
                    if (frame != null) frames.Add(frame);
                }

                index = nullIndex + 1;
            }

            return frames;
        }

        private static StompFrame ParseSingleFrame(string rawFrame)
        {
            if (string.IsNullOrWhiteSpace(rawFrame)) return null;

            int index = 0;
            int length = rawFrame.Length;

            // Skip any leading whitespace/newlines
            while (index < length && char.IsWhiteSpace(rawFrame[index]))
            {
                index++;
            }

            if (index >= length) return null;

            // Read Command
            int cmdStart = index;
            while (index < length && rawFrame[index] != '\n' && rawFrame[index] != '\r')
            {
                index++;
            }

            string command = rawFrame.Substring(cmdStart, index - cmdStart).Trim();
            if (string.IsNullOrEmpty(command)) return null;

            StompFrame frame = new StompFrame(command);

            // Skip newline character(s)
            if (index < length && rawFrame[index] == '\r') index++;
            if (index < length && rawFrame[index] == '\n') index++;

            // Read Headers
            while (index < length)
            {
                // Check if we hit an empty line (end of headers)
                if (index < length && rawFrame[index] == '\n')
                {
                    index++;
                    break;
                }
                if (index + 1 < length && rawFrame[index] == '\r' && rawFrame[index + 1] == '\n')
                {
                    index += 2;
                    break;
                }

                // Read line
                int lineStart = index;
                while (index < length && rawFrame[index] != '\n' && rawFrame[index] != '\r')
                {
                    index++;
                }

                int lineEnd = index;
                // Skip newline
                if (index < length && rawFrame[index] == '\r') index++;
                if (index < length && rawFrame[index] == '\n') index++;

                int colonIndex = -1;
                for (int i = lineStart; i < lineEnd; i++)
                {
                    if (rawFrame[i] == ':')
                    {
                        colonIndex = i;
                        break;
                    }
                }

                if (colonIndex > 0)
                {
                    string key = rawFrame.Substring(lineStart, colonIndex - lineStart).Trim();
                    string value = rawFrame.Substring(colonIndex + 1, lineEnd - colonIndex - 1).Trim();
                    frame.SetHeader(key, value);
                }
            }

            // Read Body
            if (index < length)
            {
                frame.Body = rawFrame.Substring(index).TrimEnd('\n', '\r', '\0');
            }

            return frame;
        }
    }
}
