using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClassLibraryJson
{
    public enum MessageType
    {
        Message,
        SystemMessage
    }

    public enum CommandType
    {
        GetUsers
    }

    public enum RequestType
    {
        ChatMessage,
        CommandMessage,
        Login
    }

    public class Envelope
    {
        public RequestType RequestType {  get; set; }
        public string Json { get; set; }
    }

    public class ChatMessage
    {
        public string UserNameSender { get; set; }
        public MessageType Type { get; set; }
        public string Message { get; set; }
    }

    public class ChatMessageServerResponse
    {
        public bool Success { get; set; }
        public string UserNameSender { get; set; }
        public MessageType Type { get; set; }
        public string Message { get; set; }
    }

    public class CommandMessage
    {
        public CommandType Command { get; set; }
        public Dictionary<string, object> Parameters { get; set; }
        public string UserNameSender { get; set; }
    }

    public class CommandResponse
    {
        public bool Success { get; set; }
        public CommandType OriginalCommand { get; set; }
        public object Result { get; set; }
        public string ErrorMessage { get; set; }
    }

    public class LoginRequest
    {
        public string ServerHost { get; set; }
        public string UserName { get; set; }
    }
}
