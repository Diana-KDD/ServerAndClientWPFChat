using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ClassLibraryJson;

namespace ChatWPF
{
    public partial class MainWindow
    {
        private void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            Button btn = (Button)sender;
            StackPanel stackPanelParent = (StackPanel)btn.Parent;
            TextBox textBoxServerHost = stackPanelParent.Children.OfType<TextBox>()
                                                        .FirstOrDefault(t => t.Name == "textBoxServerHost")!;
            TextBox textBoxName = stackPanelParent.Children.OfType<TextBox>()
                                                  .FirstOrDefault(t => t.Name == "textBoxName")!;
            if (!string.IsNullOrEmpty(textBoxServerHost.Text)
                && !string.IsNullOrEmpty(textBoxName.Text))
            {
                ServerHost = textBoxServerHost.Text;
                UserName = textBoxName.Text;
                _ = loadingSharedChatWindow(this);
            }
        }

        private async void btnChatHeader_Click(object sender, RoutedEventArgs e)
        {
            await HandleChatHeaderClickAsync(sender, e);
        }

        private async Task HandleChatHeaderClickAsync(object sender, RoutedEventArgs e)
        {
            Button btn = (Button)sender;
            Grid grid = (Grid)btn.Parent;

            if(grid.ColumnDefinitions.Count < 3 || grid.ColumnDefinitions[2].Width == new GridLength(0))
            {
                CommandMessage command = new() { Command = CommandType.GetUsers, UserNameSender = UserName };
                var jsonCommand = JsonHelper.Serialize(command);
                await SendMessageAsync(RequestType.CommandMessage, jsonCommand);
            }
            else
            {
                grid.ColumnDefinitions[2].Width = new GridLength(0);
            }
            return;
        }

        private void btnSendMessage_Click(object sender, RoutedEventArgs e)
        {
            _ = SendMessageFromUI();
        }

        private async Task SendMessageFromUI()
        {
            ScrollViewer scrollViewer = (ScrollViewer)chatStackPanel.Parent;
            Grid gridParent = (Grid)scrollViewer.Parent;
            TextBox textBoxMessage = gridParent.Children.OfType<TextBox>()
                                                        .FirstOrDefault(t => t.Name == "textBoxChat")!;
            Button btn = gridParent.Children.OfType<Button>().FirstOrDefault(b => b.Name == "btnToSend")!;

            if (!string.IsNullOrEmpty(textBoxMessage.Text))
            {
                string message = textBoxMessage.Text;

                btn.IsEnabled = false;
                textBoxMessage.IsEnabled = false;

                AddingMessageInPanelFromME(message, chatStackPanel);

                ChatMessage chatMessage = new() { UserNameSender = UserName, Type = MessageType.Message, Message = message };
                var json = JsonHelper.Serialize(chatMessage);

                await SendMessageAsync(RequestType.ChatMessage, json);

                textBoxMessage.Text = string.Empty;
                textBoxMessage.IsEnabled = true;
                textBoxMessage.Focus();
                btn.IsEnabled = true;
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);

            if (Writer != null)
            {
                try
                {
                    ChatMessage chatMessage = new ChatMessage()
                    {
                        UserNameSender = UserName,
                        Type = MessageType.SystemMessage,
                        Message = $"{UserName} left the chat"
                    };
                    string json = JsonHelper.Serialize(chatMessage);
                    Writer.WriteLineAsync(json).Wait(1000);
                    Writer.Close();
                }
                catch { }
            }
            Reader?.Close();
            Client?.Close();
        }
    }
}
