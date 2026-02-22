using System.IO;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;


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

        CorrectionWord correctionWord = new CorrectionWord();

        public MainWindow()
        {
            InitializeComponent();
            loadingLoginWindow(this);
        }
    }
}