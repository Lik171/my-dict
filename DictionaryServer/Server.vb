Imports System
Imports System.IO
Imports System.Net
Imports System.Net.Sockets
Imports System.Text
Imports System.Threading

Namespace DictionaryServer

    ''' <summary>
    ''' TCP 服务端：监听端口，每个客户端连接由一个独立线程处理（短连接）。
    ''' 使用同步锁保证共享文本文件在并发读写时的安全性（锁在 DataStore 内）。
    ''' </summary>
    Public Class Server

        Private ReadOnly _port As Integer
        Private ReadOnly _handler As RequestHandler
        Private _listener As TcpListener
        Private _running As Boolean = False
        Private ReadOnly Utf8NoBom As New UTF8Encoding(False)

        Public Sub New(port As Integer, store As DataStore)
            _port = port
            _handler = New RequestHandler(store)
        End Sub

        ''' <summary>启动监听，阻塞式接受连接，每个连接交给独立线程。</summary>
        Public Sub Start()
            Try
                _listener = New TcpListener(IPAddress.Any, _port)
                _listener.Start()
                _running = True
                Console.WriteLine("[INFO] 服务端已启动，监听端口 {0}", _port)
                Console.WriteLine("[INFO] 等待客户端连接（按 Ctrl+C 或输入 q 回车停止）...")

                ' 单独一个线程读取控制台的停止指令，避免阻塞 AcceptTcpClient。
                Dim consoleThread As New Thread(AddressOf WatchConsole)
                consoleThread.IsBackground = True
                consoleThread.Start()

                While _running
                    Try
                        Dim client As TcpClient = _listener.AcceptTcpClient()
                        ' 每连接一线程：短连接模式，处理完即关闭。
                        Dim worker As New Thread(AddressOf HandleClient)
                        worker.IsBackground = True
                        worker.Start(client)
                    Catch ex As SocketException
                        If _running Then
                            Console.WriteLine("[WARN] 接受连接异常：" & ex.Message)
                        End If
                    End Try
                End While

            Catch ex As Exception
                Console.WriteLine("[FATAL] 服务端启动失败：" & ex.Message)
            Finally
                StopServer()
            End Try
        End Sub

        ''' <summary>停止监听并释放资源。</summary>
        Public Sub StopServer()
            _running = False
            If _listener IsNot Nothing Then
                Try
                    _listener.Stop()
                Catch
                End Try
            End If
            Console.WriteLine("[INFO] 服务端已停止。")
        End Sub

        Private Sub WatchConsole()
            Try
                While _running
                    Dim line As String = Console.ReadLine()
                    If line IsNot Nothing AndAlso line.Trim().Equals("q", StringComparison.OrdinalIgnoreCase) Then
                        _running = False
                        If _listener IsNot Nothing Then
                            _listener.Stop()
                        End If
                        Exit While
                    End If
                End While
            Catch ex As Exception
                ' 控制台被重定向时 ReadLine 可能抛异常，忽略即可。
            End Try
        End Sub

        ''' <summary>
        ''' 处理单个客户端连接：读取一行请求 -> 调用处理器 -> 写回所有响应行 -> 关闭。
        ''' </summary>
        Private Sub HandleClient(state As Object)
            Dim client As TcpClient = TryCast(state, TcpClient)
            If client Is Nothing Then Return

            Dim remote As String = ""
            Try
                remote = client.Client.RemoteEndPoint.ToString()
                client.ReceiveTimeout = 10000
                client.SendTimeout = 10000

                Using stream As NetworkStream = client.GetStream()
                    Using reader As New StreamReader(stream, Utf8NoBom, False, 16384, True)
                        ' AutoFlush 必须为 False：LISTPUBLIC 有 14085 行，
                        ' 逐行刷新会产生 14085 次 socket 写入，是词库页卡顿的主因之一。
                        Using writer As New StreamWriter(stream, Utf8NoBom, 16384, True) With {.AutoFlush = False, .NewLine = vbLf}
                            Dim requestLine As String = reader.ReadLine()
                            If Not String.IsNullOrWhiteSpace(requestLine) Then
                                Console.WriteLine("[REQ ] {0} -> {1}", remote, Truncate(requestLine, 80))
                                Dim responses As List(Of String) = _handler.Handle(requestLine)
                                For Each line As String In responses
                                    writer.WriteLine(line)
                                Next
                                writer.Flush()   ' 全部行写完后一次性刷出
                            End If
                        End Using
                    End Using
                End Using

            Catch ex As IOException
                Console.WriteLine("[WARN] 客户端 {0} 连接中断：{1}", remote, ex.Message)
            Catch ex As Exception
                Console.WriteLine("[ERROR] 处理客户端 {0} 异常：{1}", remote, ex.Message)
            Finally
                Try
                    client.Close()
                Catch
                End Try
            End Try
        End Sub

        Private Shared Function Truncate(text As String, maxLen As Integer) As String
            If text.Length <= maxLen Then Return text
            Return text.Substring(0, maxLen) & "..."
        End Function

    End Class

End Namespace
