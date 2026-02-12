using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClassLibraryJson
{
    public enum TypeMessage
    {
        Message,
        SystemMessage
    }

    public class ChatMessage
    {
        public string UserNameSender { get; set; }
        public TypeMessage Type { get; set; }
        public string Message { get; set; }
    }

    public class ChatMessageServerResponse
    {
        public bool Success { get; set; }
        public string UserNameSender { get; set; }
        public TypeMessage Type { get; set; }
        public string Message { get; set; }
    }

    public class LoginRequest
    {
        public string ServerHost { get; set; }
        public string UserName { get; set; }
    }
}
