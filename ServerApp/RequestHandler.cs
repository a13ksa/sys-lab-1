using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.IO;
using System.Linq;

namespace ServerApp
{
    internal class RequestHandler
    {
        static ConcurrentDictionary<string, (string response, DateTime expiresAt)> cache =
            new ConcurrentDictionary<string, (string, DateTime)>();
        static object cacheLock = new object();
        static HashSet<string> pendingRequests = new HashSet<string>();

        static string rootFolder = Directory.GetCurrentDirectory();

        public static void ProcessRequest(HttpListenerContext context)
        {
            string filename = context.Request.Url.AbsolutePath.TrimStart('/');
            Logger.Log($"Zahtev za fajlom {filename}");

            if (cache.TryGetValue(filename, out var entry) && DateTime.Now < entry.expiresAt)
            {
                Logger.Log($"Kesiran odgovor: {filename}");
                SendResponse(context, entry.response);
                return;
            }

            lock (cacheLock)
            {
                while (pendingRequests.Contains(filename))
                    Monitor.Wait(cacheLock);

                if (cache.TryGetValue(filename, out var fresh) && DateTime.Now < fresh.expiresAt)
                {
                    Logger.Log($"Kesiran odgovor nakon cekanja: {filename}");
                    SendResponse(context, fresh.response);
                    return;
                }

                pendingRequests.Add(filename);
            }

            try
            {
                string filePath = FindFile(rootFolder, filename);
                if (filePath == null)
                {
                    Logger.Log($"Fajl nije pronađen: {filename}");
                    SendError(context, 404, "Fajl nije pronađen");
                    return;
                }

                string content = File.ReadAllText(filePath);

                if (string.IsNullOrWhiteSpace(content))
                {
                    Logger.Log($"Fajl je prazan: {filename}");
                    SendResponse(context, "Fajl je prazan.");
                    return;
                }

                int count = CountPunctuation(content);
                string response = $"Broj znakova interpunkcije: {count}";
                cache[filename] = (response, DateTime.Now.AddHours(1));
                Logger.Log($"Obradjen fajl: {filename} | Interpunkcija: {count}");
                SendResponse(context, response);
            }
            catch (Exception e)
            {
                Logger.Log($"Doslo je do greske {e.Message}");
                SendError(context, 500, "Greska u obradi");
            }
            finally
            {
                lock (cacheLock)
                {
                    pendingRequests.Remove(filename);
                    Monitor.PulseAll(cacheLock);
                }
            }
        }

        static string FindFile(string root, string targetFile)
        {
            foreach (var file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
            {
                if (Path.GetFileName(file).Equals(targetFile, StringComparison.OrdinalIgnoreCase))
                    return file;
            }
            return null;
        }

        static int CountPunctuation(string content)
        {
            return content.Count(c => char.IsPunctuation(c) || char.IsSymbol(c));
        }

        static void SendResponse(HttpListenerContext context, string message)
        {
            byte[] buffer = System.Text.Encoding.UTF8.GetBytes(message);
            context.Response.ContentLength64 = buffer.Length;
            context.Response.OutputStream.Write(buffer, 0, buffer.Length);
            context.Response.OutputStream.Close();
        }

        static void SendError(HttpListenerContext context, int statusCode, string message)
        {
            context.Response.StatusCode = statusCode;
            SendResponse(context, message);
        }
    }
}