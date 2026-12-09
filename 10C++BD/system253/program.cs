
using System;
using System.IO;
using System.Net;

namespace FTP_Task
{
    class Program
    {
        static void Main(string[] args)
        {
            string ftpServer = "ftp://ftp.dlptest.com";
            string user = "dlpuser";
            string pass = "rNrKYTX9g7z3RgJRmxWu";

            while (true)
            {
                Console.WriteLine("\nFTP Менеджер ");
                Console.WriteLine("1. Список файлов");
                Console.WriteLine("2. Загрузить файл (backup.txt)");
                Console.WriteLine("3. Скачать файл (test.txt)");
                Console.WriteLine("4. Выход");
                Console.Write("Выберите действие: ");

                string choice = Console.ReadLine();

                if (choice == "4") break;

                try
                {
                    switch (choice)
                    {
                        case "1":
                            ShowFileList(ftpServer, user, pass);
                            break;

                        case "2":
                            UploadFile(ftpServer, user, pass);
                            break;

                        case "3":
                            DownloadFile(ftpServer, user, pass);
                            break;

                        default:
                            Console.WriteLine("Неверный выбор.");
                            break;
                    }
                }
                catch (WebException ex)
                {
                    if (ex.Response is FtpWebResponse ftpResp)
                    {
                        Console.WriteLine($"[ОШИБКА FTP]: {ftpResp.StatusCode} - {ftpResp.StatusDescription}");
                    }
                    else
                    {
                        Console.WriteLine($"[СЕТЕВАЯ ОШИБКА]: {ex.Message}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[ОБЩАЯ ОШИБКА]: {ex.Message}");
                }
            }
        }

        // МЕТОД 1: ПОЛУЧЕНИЕ СПИСКА ФАЙЛОВ
        static void ShowFileList(string server, string user, string pass)
        {
            FtpWebRequest request = (FtpWebRequest)WebRequest.Create(server + "/");
            request.Method = WebRequestMethods.Ftp.ListDirectory;
            request.Credentials = new NetworkCredential(user, pass);
            request.UsePassive = true;

            using (FtpWebResponse response = (FtpWebResponse)request.GetResponse())
            using (StreamReader reader = new StreamReader(response.GetResponseStream()))
            {
                Console.WriteLine("Файлы на сервере:\n" + reader.ReadToEnd());
            }
        }

        // МЕТОД 2: ЗАГРУЗКА ФАЙЛА НА СЕРВЕР
        static void UploadFile(string server, string user, string pass)
        {
            string localFile = "backup.txt";

            File.WriteAllText(localFile,
                $"Резервная копия. Дата: {DateTime.Now}");

            FtpWebRequest request = (FtpWebRequest)WebRequest.Create(server + "/" + localFile);
            request.Method = WebRequestMethods.Ftp.UploadFile;
            request.Credentials = new NetworkCredential(user, pass);
            request.UsePassive = true;

            byte[] fileContents = File.ReadAllBytes(localFile);
            request.ContentLength = fileContents.Length;

            using (Stream requestStream = request.GetRequestStream())
            {
                requestStream.Write(fileContents, 0, fileContents.Length);
            }

            using (FtpWebResponse response = (FtpWebResponse)request.GetResponse())
            {
                Console.WriteLine($"Загрузка завершена. Статус: {response.StatusDescription}");
            }
        }

        // МЕТОД 3: СКАЧИВАНИЕ ФАЙЛА С СЕРВЕРА
        static void DownloadFile(string server, string user, string pass)
        {
            string remoteFile = server + "/test.txt";
            string localFile = "downloaded_test.txt";

            FtpWebRequest request = (FtpWebRequest)WebRequest.Create(remoteFile);
            request.Method = WebRequestMethods.Ftp.DownloadFile;
            request.Credentials = new NetworkCredential(user, pass);
            request.UsePassive = true;

            using (FtpWebResponse response = (FtpWebResponse)request.GetResponse())
            using (Stream responseStream = response.GetResponseStream())
            using (FileStream fileStream = File.Create(localFile))
            {
                responseStream.CopyTo(fileStream);

                Console.WriteLine($"Файл скачан. Размер: {response.ContentLength} байт.");
            }
        }
    }
}
