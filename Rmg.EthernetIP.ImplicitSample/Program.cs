using Rmg.EthernetIP;
using Rmg.EthernetIP.CipMessages;
using Rmg.EthernetIP.Messages;
using System.Net;
using System.Net.Sockets;

await using var eipClient = await EipClient.ConnectAsync("192.168.200.8");
Console.WriteLine("Connected to PLC.");

var startResponse = await eipClient.TransceiveAsync(new ForwardOpenRequest(
    0x00, 0x01, 0x01, 
    0x011b, 0x12345678, 
    2_000_000, 100_000, 
    new CipPath("200424012c662c65")
), default);
Console.WriteLine($"Forward Open completed: {startResponse}");

// Send data on UDP unicast
using var otClient = new UdpClient();
otClient.Connect("192.168.200.8", 2222);

using var bg = Task.Run(async () =>
{
    uint i = 0;
    while (true)
    {
        await Task.Delay(200);
        var now = DateTime.UtcNow;
        var data = new byte[]
        {
            //0x00, 0x00,
            0x01, 0x00, 0x00, 0x00,
            (byte)now.Minute, 0, (byte)now.Second, 0x00
        };
        await new Class1Message(startResponse.OTConnectionID, i++, data).WriteAsync(otClient, default);
    }
});

// listen on 239.192.1.224 port 2222 and dump to console
using var udpClient = new UdpClient(new IPEndPoint(IPAddress.Any, 2222));
udpClient.JoinMulticastGroup(IPAddress.Parse("239.192.1.224"), IPAddress.Parse("192.168.200.75"));
Console.WriteLine("Listening for UDP packets...");

while (true)
{
    var msg = await Class1Message.ReadAsync(udpClient, default);
    Console.WriteLine(msg);
}
