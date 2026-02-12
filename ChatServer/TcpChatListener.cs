using ClassLibraryJson;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace ChatServer
{
    public class TcpChatListener
    {
        readonly int port;

        TcpListener listener;
        List<TcpChatClient> clients;

        public TcpChatListener(int port = 8000)
        {
            this.port = port;

            listener = new TcpListener(IPAddress.Any, this.port);
            clients = new List<TcpChatClient>();
        }

        public async Task ListenAsync()
        {
            try
            {
                listener.Start();
                Console.WriteLine($"Server {listener.LocalEndpoint.ToString()}");
                while ( true )
                {
                    TcpClient tcpClient = await listener.AcceptTcpClientAsync();
                    TcpChatClient client = new TcpChatClient(tcpClient, this);
                    clients.Add(client);
                    Task.Run(client.ProcessAsync);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
            finally
            {
                Disconnect();
            }
        }

        public async Task SendMessageToAllAsync(string message, string id, TypeMessage type)
        {
            string fromName = clients.FirstOrDefault(c => c.Id == id)!.Name;
            foreach (var client in clients)
            {
                if (client.Id != id)
                {
                    ChatMessageServerResponse serverResponse = new ChatMessageServerResponse()
                    { 
                        Success = true,
                        UserNameSender = fromName,
                        Type = type,
                        Message = message
                    };

                    string json = JsonHelper.Serialize(serverResponse);

                    await client.Writer.WriteLineAsync(json);
                    await client.Writer.FlushAsync();
                }
            }
        }

        //public async Task SendMessageToClientAsync(string message, string fromId, string toId)
        //{
        //    string fromName = clients.FirstOrDefault(c => c.Id == fromId)!.Name;
        //    var toClient = clients.FirstOrDefault(c=>c.Id == toId);
        //    await toClient!.Writer.WriteLineAsync($"Message: {fromName}: {message}");
        //    await toClient!.Writer.FlushAsync();
        //}

        public void RemoveClient(string id)
        {
            var client = clients.FirstOrDefault(c=>c.Id==id);
            if(client is not null)
            {
                clients.Remove(client);
            }
            client?.Close();
        }

        void Disconnect()
        {
            foreach(var client in clients)
            {
                client.Close();
            }
            clients.Clear();
            listener.Stop();
        }
    }
}
