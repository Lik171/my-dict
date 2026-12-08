Imports System
Imports System.IO
Imports System.Reflection

Namespace DictionaryServer

    ''' <summary>
    ''' 服务端入口：解析启动参数（端口、数据目录），初始化数据存储并启动 TCP 监听。
    ''' 默认端口 8888，默认数据目录为程序自身运行目录（bin\Debug 或 bin\Release）。
    ''' </summary>
    Module Program

        Sub Main()
            Console.Title = "个人词典服务端 - C/S Demo"
            Console.WriteLine("============================================")
            Console.WriteLine(" 轻量级个人词典  服务端 (VB.NET / .NET 4.8)")
            Console.WriteLine("============================================")

            ' 参数 1：监听端口；参数 2：数据文件目录。均可省略，使用默认值。
            Dim cmdArgs As String() = Environment.GetCommandLineArgs()
            Dim port As Integer = 8888
            If cmdArgs.Length >= 2 Then
                If Not Integer.TryParse(cmdArgs(1), port) OrElse port < 1 OrElse port > 65535 Then
                    Console.WriteLine("[WARN] 端口参数无效，使用默认端口 8888。")
                    port = 8888
                End If
            End If

            Dim dataDir As String = ResolveDataDir(cmdArgs)

            Console.WriteLine("[INFO] 数据目录：" & dataDir)
            Console.WriteLine("[INFO] 监听端口：" & port.ToString())
            Console.WriteLine("[INFO] 数据文件：users.txt / dictionary.txt / personal_dict.txt / logs.txt")
            Console.WriteLine("[INFO] 所有启动方式共用同一份用户数据；账号注册后不会丢失。")
            Console.WriteLine()

            Try
                Dim store As New DataStore(dataDir)
                Dim server As New Server(port, store)
                server.Start()
            Catch ex As Exception
                Console.WriteLine("[FATAL] 程序异常退出：" & ex.Message)
                Console.WriteLine(ex.StackTrace)
            End Try
        End Sub

        ''' <summary>
        ''' 统一解析数据目录，解决「不同启动方式看到不同用户库」的问题。
        '''
        ''' 背景：早期版本直接用 AppDomain.BaseDirectory 作为数据目录，于是
        '''   · 双击 Deploy\start.bat  -> 读写 Deploy\Server\users.txt
        '''   · 在 VS 里按 F5 调试   -> 读写 DictionaryServer\bin\Debug\users.txt
        '''   · 项目自带的 data\     -> 又是一份独立数据
        ''' 三种入口各写各的，用户会误以为「每次都是新用户 / 重名检查失效」。
        '''
        ''' 现在的优先级：
        '''   1. 命令行参数 2（供测试脚本、独立部署指定）；
        '''   2. 环境变量 DICT_DATA_DIR（可选覆盖）；
        '''   3. 从 exe 所在目录向上逐级查找包含 dictionary.txt / users.txt 的 data 目录
        '''      —— Deploy\Server 与 bin\Debug 向上都会命中 D:\CS\data，因此共享同一份数据；
        '''   4. 独立拷贝到别处运行时（找不到上级 data 目录），回退到 exe 所在目录，
        '''      保证零配置仍可演示。
        ''' </summary>
        Private Function ResolveDataDir(cmdArgs As String()) As String
            ' 1. 命令行参数优先
            If cmdArgs.Length >= 3 AndAlso Not String.IsNullOrWhiteSpace(cmdArgs(2)) Then
                Return cmdArgs(2)
            End If

            ' 2. 环境变量覆盖
            Dim envDir As String = Environment.GetEnvironmentVariable("DICT_DATA_DIR")
            If Not String.IsNullOrWhiteSpace(envDir) Then
                Return envDir
            End If

            ' 3. 向上查找统一的 data 目录（最多 6 层，避免一直找到磁盘根）
            Dim dir As DirectoryInfo = New DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory)
            For depth As Integer = 0 To 5
                If dir Is Nothing Then Exit For
                Dim candidate As String = Path.Combine(dir.FullName, "data")
                If Directory.Exists(candidate) AndAlso
                   (File.Exists(Path.Combine(candidate, "dictionary.txt")) OrElse
                    File.Exists(Path.Combine(candidate, "users.txt"))) Then
                    Return candidate
                End If
                dir = dir.Parent
            Next

            ' 4. 回退：独立部署包
            Return AppDomain.CurrentDomain.BaseDirectory
        End Function

    End Module

End Namespace
