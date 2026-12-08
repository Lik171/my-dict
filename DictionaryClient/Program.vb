Imports System
Imports System.Windows.Forms

Namespace DictionaryClient

    ''' <summary>
    ''' 客户端入口：启用视觉样式，显示登录窗体。
    ''' </summary>
    Module Program

        <STAThread()>
        Sub Main()
            Application.EnableVisualStyles()
            Application.SetCompatibleTextRenderingDefault(False)
            Application.Run(New frmLogin())
        End Sub

    End Module

End Namespace
