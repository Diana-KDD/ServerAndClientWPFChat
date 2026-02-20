using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using ClassLibraryJson;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ChatWPF
{
    public partial class MainWindow
    {
        private async Task LoadingClientAsync()
        {
            try
            {
                Client = new TcpClient();
                await Client.ConnectAsync(ServerHost, Port);
                var stream = Client.GetStream();

                Reader = new StreamReader(stream, Encoding.UTF8, false, 1024, true);
                Writer = new StreamWriter(stream, Encoding.UTF8, 1024, true) { AutoFlush = true };

                if (Reader is null || Writer is null) return;

                LoginRequest loginRequest = new LoginRequest() { ServerHost = ServerHost, UserName = UserName };
                string loginRequestJson = JsonHelper.Serialize(loginRequest);

                await SendMessageAsync(RequestType.Login, loginRequestJson);
                Task.Run(() => RecriveMessageAsync());

                AddingMessageInPanelFromSystem($"You connected to {ServerHost}:{Port}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Connection error: {ex.Message}");
                Dispatcher.Invoke(() => loadingLoginWindow(this));
            }
        }

        async Task SendMessageAsync(RequestType requestType, string json)
        {
            try
            {
                if (!string.IsNullOrEmpty(json)
                    && Writer != null
                    && Client?.Connected == true)
                {
                    string envelopeJson = JsonHelper.Serialize(new Envelope()
                    {
                        RequestType = requestType,
                        Json = json
                    });

                    await Writer.WriteLineAsync(envelopeJson);
                    await Writer.FlushAsync();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Send error: {ex.Message}");
                throw;
            }
        }

        private async Task RecriveMessageAsync()
        {
            try
            {
                while (Client!.Connected == true)
                {
                    try
                    {
                        string? message = await Reader!.ReadLineAsync();

                        if (string.IsNullOrEmpty(message)) continue;

                        Envelope envelopeServerResponse = JsonHelper.Deserialize<Envelope>(message);

                        if (envelopeServerResponse != null)
                        {
                            if (envelopeServerResponse.RequestType == RequestType.ChatMessage)
                                await UnpackingChatMessage(envelopeServerResponse.Json);
                            else if (envelopeServerResponse.RequestType == RequestType.CommandMessage)
                                await UnpackingCommandMessage(envelopeServerResponse.Json);
                        }

                    }
                    catch
                    {
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                await Dispatcher.InvokeAsync(() =>
                {
                    AddingMessageInPanelFromSystem($"Connection lost: {ex.Message}");
                });
            }

        }
    
        private async Task UnpackingChatMessage(string json)
        {
            ChatMessageServerResponse serverResponse = JsonHelper.Deserialize<ChatMessageServerResponse>(json);
            if (serverResponse.Success == true)
            {
                await Dispatcher.InvokeAsync(() =>
                {
                    try
                    {
                        if (serverResponse.Type == MessageType.Message)
                            AddingMessageInPanelToME(serverResponse);
                        if (serverResponse.Type == MessageType.SystemMessage)
                            AddingMessageInPanelFromSystem(serverResponse.Message);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"UI Error: {ex.Message}");
                    }
                });
            }
        }

        private async Task UnpackingCommandMessage(string json)
        {
            CommandResponse commandResponse = JsonHelper.Deserialize<CommandResponse>(json);
            if(commandResponse.Success == true)
            {
                switch(commandResponse.OriginalCommand)
                {
                    case CommandType.GetUsers: 
                        await UnpackingCommandGetUsers(commandResponse); 
                        break;

                    default: break;
                }
            }
            else
            {
                MessageBox.Show(commandResponse.ErrorMessage);
            }
        }

        private async Task UnpackingCommandGetUsers(CommandResponse commandResponse)
        {
            if (commandResponse.Result != null)
            {
                await Dispatcher.InvokeAsync(() =>
                {
                    try
                    {
                        String[] strArray = JsonHelper.Deserialize<String[]>(commandResponse.Result.ToString());
                        UpdateListUsers(strArray);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"UI Error: {ex.Message}");
                        MessageBox.Show($"UnpackingCommandGetUsers: {ex.Message}");
                    }
                });

            }
            else
            {
                MessageBox.Show($"The result of the command is {commandResponse.OriginalCommand} empty");
            }
        }
    }
}
