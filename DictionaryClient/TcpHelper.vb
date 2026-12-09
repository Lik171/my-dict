Imports System
Imports System.Collections.Generic
Imports System.Configuration
Imports System.IO
Imports System.Net.Sockets
Imports System.Text

Namespace DictionaryClient

    ''' <summary>
    ''' TCP 通信辅助类：实现短连接请求/响应模式。
    ''' 每次调用 Send 都新建连接，发送一条制表符分隔的请求，读取服务端返回的所有行后关闭。
    ''' </summary>
    Public NotInheritable Class TcpHelper

        Private Sub New()
        End Sub

        ' 初始值来自 App.config，允许登录窗体在运行期覆盖（便于演示多机部署）。
        Private Shared _serverHost As String = LoadHostFromConfig()
        Private Shared _serverPort As Integer = LoadPortFromConfig()

        Private Shared Function LoadHostFromConfig() As String
            Dim value As String = ConfigurationManager.AppSettings("ServerHost")
            If String.IsNullOrWhiteSpace(value) Then Return "127.0.0.1"
            Return value
        End Function

        Private Shared Function LoadPortFromConfig() As Integer
            Dim value As String = ConfigurationManager.AppSettings("ServerPort")
            Dim port As Integer = 8888
            If Not String.IsNullOrWhiteSpace(value) Then
                Integer.TryParse(value, port)
            End If
            Return port
        End Function

        ''' <summary>服务端地址，默认取自 App.config，登录界面可修改。</summary>
        Public Shared Property ServerHost As String
            Get
                Return _serverHost
            End Get
            Set(value As String)
                If Not String.IsNullOrWhiteSpace(value) Then _serverHost = value.Trim()
            End Set
        End Property

        ''' <summary>服务端端口，默认取自 App.config，登录界面可修改。</summary>
        Public Shared Property ServerPort As Integer
            Get
                Return _serverPort
            End Get
            Set(value As Integer)
                If value > 0 AndAlso value <= 65535 Then _serverPort = value
            End Set
        End Property

        ''' <summary>
        ''' 发送一次请求并返回服务端响应的所有行。
        ''' 网络异常被转换为 ERR 行，保证界面层始终可以安全解析。
        ''' </summary>
        Public Shared Function Send(request As String) As List(Of String)
            Dim lines As New List(Of String)()
            Dim client As TcpClient = Nothing

            Try
                client = New TcpClient()
                ' 连接超时控制：避免服务端未启动时界面长时间卡死。
                Dim result As IAsyncResult = client.BeginConnect(ServerHost, ServerPort, Nothing, Nothing)
                If Not result.AsyncWaitHandle.WaitOne(3000) Then
                    client.Close()
                    lines.Add("ERR 连接服务端超时，请确认服务端已启动（地址 " & ServerHost & ":" & ServerPort & "）")
                    Return lines
                End If
                client.EndConnect(result)

                client.ReceiveTimeout = 5000
                client.SendTimeout = 5000

                Dim utf8 As New UTF8Encoding(False)
                Using stream As NetworkStream = client.GetStream()
                    Using writer As New StreamWriter(stream, utf8, 4096, True) With {.AutoFlush = True, .NewLine = vbLf}
                        writer.WriteLine(request)
                    End Using

                    Using reader As New StreamReader(stream, utf8, False, 16384, True)
                        Dim line As String = reader.ReadLine()
                        While line IsNot Nothing
                            lines.Add(line)
                            If line.StartsWith("ENDLOG", StringComparison.OrdinalIgnoreCase) OrElse
                               line.StartsWith("ENDLIST", StringComparison.OrdinalIgnoreCase) OrElse
                               line.StartsWith("ENDSTUDY", StringComparison.OrdinalIgnoreCase) OrElse
                               line.StartsWith("ENDSTATS", StringComparison.OrdinalIgnoreCase) OrElse
                               line.StartsWith("ENDBACKUP", StringComparison.OrdinalIgnoreCase) OrElse
                               line.StartsWith("ENDEXAM", StringComparison.OrdinalIgnoreCase) OrElse
                               line.StartsWith("ENDDATES", StringComparison.OrdinalIgnoreCase) OrElse
                               line.StartsWith("ENDMSGS", StringComparison.OrdinalIgnoreCase) Then
                                Exit While
                            End If
                            line = reader.ReadLine()
                        End While
                    End Using
                End Using

            Catch ex As SocketException
                lines.Add("ERR 无法连接服务端：" & ex.Message)
            Catch ex As IOException
                lines.Add("ERR 通信异常：" & ex.Message)
            Catch ex As Exception
                lines.Add("ERR 请求失败：" & ex.Message)
            Finally
                If client IsNot Nothing Then
                    Try
                        client.Close()
                    Catch
                    End Try
                End If
            End Try

            Return lines
        End Function

    End Class

End Namespace
