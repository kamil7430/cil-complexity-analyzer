#:property PublishAot=false
using System.Net.Sockets;
using var client = new TcpClient();
client.Connect("127.0.0.1", 80);
