using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

class Program
{
    const int Port = 5000;
    static readonly string[] Quotes =
    {
        "Велика сила — у спокої. — Лев Толстой",
        "Майбутнє належить тим, хто вірить у красу своєї мрії. — Елеонора Рузвельт",
        "Життя — це 10% того, що з нами трапляється, і 90% того, як ми на це реагуємо. — Чарльз Свіндолл",
        "Щоб досягти успіху, потрібно спочатку повірити в себе. — Нік Вуйчич",
        "Той, хто не робить помилок, зазвичай нічого не робить. — Едвард Фелпс"
    };

    static ConcurrentDictionary<string, DateTime> connections = new ConcurrentDictionary<string, DateTime>();
    static object logLock = new object();

    static async Task Main()
    {
        TcpListener listener = new TcpListener(IPAddress.Any, Port);
        listener.Start();
        Console.WriteLine($"Сервер запущено на порту {Port}.");

        while (true)
        {
            TcpClient client = await listener.AcceptTcpClientAsync();
            _ = HandleClientAsync(client);
        }
    }

    static async Task HandleClientAsync(TcpClient client)
    {
        string clientInfo = client.Client.RemoteEndPoint?.ToString() ?? "невідомо";
        DateTime connectTime = DateTime.Now;
        connections[clientInfo] = connectTime;
        Log($"Підключився {clientInfo} о {connectTime}");

        try
        {
            var stream = client.GetStream();
            var buffer = new byte[1024];
            Random rnd = new Random();

            while (true)
            {
                int bytes = await stream.ReadAsync(buffer, 0, buffer.Length);
                if (bytes == 0) break; // клієнт розірвав з'єднання

                string request = Encoding.UTF8.GetString(buffer, 0, bytes).Trim();

                if (request.Equals("exit", StringComparison.OrdinalIgnoreCase))
                {
                    byte[] byeMsg = Encoding.UTF8.GetBytes("Ви відключились. До побачення!");
                    await stream.WriteAsync(byeMsg, 0, byeMsg.Length);
                    break;
                }

                // Випадкова цитата
                string quote = Quotes[rnd.Next(Quotes.Length)];
                byte[] data = Encoding.UTF8.GetBytes(quote);
                await stream.WriteAsync(data, 0, data.Length);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Помилка з {clientInfo}: {ex.Message}");
        }
        finally
        {
            DateTime disconnectTime = DateTime.Now;
            Log($"Клієнт {clientInfo} відключився о {disconnectTime}");
            client.Close();
        }
    }

    static void Log(string message)
    {
        lock (logLock)
        {
            Console.WriteLine(message);
            File.AppendAllText("connections_log.txt", message + Environment.NewLine);
        }
    }
}
