using System.Net;
using System.Net.Sockets;
using System.Text;
using SaFit.Server;


var server = new HttpServer();
await server.Start();