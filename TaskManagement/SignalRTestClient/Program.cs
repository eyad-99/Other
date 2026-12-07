
using Microsoft.AspNetCore.SignalR.Client;

var connection = new HubConnectionBuilder()
    .WithUrl("http://localhost:5027/notifications")
    .WithAutomaticReconnect()
    .Build();

connection.On<string>("ReceiveNotification", message =>
{
    Console.WriteLine($"Notification received: {message}");
});

await connection.StartAsync();

Console.WriteLine("Connected to SignalR!");
Console.ReadLine();

await connection.DisposeAsync();
