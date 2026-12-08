Imports System
Imports System.Security.Cryptography
Imports System.Text

Namespace DictionaryServer

    ''' <summary>
    ''' 安全工具类：负责生成随机盐值，并对密码执行 SHA256 加盐单向哈希。
    ''' 数据库中绝不保存明文密码，只保存 salt 与 hash，符合需求中的“密码单向加密”。
    ''' </summary>
    Public NotInheritable Class SecurityHelper

        ' 私有构造函数，禁止实例化（纯静态工具类）。
        Private Sub New()
        End Sub

        ''' <summary>
        ''' 生成 16 字节随机盐，并以十六进制字符串返回（32 个字符）。
        ''' 使用 RNGCryptoServiceProvider 而非 Random，保证密码学强度。
        ''' </summary>
        Public Shared Function GenerateSalt() As String
            Dim saltBytes(15) As Byte
            Using rng As New RNGCryptoServiceProvider()
                rng.GetBytes(saltBytes)
            End Using
            Return BitConverter.ToString(saltBytes).Replace("-", "").ToLowerInvariant()
        End Function

        ''' <summary>
        ''' 计算 SHA256( salt + password ) 的十六进制摘要。
        ''' 相同密码 + 不同盐 => 不同哈希，可有效防御彩虹表攻击。
        ''' </summary>
        ''' <param name="password">用户输入的明文密码</param>
        ''' <param name="salt">GenerateSalt 生成的盐值</param>
        ''' <returns>64 位小写十六进制字符串</returns>
        Public Shared Function ComputeHash(password As String, salt As String) As String
            Dim plainText As String = salt & password
            Dim data As Byte() = Encoding.UTF8.GetBytes(plainText)
            Dim hashBytes As Byte() = Nothing

            Using sha As SHA256 = SHA256.Create()
                hashBytes = sha.ComputeHash(data)
            End Using

            Return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant()
        End Function

        ''' <summary>
        ''' 校验密码是否正确：用文件中取出的 salt 重新计算哈希，与保存的 hash 比对。
        ''' </summary>
        Public Shared Function Verify(password As String, salt As String, expectedHash As String) As Boolean
            Dim actual As String = ComputeHash(password, salt)
            ' 使用固定时间比较的简化版（演示项目中直接字符串比较即可）。
            Return String.Equals(actual, expectedHash, StringComparison.OrdinalIgnoreCase)
        End Function

    End Class

End Namespace
