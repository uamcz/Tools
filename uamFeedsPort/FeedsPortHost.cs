using System;
using System.IO;
using System.Text;
using Microsoft.Feeds.Interop;

namespace UAM.Tools
{
    class FeedsPortHost
    {
        private FeedsManager _feeds = new FeedsManager();
        private const int MaxResponseSize = 1024 * 1024 * 1024;

        public void Run()
        {
            using (var reader = new BinaryReader(Console.OpenStandardInput(), Encoding.UTF8))
            using (var writer = new BinaryWriter(Console.OpenStandardOutput(), Encoding.UTF8))
            {
                string request = ReadMessage(reader);
                string response = OnMessageReceived(request);
                WriteMessage(writer, response);
            }
        }

        private void WriteMessage(BinaryWriter writer, string message)
        {
            writer.Write(message.Length);
            writer.Write(message.ToCharArray());
        }

        private string ReadMessage(BinaryReader reader)
        {
            int length = checked((int)reader.ReadUInt32());
            char[] chars = reader.ReadChars(length);
            string message = new string(chars);
            return message;
        }

        private string OnMessageReceived(string request)
        {
            //switch (request)
            //{
            //    case "list":

            //}

            return request;
        }
    }
}
