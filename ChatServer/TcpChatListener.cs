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

        public async Task SendAndFormingMessageToAllAsync(ChatMessage chatMessage, string id)
        {
            string fromName = clients.FirstOrDefault(c => c.Id == id)!.Name;
            ChatMessageServerResponse serverResponse = new ChatMessageServerResponse()
            {
                Success = true,
                UserNameSender = fromName,
                Type = chatMessage.Type,
                Message = chatMessage.Message
            };
            await SendMessageToAllAsync(serverResponse, id);
        }
        public async Task SendAndFormingMessageToAllAsync(string message, string id, MessageType type)
        {
            string fromName = clients.FirstOrDefault(c => c.Id == id)!.Name;
            ChatMessageServerResponse serverResponse = new ChatMessageServerResponse()
            {
                Success = true,
                UserNameSender = fromName,
                Type = type,
                Message = message
            };
            await SendMessageToAllAsync(serverResponse, id);
        }

        private async Task SendMessageToAllAsync(ChatMessageServerResponse serverResponse, string id)
        {
            string jsonServerResponse = JsonHelper.Serialize(serverResponse);
            string json = JsonHelper.Serialize(new Envelope() { RequestType = RequestType.ChatMessage, Json = jsonServerResponse });

            foreach (var client in clients)
            {
                if (client.Id != id)
                {
                    Console.WriteLine($"Отправили: {json}");
                    await client.Writer.WriteLineAsync(json);
                    await client.Writer.FlushAsync();
                }
            }
        }

        public async Task SendAndFormingCommandResponseToClientAsync(CommandMessage command, string id)
        {
            CommandResponse response = new CommandResponse();
            switch (command.Command)
            {
                case CommandType.GetUsers:
                    response = FormingCommandGetUsers();
                    break;
                default:
                    response = new()
                    {
                        Success = false,
                        OriginalCommand = command.Command,
                        Result = null,
                        ErrorMessage = $"Command [{command.Command}] it doesn't have a handler."
                    };
                    break;
            }
            await SendCommandResponseToClientAsync(response, id);
        }

        private CommandResponse FormingCommandGetUsers()
        {
            List<String> usersName = new List<String>();

            foreach (var client in clients)
                usersName.Add(client.Name);

            CommandResponse commandResponse = new()
            {
                Success = true,
                OriginalCommand = CommandType.GetUsers,
                Result = usersName
            };
            
            return commandResponse;
        }

        private async Task SendCommandResponseToClientAsync(CommandResponse commandResponse, string toId)
        {
            var toClient = clients.FirstOrDefault(c => c.Id == toId);

            string jsonServerResponse = JsonHelper.Serialize(commandResponse);
            string json = JsonHelper.Serialize(new Envelope() { RequestType = RequestType.CommandMessage, Json = jsonServerResponse });

            Console.WriteLine($"Отправили: {json}");
            await toClient!.Writer.WriteLineAsync(json);
            await toClient!.Writer.FlushAsync();
        }

        //public async Task SendMessageToClientAsync(string message, string fromId, string toId)
        //{
        //    string fromName = clients.FirstOrDefault(c => c.Id == fromId)!.Name;
        //    var toClient = clients.FirstOrDefault(c => c.Id == toId);
        //    await toClient!.Writer.WriteLineAsync($"Message: {fromName}: {message}");
        //    await toClient!.Writer.FlushAsync();
        //}

        //public async Task SendMessageToClientFromSystemAsync(string message, string id, MessageType type)
        //{
        //    string toName = clients.FirstOrDefault(c => c.Id == id)!.Name;
        //    var toClien = clients.FirstOrDefault(c => c.Id == id);

        //    ChatMessageServerResponse serverResponse = new ChatMessageServerResponse()
        //    {
        //        Success = true,
        //        UserNameSender = toName,
        //        Type = type,
        //        Message = message
        //    };

        //    string json = JsonHelper.Serialize(serverResponse);

        //    await toClien!.Writer.WriteLineAsync(json);
        //    await toClien.Writer.FlushAsync();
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
