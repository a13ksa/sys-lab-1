using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;

namespace ServerApp
{
    internal class WebServer
    {
        static HttpListener listener = new HttpListener();
        static Queue<HttpListenerContext> requestQueue = new Queue<HttpListenerContext>();
        static object queueLock = new object();
        static int workerCount = 4;

        public void Start()
        {
            listener.Prefixes.Add("http://localhost:5050/");
            listener.Start();
            Console.WriteLine("Server pokrenut na http://localhost:5050/");

            for (int i = 0; i < workerCount; i++)
            {
                Thread t = new Thread(Worker);
                t.IsBackground = true;
                t.Start();
            }

            while (true)
            {
                HttpListenerContext context = listener.GetContext();
                lock (queueLock)
                {
                    requestQueue.Enqueue(context);
                    Monitor.Pulse(queueLock);
                }
            }
        }

        static void Worker()
        {
            while (true)
            {
                HttpListenerContext context;
                lock (queueLock)
                {
                    while (requestQueue.Count == 0)
                        Monitor.Wait(queueLock);

                    context = requestQueue.Dequeue();
                }
                RequestHandler.ProcessRequest(context);
            }
        }
    }
}