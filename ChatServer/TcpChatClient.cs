using ClassLibraryJson;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Threading.Tasks;

namespace ChatServer
{
    public class TcpChatClient
    {
        public string Id { get; } = Guid.NewGuid().ToString();
        public string Name { get; set; }

        public NetworkStream NetworkStream { get; }
        public StreamWriter Writer { get;}
        public StreamReader Reader { get;}

        TcpClient client;
        TcpChatListener listener;

        public TcpChatClient(TcpClient client, TcpChatListener listener)
        {
            this.client = client;
            this.listener = listener;

            NetworkStream = client.GetStream();
            Reader = new StreamReader(NetworkStream, Encoding.UTF8, false, 1024, true);
            Writer = new StreamWriter(NetworkStream, Encoding.UTF8, 1024, true) { AutoFlush = true };
        }

        public async Task ProcessAsync()
        {
            try
            {
                string? jsonResponse = await Reader.ReadLineAsync();
                Console.WriteLine($"Received JSON: {jsonResponse}");
                if (!string.IsNullOrEmpty(jsonResponse))
                {
                    var envelopeResponse = JsonHelper.Deserialize<Envelope>(jsonResponse);
                    var data = JsonHelper.Deserialize<LoginRequest>(envelopeResponse.Json);

                    this.Name = data.UserName;

                    string? message = $"{Name} come in to chat";

                    await listener.SendAndFormingMessageToAllAsync(message, this.Id, MessageType.SystemMessage);
                    Console.WriteLine(message);

                    while (true)
                    {
                        try
                        {
                            message = await Reader.ReadLineAsync();

                            if (string.IsNullOrEmpty(message)) continue;

                            envelopeResponse = JsonHelper.Deserialize<Envelope>(message);

                            if(envelopeResponse.RequestType == RequestType.ChatMessage)
                            {
                                await UnpackingChatMessage(envelopeResponse.Json);
                            }
                            else if(envelopeResponse.RequestType == RequestType.CommandMessage)
                            {
                                await UnpackingCommandMessage(envelopeResponse.Json);
                            }
                            Console.WriteLine($"Приняли: {message}");
                        }
                        catch
                        {
                            message = $"{Name} out from chat";
                            Console.WriteLine(message);
                        }
                    }
                }

            }
            catch(Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
            finally
            {
                listener.RemoveClient(this.Id);
            }
        }

        private async Task UnpackingChatMessage(string json)
        {
            var dataChatMess = JsonHelper.Deserialize<ChatMessage>(json);
            await listener.SendAndFormingMessageToAllAsync(dataChatMess, this.Id);
        }
        private async Task UnpackingCommandMessage(string json)
        {
            var command = JsonHelper.Deserialize<CommandMessage>(json);
            await listener.SendAndFormingCommandResponseToClientAsync(command, this.Id);
        }

        public void Close()
        {
            Writer.Close();
            Reader.Close();
            client.Close();
        }
    }
}
