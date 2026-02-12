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
                string jsonresponse = await Reader.ReadLineAsync();
                Console.WriteLine($"Received JSON: {jsonresponse}");
                if (!string.IsNullOrEmpty(jsonresponse))
                {
                    var data = JsonHelper.Deserialize<LoginRequest>(jsonresponse);

                    this.Name = data.UserName;

                    string? message = $"[{Name}] come in to chat";

                    await listener.SendMessageToAllAsync(message, this.Id, TypeMessage.SystemMessage);
                    Console.WriteLine(message);

                    while (true)
                    {
                        try
                        {
                            message = await Reader.ReadLineAsync();

                            if (string.IsNullOrEmpty(message)) continue;

                            var dataMess = JsonHelper.Deserialize<ChatMessage>(message);

                            if(dataMess.Type == TypeMessage.Message)
                                await listener.SendMessageToAllAsync(dataMess.Message, 
                                                                     this.Id, 
                                                                     TypeMessage.Message);

                            if (dataMess.Type == TypeMessage.SystemMessage)
                                await listener.SendMessageToAllAsync(dataMess.Message, 
                                                                     this.Id, 
                                                                     TypeMessage.SystemMessage);
                            
                            Console.WriteLine(message);
                        }
                        catch
                        {
                            message = $"{Name} out from chat";
                            await listener.SendMessageToAllAsync(message, this.Id, TypeMessage.SystemMessage);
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

        public void Close()
        {
            Writer.Close();
            Reader.Close();
            client.Close();
        }
    }
}
