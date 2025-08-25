var server = new XmlToJsonServer();

Console.CancelKeyPress += (sender, e) =>
{
    server.Stop();
    Environment.Exit(0);
};

server.Start();
