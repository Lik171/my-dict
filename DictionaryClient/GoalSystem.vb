Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.IO
Imports System.Text
Imports System.Windows.Forms

Namespace DictionaryClient

    ''' <summary>
    ''' 个人学习目标系统：每日目标、连续打卡、学习热力图与成就徽章。
    ''' 目标值存在本地用户配置（不占用四个数据文件），学习记录复用服务端日志。
    ''' </summary>
    Partial Public Class frmMain

        Private navGoal As Button = Nothing
        Private pnlGoal As Panel = Nothing
        Private numGoal As NumericUpDown = Nothing
        Private lblGoalProgress As Label = Nothing
        Private barGoal As ProgressBar = Nothing
        Private lblGoalStreak As Label = Nothing
        Private lblGoalDays As Label = Nothing
        Private lblGoalTotal As Label = Nothing
        Private lblGoalWords As Label = Nothing
        Private pnlHeatmap As Panel = Nothing
        Private pnlBadges As Panel = Nothing
        Private lblGoalTip As Label = Nothing

        Private _goalDays As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Private _goalToday As Integer = 0
        Private _goalTotal As Integer = 0
        Private _goalUnique As Integer = 0
        Private _goalPersonal As Integer = 0
        Private _dailyGoal As Integer = 20

        Friend Sub InitGoalSystem()
            CreateGoalNav()
            CreateGoalPage()
            _dailyGoal = LoadDailyGoal()
        End Sub

        Private Sub CreateGoalNav()
            navGoal = MakeNavButton("◎    目标打卡", 440)
            AddHandler navGoal.Click, AddressOf navGoal_Click
        End Sub

        Private Sub CreateGoalPage()
            pnlGoal = MakePagePanel()
            pnlGoal.Name = "pnlGoal"

            Dim title As New Label()
            title.Text = "我的学习目标"
            title.Font = New Font("Microsoft YaHei", 15.0!, FontStyle.Bold)
            title.ForeColor = BrandInk
            title.Location = New Point(24, 16)
            title.AutoSize = True
            pnlGoal.Controls.Add(title)

            Dim subTitle As New Label()
            subTitle.Text = BrandSlogan
            subTitle.Font = New Font("Microsoft YaHei", 9.0!)
            subTitle.ForeColor = BrandTeal
            subTitle.Location = New Point(150, 22)
            subTitle.AutoSize = True
            pnlGoal.Controls.Add(subTitle)

            ' 每日目标设置
            Dim lblSet As New Label()
            lblSet.Text = "每日目标"
            lblSet.Font = New Font("Microsoft YaHei", 10.0!)
            lblSet.ForeColor = BrandInk
            lblSet.Location = New Point(24, 56)
            lblSet.AutoSize = True
            pnlGoal.Controls.Add(lblSet)

            numGoal = New NumericUpDown()
            numGoal.Minimum = 1
            numGoal.Maximum = 500
            numGoal.Value = 20
            numGoal.Size = New Size(70, 26)
            numGoal.Location = New Point(92, 52)
            numGoal.Font = New Font("Microsoft YaHei", 9.0!)
            pnlGoal.Controls.Add(numGoal)

            Dim lblUnit As New Label()
            lblUnit.Text = "词 / 天"
            lblUnit.Location = New Point(168, 57)
            lblUnit.AutoSize = True
            lblUnit.ForeColor = Muted
            pnlGoal.Controls.Add(lblUnit)

            Dim btnSaveGoal As New Button()
            btnSaveGoal.Text = "保存目标"
            btnSaveGoal.Size = New Size(88, 28)
            btnSaveGoal.Location = New Point(230, 52)
            btnSaveGoal.Font = New Font("Microsoft YaHei", 9.0!)
            btnSaveGoal.FlatStyle = FlatStyle.Flat
            btnSaveGoal.BackColor = BrandInk
            btnSaveGoal.ForeColor = Color.White
            btnSaveGoal.Cursor = Cursors.Hand
            AddHandler btnSaveGoal.Click, AddressOf btnSaveGoal_Click
            pnlGoal.Controls.Add(btnSaveGoal)

            lblGoalProgress = New Label()
            lblGoalProgress.Text = "今日进度：0 / 20"
            lblGoalProgress.Location = New Point(350, 57)
            lblGoalProgress.AutoSize = True
            lblGoalProgress.Font = New Font("Microsoft YaHei", 9.0!)
            lblGoalProgress.ForeColor = BrandInk
            pnlGoal.Controls.Add(lblGoalProgress)

            barGoal = New ProgressBar()
            barGoal.Location = New Point(24, 90)
            barGoal.Size = New Size(672, 16)
            barGoal.Style = ProgressBarStyle.Continuous
            barGoal.ForeColor = BrandTeal
            pnlGoal.Controls.Add(barGoal)

            ' 四个指标卡
            lblGoalStreak = MakeMetricCard("连续打卡", "0 天", 24, 122, BrandTeal)
            lblGoalDays = MakeMetricCard("累计学习", "0 天", 190, 122, BrandGold)
            lblGoalTotal = MakeMetricCard("累计查询", "0 次", 356, 122, BrandInk)
            lblGoalWords = MakeMetricCard("独立词数", "0 词", 522, 122, BrandTeal)

            ' 学习热力图
            Dim heatTitle As New Label()
            heatTitle.Text = "最近 35 天学习热力图"
            heatTitle.Font = New Font("Microsoft YaHei", 10.0!, FontStyle.Bold)
            heatTitle.ForeColor = BrandInk
            heatTitle.Location = New Point(24, 196)
            heatTitle.AutoSize = True
            pnlGoal.Controls.Add(heatTitle)

            pnlHeatmap = New Panel()
            pnlHeatmap.Location = New Point(24, 220)
            pnlHeatmap.Size = New Size(320, 180)
            AddHandler pnlHeatmap.Paint, AddressOf pnlHeatmap_Paint
            pnlGoal.Controls.Add(pnlHeatmap)

            ' 成就徽章
            Dim badgeTitle As New Label()
            badgeTitle.Text = "成就徽章"
            badgeTitle.Font = New Font("Microsoft YaHei", 10.0!, FontStyle.Bold)
            badgeTitle.ForeColor = BrandInk
            badgeTitle.Location = New Point(380, 196)
            badgeTitle.AutoSize = True
            pnlGoal.Controls.Add(badgeTitle)

            pnlBadges = New Panel()
            pnlBadges.Location = New Point(380, 220)
            pnlBadges.Size = New Size(316, 230)
            pnlGoal.Controls.Add(pnlBadges)

            lblGoalTip = New Label()
            lblGoalTip.Text = "提示：查询单词会自动记入日志，打卡与统计实时更新"
            lblGoalTip.Font = New Font("Microsoft YaHei", 8.5!)
            lblGoalTip.ForeColor = Muted
            lblGoalTip.Location = New Point(24, 406)
            lblGoalTip.Anchor = AnchorStyles.Bottom Or AnchorStyles.Left
            lblGoalTip.AutoSize = True
            pnlGoal.Controls.Add(lblGoalTip)

            pnlGoal.Visible = False
        End Sub

        Private Function MakeMetricCard(caption As String, value As String,
                                        x As Integer, y As Integer, accent As Color) As Label
            Dim card As New Panel()
            card.Location = New Point(x, y)
            card.Size = New Size(156, 64)
            card.BackColor = Color.White
            card.BorderStyle = BorderStyle.FixedSingle
            pnlGoal.Controls.Add(card)

            Dim cap As New Label()
            cap.Text = caption
            cap.Font = New Font("Microsoft YaHei", 8.5!)
            cap.ForeColor = Muted
            cap.Location = New Point(12, 8)
            cap.AutoSize = True
            card.Controls.Add(cap)

            Dim val As New Label()
            val.Text = value
            val.Font = New Font("Microsoft YaHei", 15.0!, FontStyle.Bold)
            val.ForeColor = accent
            val.Location = New Point(12, 28)
            val.AutoSize = True
            card.Controls.Add(val)
            Return val
        End Function

        Private Sub navGoal_Click(sender As Object, e As EventArgs)
            ShowPage("goal")
        End Sub

        Private Sub btnSaveGoal_Click(sender As Object, e As EventArgs)
            _dailyGoal = CInt(numGoal.Value)
            SaveDailyGoal(_dailyGoal)
            RefreshGoalMetrics()
            lblGoalTip.Text = "目标已保存：每天 " & _dailyGoal & " 词，坚持就是胜利"
        End Sub

        ''' <summary>进入目标页时拉取统计数据与打卡日期。</summary>
        Friend Sub LoadGoal()
            Try
                Dim stats As List(Of String) = TcpHelper.Send(
                    String.Join(ControlChars.Tab.ToString(), "STATS", _username))
                If stats.Count > 0 AndAlso
                   stats(0).StartsWith("STATS", StringComparison.OrdinalIgnoreCase) Then
                    Dim p As String() = stats(0).Split(ControlChars.Tab)
                    Integer.TryParse(If(p.Length > 4, p(4), "0"), _goalToday)
                    Integer.TryParse(If(p.Length > 1, p(1), "0"), _goalTotal)
                    Integer.TryParse(If(p.Length > 2, p(2), "0"), _goalUnique)
                    Integer.TryParse(If(p.Length > 3, p(3), "0"), _goalPersonal)
                End If

                _goalDays.Clear()
                Dim days As List(Of String) = TcpHelper.Send(
                    String.Join(ControlChars.Tab.ToString(), "STUDYDATES", _username))
                For Each line As String In days
                    If line.StartsWith("DAY", StringComparison.OrdinalIgnoreCase) Then
                        Dim p As String() = line.Split(ControlChars.Tab)
                        If p.Length >= 2 Then _goalDays.Add(p(1).Trim())
                    End If
                Next

                RefreshGoalMetrics()
            Catch ex As Exception
                lblGoalTip.Text = "统计数据载入失败：" & ex.Message
            End Try
        End Sub

        Private Function CalcStreak() As Integer
            Dim streak As Integer = 0
            Dim d As DateTime = DateTime.Today
            If Not _goalDays.Contains(d.ToString("yyyy-MM-dd")) Then
                d = d.AddDays(-1)
            End If
            While _goalDays.Contains(d.ToString("yyyy-MM-dd"))
                streak += 1
                d = d.AddDays(-1)
            End While
            Return streak
        End Function

        Private Sub RefreshGoalMetrics()
            numGoal.Value = Math.Max(numGoal.Minimum, Math.Min(numGoal.Maximum, _dailyGoal))
            lblGoalProgress.Text = "今日进度：" & _goalToday & " / " & _dailyGoal & " 词"
            barGoal.Maximum = Math.Max(1, _dailyGoal)
            barGoal.Value = Math.Min(barGoal.Maximum, _goalToday)

            lblGoalStreak.Text = CalcStreak().ToString() & " 天"
            lblGoalDays.Text = _goalDays.Count.ToString() & " 天"
            lblGoalTotal.Text = _goalTotal.ToString() & " 次"
            lblGoalWords.Text = _goalUnique.ToString() & " 词"

            pnlHeatmap.Invalidate()
            RenderBadges()
        End Sub

        Private Sub pnlHeatmap_Paint(sender As Object, e As PaintEventArgs)
            Dim g As Graphics = e.Graphics
            g.Clear(Color.White)
            g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias

            Dim cell As Integer = 20
            Dim gap As Integer = 5
            Dim start As DateTime = DateTime.Today.AddDays(-34)

            For i As Integer = 0 To 34
                Dim d As DateTime = start.AddDays(i)
                Dim col As Integer = i \ 7
                Dim row As Integer = i Mod 7
                Dim x As Integer = 8 + col * (cell + gap)
                Dim y As Integer = 8 + row * (cell + gap)

                Dim key As String = d.ToString("yyyy-MM-dd")
                Dim brush As Brush
                If _goalDays.Contains(key) Then
                    brush = New SolidBrush(If(d = DateTime.Today, BrandGold, BrandTeal))
                Else
                    brush = New SolidBrush(Color.FromArgb(238, 242, 246))
                End If

                g.FillRectangle(brush, New Rectangle(x, y, cell, cell))
                brush.Dispose()
            Next

            Dim capFont As New Font("Microsoft YaHei", 8.0!)
            Using capBrush As New SolidBrush(Muted)
                g.DrawString("35 天前", capFont, capBrush, 8, 163)
                g.DrawString("今天", capFont, capBrush, 168, 163)
            End Using
            capFont.Dispose()
        End Sub

        Private Sub RenderBadges()
            pnlBadges.Controls.Clear()
            Dim streak As Integer = CalcStreak()

            Dim definitions As New List(Of String())()
            definitions.Add(New String() {"初次启程", If(_goalTotal >= 1, "★", "☆"), "完成第一次查询"})
            definitions.Add(New String() {"今日达标", If(_goalToday >= _dailyGoal, "★", "☆"), "达成每日目标"})
            definitions.Add(New String() {"七日坚持", If(streak >= 7, "★", "☆"), "连续打卡 7 天"})
            definitions.Add(New String() {"百词斩", If(_goalUnique >= 100, "★", "☆"), "累计 100 个词"})
            definitions.Add(New String() {"千词达人", If(_goalUnique >= 1000, "★", "☆"), "累计 1000 个词"})
            definitions.Add(New String() {"生词收藏家", If(_goalPersonal >= 10, "★", "☆"), "生词本 10 词"})
            definitions.Add(New String() {"日志常客", If(_goalTotal >= 100, "★", "☆"), "查询 100 次"})
            definitions.Add(New String() {"月度坚持", If(_goalDays.Count >= 30, "★", "☆"), "累计 30 天"})

            Dim y As Integer = 4
            For Each def As String() In definitions
                Dim unlocked As Boolean = (def(1) = "★")
                Dim lbl As New Label()
                lbl.Text = def(1) & "  " & def(0) & "  —  " & def(2)
                lbl.Font = New Font("Microsoft YaHei", 9.0!,
                                    If(unlocked, FontStyle.Bold, FontStyle.Regular))
                lbl.ForeColor = If(unlocked, BrandTeal, Color.FromArgb(170, 178, 188))
                lbl.Location = New Point(6, y)
                lbl.AutoSize = True
                pnlBadges.Controls.Add(lbl)
                y += 27
            Next
        End Sub

        Private Function SettingsPath() As String
            Dim dir As String = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LikWord")
            Directory.CreateDirectory(dir)
            Return Path.Combine(dir, "settings.ini")
        End Function

        Private Function LoadDailyGoal() As Integer
            Try
                If File.Exists(SettingsPath()) Then
                    For Each line As String In File.ReadAllLines(SettingsPath())
                        If line.StartsWith("dailyGoal=", StringComparison.OrdinalIgnoreCase) Then
                            Dim v As Integer = 0
                            If Integer.TryParse(line.Substring(10).Trim(), v) AndAlso v > 0 Then Return v
                        End If
                    Next
                End If
            Catch
            End Try
            Return 20
        End Function

        Private Sub SaveDailyGoal(value As Integer)
            Try
                File.WriteAllText(SettingsPath(), "dailyGoal=" & value.ToString(),
                                  New UTF8Encoding(False))
            Catch
            End Try
        End Sub

    End Class

End Namespace
