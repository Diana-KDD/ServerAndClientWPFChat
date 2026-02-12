using ClassLibraryJson;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Xml.Linq;
using static System.Net.Mime.MediaTypeNames;

namespace ChatWPF
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        int Port = 8000;
        string ServerHost;
        string UserName;

        StreamReader? Reader = null;
        StreamWriter? Writer = null;
        TcpClient? Client = null;

        private StackPanel chatStackPanel;

        public MainWindow()
        {
            InitializeComponent();
            loadingLoginWindow(this);
        }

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
            grid.RowDefinitions.Add(new RowDefinition());
            grid.RowDefinitions.Add(new RowDefinition() {Height = GridLength.Auto});
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto});

            ScrollViewer scrollViewer = new ScrollViewer();
            chatStackPanel = new StackPanel();
            chatStackPanel.VerticalAlignment = VerticalAlignment.Bottom;
            scrollViewer.Content = chatStackPanel;

            TextBox textBoxChat = new TextBox();
            textBoxChat.Name = "textBoxChat";
            textBoxChat.Style = (Style)Resources["ChatStyleElement"];

            Button btnToSend = new Button() { Content = ">>" };
            btnToSend.Name = "btnToSend";
            btnToSend.Style = (Style)Resources["BtnToSendChat"];
            btnToSend.Click += btnSendMessage_Click;

            grid.Children.Add(scrollViewer);
            Grid.SetRow(scrollViewer, 0);
            Grid.SetColumn(scrollViewer, 0);
            Grid.SetColumnSpan(scrollViewer, 2);

            grid.Children.Add(textBoxChat);
            Grid.SetRow(textBoxChat, 1);
            Grid.SetColumn(textBoxChat, 0);

            grid.Children.Add(btnToSend);
            Grid.SetRow(btnToSend, 1);
            Grid.SetColumn(btnToSend, 1);

            grid.Background = new SolidColorBrush(Colors.LightGray);
            window.Content = grid;

            await LoadingClientAsync();
        }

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

                LoginRequest loginRequest = new LoginRequest() {ServerHost = ServerHost, UserName = UserName };
                string loginRequestJson = JsonHelper.Serialize(loginRequest);

                await Writer.WriteLineAsync(loginRequestJson);

                Task.Run(() => RecriveMessageAsync());

                AddingMessageInPanelFromSystem($"You connected to {ServerHost}:{Port}", chatStackPanel);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Connection error: {ex.Message}");
                Dispatcher.Invoke(() => loadingLoginWindow(this));
            }
        }

        async Task SendMessageAsync(string message, TypeMessage type)
        {
           try
           {
                if(!string.IsNullOrEmpty(message) 
                    && Writer != null 
                    && Client?.Connected == true)
                {
                    ChatMessage chatMessage = new ChatMessage() {
                        UserNameSender = UserName,
                        Type = type,
                        Message = message
                    };
                    string json = JsonHelper.Serialize(chatMessage);
                    await Writer.WriteLineAsync(json);
                    await Writer.FlushAsync();
                }
           }
           catch(Exception ex)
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
                        ChatMessageServerResponse serverResponse = JsonHelper.Deserialize<ChatMessageServerResponse>(message);
                        
                        if(serverResponse != null && serverResponse.Success)
                        {
                            await Dispatcher.InvokeAsync(() =>
                            {
                                try
                                {
                                    if(serverResponse.Type == TypeMessage.Message)
                                        AddingMessageInPanelToME(serverResponse, chatStackPanel);
                                    if(serverResponse.Type == TypeMessage.SystemMessage)
                                        AddingMessageInPanelFromSystem(serverResponse.Message, chatStackPanel);
                                }
                                catch (Exception ex)
                                {
                                    System.Diagnostics.Debug.WriteLine($"UI Error: {ex.Message}");
                                }
                            });
                        }
                        
                    }
                    catch
                    {
                        break;
                    }
                }
            }
            catch(Exception ex)
            {
                await Dispatcher.InvokeAsync(() =>
                {
                    AddingMessageInPanelFromSystem($"Connection lost: {ex.Message}", chatStackPanel);
                });
            }
            
        }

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

                await SendMessageAsync(message, TypeMessage.Message);

                textBoxMessage.Text = string.Empty;
                textBoxMessage.IsEnabled = true;
                textBoxMessage.Focus();
                btn.IsEnabled = true;
            }
        }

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

        private void AddingMessageInPanelToME(ChatMessageServerResponse serverResponse, StackPanel stackPanelChat)
        {
            Border border = CreateMessage(serverResponse.UserNameSender, serverResponse.Message);
            border.HorizontalAlignment = HorizontalAlignment.Left;
            stackPanelChat.Children.Add(border);
            ScrollToBottom();
        }

        private void AddingMessageInPanelFromSystem(string message, StackPanel stackPanelChat)
        {
            TextBlock textBlock = new TextBlock();
            textBlock.Text = message;
            textBlock.Style = (Style)Resources["MessageToSendChatSystem"];

            stackPanelChat.Children.Add(textBlock);
            ScrollToBottom();
        }

        private void ScrollToBottom()
        {
            if (chatStackPanel?.Parent is ScrollViewer scrollViewer)
            {
                scrollViewer.ScrollToBottom();
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);

            if(Writer != null)
            {
                try
                {
                    ChatMessage chatMessage = new ChatMessage()
                    { 
                        UserNameSender = UserName, 
                        Type = TypeMessage.SystemMessage,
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