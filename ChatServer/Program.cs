using ChatServer;

TcpChatListener server = new TcpChatListener();
await server.ListenAsync();