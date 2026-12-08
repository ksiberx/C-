
using System;
using System.IO;
using System.Net;
using System.Net.Mail;

namespace SMTP_Task
{
    class Program
    {
        static void Main(string[] args)
        {
            // 1. Настройки SMTP-сервера
            string smtpServer = "smtp.yandex.ru";
            int port = 587;

            string senderEmail = "your_email@yandex.ru";
            string senderPassword = "YOUR_APP_PASSWORD";
            string recipientEmail = "friend@mail.ru";

            string filePath = "report.txt";

            Attachment attachment = null;
            MailMessage message = null;
            SmtpClient client = null;

            try
            {
                // 2. Создаем текстовый файл
                File.WriteAllText(
                    filePath,
                    "Этот файл создан программно в рамках задания по SMTP."
                );

                // 3. Настраиваем SMTP-клиент
                client = new SmtpClient(smtpServer, port);
                client.EnableSsl = true;
                client.Credentials = new NetworkCredential(
                    senderEmail, senderPassword
                );

                // 4. Формируем письмо
                message = new MailMessage();

                message.From = new MailAddress(senderEmail, "Студент");
                message.To.Add(new MailAddress(recipientEmail));

                message.Subject = "Практическая работа по SMTP";

                // HTML-тело письма
                message.Body = @"
                    <h2>Привет!</h2>
                    <p>Это письмо отправлено из C# приложения.</p>
                    <p>Мои навыки:</p>
                    <ul>
                        <li>Работа с SmtpClient</li>
                        <li>HTML-верстка в письме</li>
                        <li>Отправка вложений</li>
                    </ul>";

                message.IsBodyHtml = true;

                // 5. Добавляем вложение
                attachment = new Attachment(filePath);
                message.Attachments.Add(attachment);

                // 6. Отправляем письмо
                client.Send(message);

                Console.WriteLine("Письмо успешно отправлено!");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка при отправке: " + ex.Message);
            }
            finally
            {
                // 7. Освобождаем ресурсы
                if (attachment != null)
                    attachment.Dispose();

                if (message != null)
                    message.Dispose();

                if (client != null)
                    client.Dispose();
            }
        }
    }
}
