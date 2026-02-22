using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows;

namespace ChatWPF
{
    public partial class MainWindow
    {
        public void loadingLoginWindow(Window window)
        {
            StackPanel stackPanel = new StackPanel();
            stackPanel.Style = (Style)Resources["PanelLogin"];
            stackPanel.Children.Add(new Label() { Content = "Input server host:", Style = (Style)Resources["LoginStyleElement"] });

            TextBox textBoxServerHost = new TextBox();
            textBoxServerHost.Name = "textBoxServerHost";
            textBoxServerHost.Style = (Style)Resources["LoginStyleElement"];
            stackPanel.Children.Add(textBoxServerHost);

            stackPanel.Children.Add(new Label() { Content = "Input name:", Style = (Style)Resources["LoginStyleElement"] });

            TextBox textBoxName = new TextBox();
            textBoxName.Name = "textBoxName";
            textBoxName.Style = (Style)Resources["LoginStyleElement"];
            stackPanel.Children.Add(textBoxName);

            Button btnLogin = new Button() { Content = "Login", Style = (Style)Resources["LoginStyleElement"] };
            btnLogin.Click += btnLogin_Click;
            stackPanel.Children.Add(btnLogin);

            window.Content = stackPanel;
        }

        public async Task loadingSharedChatWindow(Window window)
        {
            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition());
            grid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });

            Button chatHeaderBtn = new Button() { Content = "Общий чат", Style = (Style)Resources["ChatHeaderBtn"] };
            chatHeaderBtn.Click += btnChatHeader_Click;

            ScrollViewer scrollViewer = new ScrollViewer();
            chatStackPanel = new StackPanel();
            chatStackPanel.VerticalAlignment = VerticalAlignment.Bottom;
            scrollViewer.Content = chatStackPanel;

            TextBox textBoxChat = new TextBox();
            textBoxChat.Name = "textBoxChat";
            textBoxChat.Style = (Style)Resources["ChatStyleElement"];
            textBoxChat.ContextMenuOpening += MainTextBox_ContextMenuOpening;
            textBoxChat.TextChanged += TextBox_TextChanged;

            Button btnToSend = new Button() { Content = ">>" };
            btnToSend.Name = "btnToSend";
            btnToSend.Style = (Style)Resources["BtnToSendChat"];
            btnToSend.Click += btnSendMessage_Click;

            grid.Children.Add(chatHeaderBtn);
            Grid.SetRow(chatHeaderBtn, 0);
            Grid.SetColumn(chatHeaderBtn, 0);
            Grid.SetColumnSpan(chatHeaderBtn, 2);

            grid.Children.Add(scrollViewer);
            Grid.SetRow(scrollViewer, 1);
            Grid.SetColumn(scrollViewer, 0);
            Grid.SetColumnSpan(scrollViewer, 2);

            grid.Children.Add(textBoxChat);
            Grid.SetRow(textBoxChat, 2);
            Grid.SetColumn(textBoxChat, 0);

            grid.Children.Add(btnToSend);
            Grid.SetRow(btnToSend, 2);
            Grid.SetColumn(btnToSend, 1);

            grid.Background = new SolidColorBrush(Colors.LightGray);
            window.Content = grid;

            await LoadingClientAsync();
        }

        public void UpdateListUsers(String[] users)
        {
            Grid grid = (Grid)this.Content;
            StackPanel stackPanelUsersBtn = new StackPanel();

            if (grid.ColumnDefinitions.Count == 3)
            {
                if (grid.ColumnDefinitions[2].Width == new GridLength(0))
                {
                    grid.ColumnDefinitions[2].Width = GridLength.Auto;
                    ScrollViewer scroll = grid.Children.OfType<ScrollViewer>().FirstOrDefault(s=>s.Name == "scrollViewerListUsers")!;
                    stackPanelUsersBtn = (StackPanel)scroll.Content;
                }
            }
            else
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });
                Label header = new Label() { Content = "Участники чата:", MinWidth = 200 };

                ScrollViewer scrollViewer = new ScrollViewer();
                scrollViewer.Content = stackPanelUsersBtn;
                scrollViewer.Name = "scrollViewerListUsers";

                grid.Children.Add(header);
                Grid.SetRow(header, 0);
                Grid.SetColumn(header, 2);

                grid.Children.Add(scrollViewer);
                Grid.SetRow(scrollViewer, 1);
                Grid.SetColumn(scrollViewer, 2);
            }

            stackPanelUsersBtn.Children.Clear();

            foreach(var user in users)
            {
                stackPanelUsersBtn.Children.Add(new Button() { Content = user });
            }

        }

        public void ScrollToBottom()
        {
            if (chatStackPanel?.Parent is ScrollViewer scrollViewer)
            {
                scrollViewer.ScrollToBottom();
            }
        }
    }
}
