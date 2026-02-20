using ClassLibraryJson;
using System.Windows.Controls;
using System.Windows;
using System.Windows.Media;

namespace ChatWPF
{
    public partial class MainWindow
    {
        private Border CreateMessage(string UserName, string message)
        {
            Border border = new Border();

            TextBlock textBlock = new TextBlock();
            textBlock.Text = message;
            textBlock.Style = (Style)Resources["MessageTextToSendChat"];

            if (this.UserName != UserName && !string.IsNullOrEmpty(UserName))
            {
                StackPanel stackPanel = new StackPanel();
                stackPanel.Children.Add(new Label()
                {
                    Content = UserName,
                    Style = (Style)Resources["MessageToSendChatToMeUserName"]
                });
                stackPanel.Children.Add(textBlock);

                border.Style = (Style)Resources["MessageBorderToSendChatToMe"];

                border.Child = stackPanel;
                return border;

            }

            border.Style = (Style)Resources["MessageBorderToSendChatFromMe"];

            border.Child = textBlock;
            return border;
        }
        private void AddingMessageInPanelFromME(string message, StackPanel stackPanelChat)
        {
            Border border = CreateMessage(UserName, message);
            border.HorizontalAlignment = HorizontalAlignment.Right;
            stackPanelChat.Children.Add(border);
        }

        private void AddingMessageInPanelToME(ChatMessageServerResponse serverResponse)
        {
            Border border = CreateMessage(serverResponse.UserNameSender, serverResponse.Message);
            border.HorizontalAlignment = HorizontalAlignment.Left;
            chatStackPanel.Children.Add(border);
            ScrollToBottom();
        }

        private void AddingMessageInPanelFromSystem(string message)
        {
            TextBlock textBlock = new TextBlock();
            textBlock.Text = message;
            textBlock.Style = (Style)Resources["MessageToSendChatSystem"];

            chatStackPanel.Children.Add(textBlock);
            ScrollToBottom();
        }
    }
}
