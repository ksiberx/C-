
#include <iostream>
#include <string>
#include <cstring>
#include <sys/types.h>
#include <sys/socket.h>
#include <netdb.h>
#include <unistd.h>

using namespace std;

int main() {
    const char* host = "example.com";
    const char* port = "80";

    addrinfo hints{};
    hints.ai_family = AF_UNSPEC;
    hints.ai_socktype = SOCK_STREAM;

    addrinfo* res = nullptr;

    if (getaddrinfo(host, port, &hints, &res) != 0) {
        cerr << "getaddrinfo failed\n";
        return 1;
    }

    int sock = socket(res->ai_family, res->ai_socktype, res->ai_protocol);

    if (sock < 0) {
        cerr << "socket failed\n";
        freeaddrinfo(res);
        return 1;
    }

    if (connect(sock, res->ai_addr, res->ai_addrlen) != 0) {
        cerr << "connect failed\n";
        close(sock);
        freeaddrinfo(res);
        return 1;
    }

    freeaddrinfo(res);

    // Формируем HTTP-запрос
    string request =
        "GET / HTTP/1.1\r\n"
        "Host: example.com\r\n"
        "Connection: close\r\n"
        "\r\n";

    // Отправляем запрос
    size_t sent = 0;

    while (sent < request.size()) {
        int n = send(sock, request.c_str() + sent,
                     request.size() - sent, 0);

        if (n <= 0) {
            cerr << "send failed\n";
            close(sock);
            return 1;
        }

        sent += n;
    }

    // Читаем ответ сервера
    string response;
    char buffer[4096];
    int n;

    while ((n = recv(sock, buffer, sizeof(buffer), 0)) > 0) {
        response.append(buffer, n);
    }

    close(sock);

    if (n < 0) {
        cerr << "recv failed\n";
        return 1;
    }

    // Разделяем заголовки и тело
    size_t pos = response.find("\r\n\r\n");

    if (pos == string::npos) {
        cerr << "Invalid HTTP response\n";
        return 1;
    }

    string headers = response.substr(0, pos);
    string body = response.substr(pos + 4);

    // Выводим статус-строку
    size_t lineEnd = headers.find("\r\n");

    cout << "Status line:\n";
    cout << headers.substr(0, lineEnd) << "\n\n";

    // Выводим заголовки
    cout << "Headers:\n";

    if (lineEnd != string::npos) {
        cout << headers.substr(lineEnd + 2) << "\n";
    }

    // Выводим тело
    cout << "\nBody:\n";
    cout << body << "\n";

    return 0;
}
