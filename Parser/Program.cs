using Common;
using HtmlAgilityPack;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace Parser
{
    public class Program
    {
        static string latestJson = "[]";
        static void Main()
        {
            CultureInfo ru = new CultureInfo("ru-RU");
            Trace.Listeners.Add(new TextWriterTraceListener("log.txt"));
            Trace.AutoFlush = true;

            Console.WriteLine("Введите период обновления");
            int second = int.Parse(Console.ReadLine());

            Console.WriteLine("Введите дату новости(dd.MM.yyyy)");
            DateTime Date = DateTime.ParseExact(Console.ReadLine(), "dd.MM.yyyy", null);

            HttpClient client = new HttpClient();

            Task.Run(() =>
            {
                TcpListener server = new TcpListener(5000);
                server.Start();

                while (true)
                {
                    using TcpClient client = server.AcceptTcpClient();
                    using NetworkStream stream = client.GetStream();

                    Byte[] data = Encoding.UTF8.GetBytes(latestJson);
                    stream.Write(data, 0, data.Length);
                }
            });
            while (true)
            {
                HttpResponseMessage resposne = client.GetAsync("https://pstu.ru/media/news/").Result;
                string html = resposne.Content.ReadAsStringAsync().Result;

                Trace.WriteLine("Status " + resposne.StatusCode);
                Trace.WriteLine("html " + html);

                HtmlDocument doc = new HtmlDocument();
                doc.LoadHtml(html);
                var cards = doc.DocumentNode.SelectNodes("//div[contains(@class, 'card-media')]");
                List<NewItem> newList = new List<NewItem>();
                foreach (var card in cards)
                {
                    var TitleNode = card.SelectSingleNode(".//div[contains(@class, 'card-media__title')]");
                    var DescNode = card.SelectSingleNode(".//div[contains(@class, 'card-media__tags')]");
                    var DateNode = card.SelectSingleNode(".//div[contains(@class, 'card-media__date')]");
                    var LinkNode = card.SelectSingleNode(".//a[contains(@class, 'card-media__wrap')]");

                    if (TitleNode == null || DateNode == null || LinkNode == null)
                        continue;

                    string title = WebUtility.HtmlDecode(TitleNode.InnerText.Trim());
                    string desc;
                    if (DescNode != null)
                        desc = WebUtility.HtmlDecode(DescNode.InnerText.Trim());
                    else
                        desc = "";

                    DateTime date = DateTime.Parse(DateNode.InnerText.Trim(), ru);
                    string link = "https://pstu.ru" + LinkNode.GetAttributeValue("href", "");

                    if (Date.Day != date.Day || Date.Month != date.Month || Date.Year != date.Year)
                        continue;

                    Console.WriteLine($"{title} | {desc} | {date:dd.MM.yyyy} | {link}");
                    newList.Add(new NewItem(title, desc, date, link));
                }
                latestJson = JsonSerializer.Serialize(newList);
                Thread.Sleep(second * 1000);
            }
        }
    }
}