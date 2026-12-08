Imports System.Windows.Forms

Namespace DictionaryClient

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class frmMain
        Inherits Form

        <System.Diagnostics.DebuggerNonUserCode()>
        Protected Overrides Sub Dispose(disposing As Boolean)
            Try
                If disposing AndAlso components IsNot Nothing Then
                    components.Dispose()
                End If
            Finally
                MyBase.Dispose(disposing)
            End Try
        End Sub

        Private components As System.ComponentModel.IContainer = Nothing

        <System.Diagnostics.DebuggerStepThrough()>
        Private Sub InitializeComponent()
            Me.components = New System.ComponentModel.Container()
            Dim navBg As System.Drawing.Color = System.Drawing.Color.FromArgb(22, 40, 63)
            Dim gold As System.Drawing.Color = System.Drawing.Color.FromArgb(201, 169, 97)
            Dim canvas As System.Drawing.Color = System.Drawing.Color.FromArgb(244, 241, 234)
            Dim ink As System.Drawing.Color = System.Drawing.Color.FromArgb(44, 62, 80)
            Dim muted As System.Drawing.Color = System.Drawing.Color.FromArgb(130, 145, 155)

            Me.pnlNav = New Panel()
            Me.pnlBrand = New Panel()
            Me.lblBrand = New Label()
            Me.lblBrandSub = New Label()
            Me.navQuery = New Button()
            Me.navDict = New Button()
            Me.navLog = New Button()
            Me.navAbout = New Button()
            Me.pnlNavFoot = New Panel()
            Me.lblNavUser = New Label()
            Me.lblNavTip = New Label()

            Me.pnlContent = New Panel()
            Me.pnlHeader = New Panel()
            Me.lblTitle = New Label()
            Me.lblSubtitle = New Label()

            Me.pnlQuery = New Panel()
            Me.pnlSearchCard = New Panel()
            Me.txtWord = New TextBox()
            Me.btnQuery = New Button()
            Me.pnlResultCard = New Panel()
            Me.tblDetails = New TableLayoutPanel()
            Me.lblChineseTitle = New Label()
            Me.txtChinese = New TextBox()
            Me.lblEnglishTitle = New Label()
            Me.txtEnglish = New TextBox()
            Me.lblPhrasesTitle = New Label()
            Me.txtPhrases = New TextBox()
            Me.lblExampleTitle = New Label()
            Me.txtExample = New TextBox()
            Me.pnlCandidates = New Panel()
            Me.lblWordBig = New Label()
            Me.lblSourceBadge = New Label()
            Me.lblPhonetic = New Label()
            Me.btnAddWord = New Button()
            Me.lblSearchHint = New Label()

            Me.pnlDict = New Panel()
            Me.lblDictScope = New Label()
            Me.txtFilter = New TextBox()
            Me.lblFilterLabel = New Label()
            Me.dgvDict = New DataGridView()
            Me.lblDictCount = New Label()
            Me.lblDictHint = New Label()

            Me.pnlLog = New Panel()
            Me.btnRefreshLog = New Button()
            Me.lblLogHint = New Label()
            Me.dgvLogs = New DataGridView()

            Me.pnlAbout = New Panel()
            Me.lblAboutTitle = New Label()
            Me.lblAboutBody = New Label()

            Me.pnlNav.SuspendLayout()
            Me.pnlBrand.SuspendLayout()
            Me.pnlNavFoot.SuspendLayout()
            Me.pnlContent.SuspendLayout()
            Me.pnlHeader.SuspendLayout()
            Me.pnlQuery.SuspendLayout()
            Me.pnlSearchCard.SuspendLayout()
            Me.pnlResultCard.SuspendLayout()
            Me.tblDetails.SuspendLayout()
            Me.pnlCandidates.SuspendLayout()
            Me.pnlDict.SuspendLayout()
            Me.pnlLog.SuspendLayout()
            Me.pnlAbout.SuspendLayout()
            CType(Me.dgvDict, System.ComponentModel.ISupportInitialize).BeginInit()
            CType(Me.dgvLogs, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.SuspendLayout()
            '
            ' pnlNav
            '
            Me.pnlNav.BackColor = navBg
            Me.pnlNav.Controls.Add(Me.lblNavTip)
            Me.pnlNav.Controls.Add(Me.lblNavUser)
            Me.pnlNav.Controls.Add(Me.pnlNavFoot)
            Me.pnlNav.Controls.Add(Me.navAbout)
            Me.pnlNav.Controls.Add(Me.navLog)
            Me.pnlNav.Controls.Add(Me.navDict)
            Me.pnlNav.Controls.Add(Me.navQuery)
            Me.pnlNav.Controls.Add(Me.pnlBrand)
            Me.pnlNav.Dock = DockStyle.Left
            Me.pnlNav.Location = New System.Drawing.Point(0, 0)
            Me.pnlNav.Name = "pnlNav"
            Me.pnlNav.Size = New System.Drawing.Size(180, 600)
            '
            ' pnlBrand
            '
            Me.pnlBrand.BackColor = System.Drawing.Color.FromArgb(16, 30, 48)
            Me.pnlBrand.Controls.Add(Me.lblBrandSub)
            Me.pnlBrand.Controls.Add(Me.lblBrand)
            Me.pnlBrand.Dock = DockStyle.Top
            Me.pnlBrand.Location = New System.Drawing.Point(0, 0)
            Me.pnlBrand.Name = "pnlBrand"
            Me.pnlBrand.Size = New System.Drawing.Size(180, 92)
            '
            ' lblBrand
            '
            Me.lblBrand.AutoSize = True
            Me.lblBrand.Font = New System.Drawing.Font("Microsoft YaHei", 22.0!, System.Drawing.FontStyle.Bold)
            Me.lblBrand.ForeColor = gold
            Me.lblBrand.Location = New System.Drawing.Point(22, 16)
            Me.lblBrand.Name = "lblBrand"
            Me.lblBrand.Size = New System.Drawing.Size(140, 42)
            Me.lblBrand.Text = "词 · 典"
            '
            ' lblBrandSub
            '
            Me.lblBrandSub.AutoSize = True
            Me.lblBrandSub.Font = New System.Drawing.Font("Segoe UI", 8.0!, System.Drawing.FontStyle.Regular)
            Me.lblBrandSub.ForeColor = System.Drawing.Color.FromArgb(120, 140, 160)
            Me.lblBrandSub.Location = New System.Drawing.Point(24, 60)
            Me.lblBrandSub.Name = "lblBrandSub"
            Me.lblBrandSub.Size = New System.Drawing.Size(140, 15)
            Me.lblBrandSub.Text = "WORDS  &  MEANINGS"
            '
            ' navQuery
            '
            Me.navQuery.BackColor = System.Drawing.Color.FromArgb(31, 58, 95)
            Me.navQuery.FlatAppearance.BorderSize = 0
            Me.navQuery.FlatStyle = FlatStyle.Flat
            Me.navQuery.Font = New System.Drawing.Font("Microsoft YaHei", 11.0!)
            Me.navQuery.ForeColor = System.Drawing.Color.White
            Me.navQuery.Location = New System.Drawing.Point(0, 104)
            Me.navQuery.Name = "navQuery"
            Me.navQuery.Size = New System.Drawing.Size(180, 48)
            Me.navQuery.TabIndex = 0
            Me.navQuery.Text = "⌕    查  词"
            Me.navQuery.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            Me.navQuery.UseVisualStyleBackColor = False
            '
            ' navDict
            '
            Me.navDict.BackColor = System.Drawing.Color.Transparent
            Me.navDict.FlatAppearance.BorderSize = 0
            Me.navDict.FlatStyle = FlatStyle.Flat
            Me.navDict.Font = New System.Drawing.Font("Microsoft YaHei", 11.0!)
            Me.navDict.ForeColor = System.Drawing.Color.FromArgb(180, 195, 210)
            Me.navDict.Location = New System.Drawing.Point(0, 152)
            Me.navDict.Name = "navDict"
            Me.navDict.Size = New System.Drawing.Size(180, 48)
            Me.navDict.TabIndex = 1
            Me.navDict.Text = "▤    词  库"
            Me.navDict.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            Me.navDict.UseVisualStyleBackColor = False
            '
            ' navLog
            '
            Me.navLog.BackColor = System.Drawing.Color.Transparent
            Me.navLog.FlatAppearance.BorderSize = 0
            Me.navLog.FlatStyle = FlatStyle.Flat
            Me.navLog.Font = New System.Drawing.Font("Microsoft YaHei", 11.0!)
            Me.navLog.ForeColor = System.Drawing.Color.FromArgb(180, 195, 210)
            Me.navLog.Location = New System.Drawing.Point(0, 200)
            Me.navLog.Name = "navLog"
            Me.navLog.Size = New System.Drawing.Size(180, 48)
            Me.navLog.TabIndex = 2
            Me.navLog.Text = "◷    学习日志"
            Me.navLog.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            Me.navLog.UseVisualStyleBackColor = False
            '
            ' navAbout
            '
            Me.navAbout.BackColor = System.Drawing.Color.Transparent
            Me.navAbout.FlatAppearance.BorderSize = 0
            Me.navAbout.FlatStyle = FlatStyle.Flat
            Me.navAbout.Font = New System.Drawing.Font("Microsoft YaHei", 11.0!)
            Me.navAbout.ForeColor = System.Drawing.Color.FromArgb(180, 195, 210)
            Me.navAbout.Location = New System.Drawing.Point(0, 248)
            Me.navAbout.Name = "navAbout"
            Me.navAbout.Size = New System.Drawing.Size(180, 48)
            Me.navAbout.TabIndex = 3
            Me.navAbout.Text = "ⓘ    关  于"
            Me.navAbout.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            Me.navAbout.UseVisualStyleBackColor = False
            '
            ' pnlNavFoot
            '
            Me.pnlNavFoot.BackColor = System.Drawing.Color.FromArgb(16, 30, 48)
            Me.pnlNavFoot.Dock = DockStyle.Bottom
            Me.pnlNavFoot.Location = New System.Drawing.Point(0, 520)
            Me.pnlNavFoot.Name = "pnlNavFoot"
            Me.pnlNavFoot.Size = New System.Drawing.Size(180, 80)
            '
            ' lblNavUser
            '
            Me.lblNavUser.AutoSize = True
            Me.lblNavUser.Font = New System.Drawing.Font("Microsoft YaHei", 10.0!, System.Drawing.FontStyle.Bold)
            Me.lblNavUser.ForeColor = gold
            Me.lblNavUser.Location = New System.Drawing.Point(20, 540)
            Me.lblNavUser.Name = "lblNavUser"
            Me.lblNavUser.Size = New System.Drawing.Size(140, 20)
            Me.lblNavUser.TabIndex = 0
            Me.lblNavUser.Text = "当前用户：-"
            '
            ' lblNavTip
            '
            Me.lblNavTip.AutoSize = True
            Me.lblNavTip.Font = New System.Drawing.Font("Microsoft YaHei", 8.0!)
            Me.lblNavTip.ForeColor = System.Drawing.Color.FromArgb(100, 120, 140)
            Me.lblNavTip.Location = New System.Drawing.Point(20, 566)
            Me.lblNavTip.Name = "lblNavTip"
            Me.lblNavTip.Size = New System.Drawing.Size(140, 16)
            Me.lblNavTip.Text = "C/S 架构 · 本地服务"
            '
            ' pnlContent
            '
            Me.pnlContent.BackColor = canvas
            Me.pnlContent.Controls.Add(Me.pnlAbout)
            Me.pnlContent.Controls.Add(Me.pnlLog)
            Me.pnlContent.Controls.Add(Me.pnlDict)
            Me.pnlContent.Controls.Add(Me.pnlQuery)
            Me.pnlContent.Controls.Add(Me.pnlHeader)
            Me.pnlContent.Dock = DockStyle.Fill
            Me.pnlContent.Location = New System.Drawing.Point(180, 0)
            Me.pnlContent.Name = "pnlContent"
            Me.pnlContent.Size = New System.Drawing.Size(720, 600)
            '
            ' pnlHeader
            '
            Me.pnlHeader.BackColor = System.Drawing.Color.White
            Me.pnlHeader.Controls.Add(Me.lblSubtitle)
            Me.pnlHeader.Controls.Add(Me.lblTitle)
            Me.pnlHeader.Dock = DockStyle.Top
            Me.pnlHeader.Location = New System.Drawing.Point(0, 0)
            Me.pnlHeader.Name = "pnlHeader"
            Me.pnlHeader.Size = New System.Drawing.Size(720, 72)
            '
            ' lblTitle
            '
            Me.lblTitle.AutoSize = True
            Me.lblTitle.Font = New System.Drawing.Font("Microsoft YaHei", 16.0!, System.Drawing.FontStyle.Bold)
            Me.lblTitle.ForeColor = System.Drawing.Color.FromArgb(31, 58, 95)
            Me.lblTitle.Location = New System.Drawing.Point(28, 14)
            Me.lblTitle.Name = "lblTitle"
            Me.lblTitle.Size = New System.Drawing.Size(120, 30)
            Me.lblTitle.Text = "查词"
            '
            ' lblSubtitle
            '
            Me.lblSubtitle.AutoSize = True
            Me.lblSubtitle.Font = New System.Drawing.Font("Microsoft YaHei", 9.0!)
            Me.lblSubtitle.ForeColor = muted
            Me.lblSubtitle.Location = New System.Drawing.Point(30, 46)
            Me.lblSubtitle.Name = "lblSubtitle"
            Me.lblSubtitle.Size = New System.Drawing.Size(500, 17)
            Me.lblSubtitle.Text = "检索公共词库与你的个人词库"
            '
            ' pnlQuery
            '
            Me.pnlQuery.BackColor = canvas
            Me.pnlQuery.Controls.Add(Me.lblSearchHint)
            Me.pnlQuery.Controls.Add(Me.btnAddWord)
            Me.pnlQuery.Controls.Add(Me.pnlResultCard)
            Me.pnlQuery.Controls.Add(Me.pnlSearchCard)
            Me.pnlQuery.Dock = DockStyle.Fill
            Me.pnlQuery.Location = New System.Drawing.Point(0, 72)
            Me.pnlQuery.Name = "pnlQuery"
            Me.pnlQuery.Size = New System.Drawing.Size(720, 528)
            '
            ' pnlSearchCard
            '
            Me.pnlSearchCard.BackColor = System.Drawing.Color.White
            Me.pnlSearchCard.Controls.Add(Me.btnQuery)
            Me.pnlSearchCard.Controls.Add(Me.txtWord)
            Me.pnlSearchCard.Location = New System.Drawing.Point(28, 24)
            Me.pnlSearchCard.Name = "pnlSearchCard"
            Me.pnlSearchCard.Size = New System.Drawing.Size(664, 74)
            '
            ' txtWord
            '
            Me.txtWord.BorderStyle = BorderStyle.None
            Me.txtWord.Font = New System.Drawing.Font("Microsoft YaHei", 14.0!)
            Me.txtWord.ForeColor = ink
            Me.txtWord.Location = New System.Drawing.Point(24, 22)
            Me.txtWord.Name = "txtWord"
            Me.txtWord.Size = New System.Drawing.Size(420, 30)
            Me.txtWord.TabIndex = 0
            '
            ' btnQuery
            '
            Me.btnQuery.BackColor = System.Drawing.Color.FromArgb(31, 58, 95)
            Me.btnQuery.FlatAppearance.BorderSize = 0
            Me.btnQuery.FlatStyle = FlatStyle.Flat
            Me.btnQuery.Font = New System.Drawing.Font("Microsoft YaHei", 11.0!, System.Drawing.FontStyle.Bold)
            Me.btnQuery.ForeColor = System.Drawing.Color.White
            Me.btnQuery.Location = New System.Drawing.Point(488, 15)
            Me.btnQuery.Name = "btnQuery"
            Me.btnQuery.Size = New System.Drawing.Size(160, 44)
            Me.btnQuery.TabIndex = 1
            Me.btnQuery.Text = "检  索"
            Me.btnQuery.UseVisualStyleBackColor = False
            '
            ' lblSearchHint
            '
            Me.lblSearchHint.AutoSize = True
            Me.lblSearchHint.ForeColor = muted
            Me.lblSearchHint.Location = New System.Drawing.Point(32, 104)
            Me.lblSearchHint.Name = "lblSearchHint"
            Me.lblSearchHint.Size = New System.Drawing.Size(560, 17)
            Me.lblSearchHint.TabIndex = 0
            Me.lblSearchHint.Text = "输入单词后回车，或点击「检索」"
            '
            ' pnlResultCard
            '
            Me.pnlResultCard.BackColor = System.Drawing.Color.White
            Me.pnlResultCard.Controls.Add(Me.lblPhonetic)
            Me.pnlResultCard.Controls.Add(Me.lblSourceBadge)
            Me.pnlResultCard.Controls.Add(Me.lblWordBig)
            Me.pnlResultCard.Controls.Add(Me.tblDetails)
            Me.pnlResultCard.Controls.Add(Me.pnlCandidates)
            Me.pnlResultCard.Location = New System.Drawing.Point(28, 130)
            Me.pnlResultCard.Name = "pnlResultCard"
            Me.pnlResultCard.Size = New System.Drawing.Size(664, 350)
            '
            ' lblWordBig
            '
            Me.lblWordBig.AutoSize = True
            Me.lblWordBig.Font = New System.Drawing.Font("Microsoft YaHei", 24.0!, System.Drawing.FontStyle.Bold)
            Me.lblWordBig.ForeColor = System.Drawing.Color.FromArgb(31, 58, 95)
            Me.lblWordBig.Location = New System.Drawing.Point(26, 22)
            Me.lblWordBig.Name = "lblWordBig"
            Me.lblWordBig.Size = New System.Drawing.Size(200, 42)
            Me.lblWordBig.TabIndex = 0
            Me.lblWordBig.Text = "word"
            '
            ' lblSourceBadge
            '
            Me.lblSourceBadge.AutoSize = True
            Me.lblSourceBadge.BackColor = System.Drawing.Color.FromArgb(232, 240, 248)
            Me.lblSourceBadge.Font = New System.Drawing.Font("Microsoft YaHei", 9.0!)
            Me.lblSourceBadge.ForeColor = System.Drawing.Color.FromArgb(31, 58, 95)
            Me.lblSourceBadge.Location = New System.Drawing.Point(540, 32)
            Me.lblSourceBadge.Name = "lblSourceBadge"
            Me.lblSourceBadge.Padding = New Padding(8, 4, 8, 4)
            Me.lblSourceBadge.Size = New System.Drawing.Size(90, 26)
            Me.lblSourceBadge.TabIndex = 1
            Me.lblSourceBadge.Text = "待检索"
            '
            ' tblDetails —— 固定四区块，行高百分比随窗口缩放
            '
            Me.tblDetails.BackColor = System.Drawing.Color.White
            Me.tblDetails.CellBorderStyle = TableLayoutPanelCellBorderStyle.None
            Me.tblDetails.ColumnCount = 2
            Me.tblDetails.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 88.0!))
            Me.tblDetails.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0!))
            Me.tblDetails.RowCount = 4
            Me.tblDetails.RowStyles.Add(New RowStyle(SizeType.Percent, 26.0!))
            Me.tblDetails.RowStyles.Add(New RowStyle(SizeType.Percent, 26.0!))
            Me.tblDetails.RowStyles.Add(New RowStyle(SizeType.Percent, 22.0!))
            Me.tblDetails.RowStyles.Add(New RowStyle(SizeType.Percent, 26.0!))
            Me.tblDetails.Location = New System.Drawing.Point(26, 78)
            Me.tblDetails.Name = "tblDetails"
            Me.tblDetails.Padding = New Padding(0, 4, 14, 10)
            Me.tblDetails.Size = New System.Drawing.Size(612, 260)
            Me.tblDetails.TabIndex = 20
            Me.tblDetails.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or
                                   AnchorStyles.Left Or AnchorStyles.Right
            '
            ' 中文释义
            '
            Me.lblChineseTitle.Dock = DockStyle.Fill
            Me.lblChineseTitle.Font = New System.Drawing.Font("Microsoft YaHei", 9.0!, System.Drawing.FontStyle.Bold)
            Me.lblChineseTitle.ForeColor = gold
            Me.lblChineseTitle.Location = New System.Drawing.Point(3, 7)
            Me.lblChineseTitle.Name = "lblChineseTitle"
            Me.lblChineseTitle.Padding = New Padding(4, 0, 0, 0)
            Me.lblChineseTitle.Size = New System.Drawing.Size(88, 60)
            Me.lblChineseTitle.Text = "中文释义"
            Me.lblChineseTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            Me.tblDetails.Controls.Add(Me.lblChineseTitle, 0, 0)
            Me.txtChinese.BorderStyle = BorderStyle.FixedSingle
            Me.txtChinese.Dock = DockStyle.Fill
            Me.txtChinese.Font = New System.Drawing.Font("Microsoft YaHei", 10.5!)
            Me.txtChinese.ForeColor = ink
            Me.txtChinese.Location = New System.Drawing.Point(94, 4)
            Me.txtChinese.Multiline = True
            Me.txtChinese.Name = "txtChinese"
            Me.txtChinese.ReadOnly = True
            Me.txtChinese.ScrollBars = ScrollBars.Vertical
            Me.txtChinese.Size = New System.Drawing.Size(478, 62)
            Me.txtChinese.TabIndex = 21
            Me.tblDetails.Controls.Add(Me.txtChinese, 1, 0)
            '
            ' 英文释义
            '
            Me.lblEnglishTitle.Dock = DockStyle.Fill
            Me.lblEnglishTitle.Font = New System.Drawing.Font("Microsoft YaHei", 9.0!, System.Drawing.FontStyle.Bold)
            Me.lblEnglishTitle.ForeColor = gold
            Me.lblEnglishTitle.Location = New System.Drawing.Point(3, 70)
            Me.lblEnglishTitle.Name = "lblEnglishTitle"
            Me.lblEnglishTitle.Padding = New Padding(4, 0, 0, 0)
            Me.lblEnglishTitle.Size = New System.Drawing.Size(88, 60)
            Me.lblEnglishTitle.Text = "英文释义"
            Me.lblEnglishTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            Me.tblDetails.Controls.Add(Me.lblEnglishTitle, 0, 1)
            Me.txtEnglish.BorderStyle = BorderStyle.FixedSingle
            Me.txtEnglish.Dock = DockStyle.Fill
            Me.txtEnglish.Font = New System.Drawing.Font("Microsoft YaHei", 10.5!)
            Me.txtEnglish.ForeColor = ink
            Me.txtEnglish.Location = New System.Drawing.Point(94, 67)
            Me.txtEnglish.Multiline = True
            Me.txtEnglish.Name = "txtEnglish"
            Me.txtEnglish.ReadOnly = True
            Me.txtEnglish.ScrollBars = ScrollBars.Vertical
            Me.txtEnglish.Size = New System.Drawing.Size(478, 62)
            Me.txtEnglish.TabIndex = 22
            Me.tblDetails.Controls.Add(Me.txtEnglish, 1, 1)
            '
            ' 词组搭配
            '
            Me.lblPhrasesTitle.Dock = DockStyle.Fill
            Me.lblPhrasesTitle.Font = New System.Drawing.Font("Microsoft YaHei", 9.0!, System.Drawing.FontStyle.Bold)
            Me.lblPhrasesTitle.ForeColor = gold
            Me.lblPhrasesTitle.Location = New System.Drawing.Point(3, 133)
            Me.lblPhrasesTitle.Name = "lblPhrasesTitle"
            Me.lblPhrasesTitle.Padding = New Padding(4, 0, 0, 0)
            Me.lblPhrasesTitle.Size = New System.Drawing.Size(88, 52)
            Me.lblPhrasesTitle.Text = "词组搭配"
            Me.lblPhrasesTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            Me.tblDetails.Controls.Add(Me.lblPhrasesTitle, 0, 2)
            Me.txtPhrases.BorderStyle = BorderStyle.FixedSingle
            Me.txtPhrases.Dock = DockStyle.Fill
            Me.txtPhrases.Font = New System.Drawing.Font("Microsoft YaHei", 10.5!)
            Me.txtPhrases.ForeColor = ink
            Me.txtPhrases.Location = New System.Drawing.Point(94, 130)
            Me.txtPhrases.Multiline = True
            Me.txtPhrases.Name = "txtPhrases"
            Me.txtPhrases.ReadOnly = True
            Me.txtPhrases.ScrollBars = ScrollBars.Vertical
            Me.txtPhrases.Size = New System.Drawing.Size(478, 58)
            Me.txtPhrases.TabIndex = 23
            Me.tblDetails.Controls.Add(Me.txtPhrases, 1, 2)
            '
            ' 真题例句
            '
            Me.lblExampleTitle.Dock = DockStyle.Fill
            Me.lblExampleTitle.Font = New System.Drawing.Font("Microsoft YaHei", 9.0!, System.Drawing.FontStyle.Bold)
            Me.lblExampleTitle.ForeColor = gold
            Me.lblExampleTitle.Location = New System.Drawing.Point(3, 188)
            Me.lblExampleTitle.Name = "lblExampleTitle"
            Me.lblExampleTitle.Padding = New Padding(4, 0, 0, 0)
            Me.lblExampleTitle.Size = New System.Drawing.Size(88, 62)
            Me.lblExampleTitle.Text = "真题例句"
            Me.lblExampleTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            Me.tblDetails.Controls.Add(Me.lblExampleTitle, 0, 3)
            Me.txtExample.BorderStyle = BorderStyle.FixedSingle
            Me.txtExample.Dock = DockStyle.Fill
            Me.txtExample.Font = New System.Drawing.Font("Microsoft YaHei", 10.5!)
            Me.txtExample.ForeColor = ink
            Me.txtExample.Location = New System.Drawing.Point(94, 185)
            Me.txtExample.Multiline = True
            Me.txtExample.Name = "txtExample"
            Me.txtExample.ReadOnly = True
            Me.txtExample.ScrollBars = ScrollBars.Vertical
            Me.txtExample.Size = New System.Drawing.Size(478, 65)
            Me.txtExample.TabIndex = 24
            Me.tblDetails.Controls.Add(Me.txtExample, 1, 3)
            '
            ' pnlCandidates —— 汉译英反查候选，覆盖在详情区上方
            '
            Me.pnlCandidates.BackColor = System.Drawing.Color.White
            Me.pnlCandidates.Location = New System.Drawing.Point(26, 78)
            Me.pnlCandidates.Name = "pnlCandidates"
            Me.pnlCandidates.Size = New System.Drawing.Size(612, 260)
            Me.pnlCandidates.TabIndex = 25
            Me.pnlCandidates.Visible = False
            Me.pnlCandidates.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or
                                      AnchorStyles.Left Or AnchorStyles.Right
            '
            ' lblPhonetic
            '
            Me.lblPhonetic.AutoSize = True
            Me.lblPhonetic.Font = New System.Drawing.Font("Microsoft YaHei", 13.0!)
            Me.lblPhonetic.ForeColor = System.Drawing.Color.FromArgb(110, 120, 135)
            Me.lblPhonetic.Location = New System.Drawing.Point(232, 30)
            Me.lblPhonetic.Name = "lblPhonetic"
            Me.lblPhonetic.Size = New System.Drawing.Size(120, 22)
            Me.lblPhonetic.TabIndex = 6
            Me.lblPhonetic.Text = ""
            '
            ' btnAddWord
            '
            Me.btnAddWord.BackColor = gold
            Me.btnAddWord.FlatAppearance.BorderSize = 0
            Me.btnAddWord.FlatStyle = FlatStyle.Flat
            Me.btnAddWord.Font = New System.Drawing.Font("Microsoft YaHei", 10.0!, System.Drawing.FontStyle.Bold)
            Me.btnAddWord.ForeColor = System.Drawing.Color.FromArgb(30, 30, 30)
            Me.btnAddWord.Location = New System.Drawing.Point(28, 490)
            Me.btnAddWord.Name = "btnAddWord"
            Me.btnAddWord.Size = New System.Drawing.Size(170, 40)
            Me.btnAddWord.TabIndex = 2
            Me.btnAddWord.Text = "＋ 录入为新词"
            Me.btnAddWord.UseVisualStyleBackColor = False
            '
            ' pnlDict
            '
            Me.pnlDict.BackColor = canvas
            Me.pnlDict.Controls.Add(Me.lblDictHint)
            Me.pnlDict.Controls.Add(Me.lblDictCount)
            Me.pnlDict.Controls.Add(Me.dgvDict)
            Me.pnlDict.Controls.Add(Me.txtFilter)
            Me.pnlDict.Controls.Add(Me.lblFilterLabel)
            Me.pnlDict.Controls.Add(Me.lblDictScope)
            Me.pnlDict.Dock = DockStyle.Fill
            Me.pnlDict.Location = New System.Drawing.Point(0, 72)
            Me.pnlDict.Name = "pnlDict"
            Me.pnlDict.Size = New System.Drawing.Size(720, 528)
            Me.pnlDict.Visible = False
            '
            ' lblDictScope —— 只有一个词库视图：公共词条 + 个人词条
            '
            Me.lblDictScope.AutoSize = True
            Me.lblDictScope.Font = New System.Drawing.Font("Microsoft YaHei", 11.0!, System.Drawing.FontStyle.Bold)
            Me.lblDictScope.ForeColor = navInk
            Me.lblDictScope.Location = New System.Drawing.Point(28, 27)
            Me.lblDictScope.Name = "lblDictScope"
            Me.lblDictScope.Size = New System.Drawing.Size(180, 22)
            Me.lblDictScope.TabIndex = 0
            Me.lblDictScope.Text = "全部词库（公共 + 我的）"
            '
            ' lblFilterLabel
            '
            Me.lblFilterLabel.AutoSize = True
            Me.lblFilterLabel.Font = New System.Drawing.Font("Microsoft YaHei", 9.0!)
            Me.lblFilterLabel.ForeColor = muted
            Me.lblFilterLabel.Location = New System.Drawing.Point(320, 31)
            Me.lblFilterLabel.Name = "lblFilterLabel"
            Me.lblFilterLabel.Size = New System.Drawing.Size(48, 17)
            Me.lblFilterLabel.TabIndex = 2
            Me.lblFilterLabel.Text = "筛选："
            '
            ' txtFilter
            '
            Me.txtFilter.BorderStyle = BorderStyle.FixedSingle
            Me.txtFilter.Font = New System.Drawing.Font("Microsoft YaHei", 10.0!)
            Me.txtFilter.Location = New System.Drawing.Point(372, 25)
            Me.txtFilter.Name = "txtFilter"
            Me.txtFilter.Size = New System.Drawing.Size(316, 27)
            Me.txtFilter.TabIndex = 3
            '
            ' dgvDict
            '
            Me.dgvDict.AllowUserToAddRows = False
            Me.dgvDict.AllowUserToDeleteRows = False
            Me.dgvDict.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            Me.dgvDict.BackgroundColor = System.Drawing.Color.White
            Me.dgvDict.BorderStyle = BorderStyle.None
            Me.dgvDict.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize
            Me.dgvDict.Location = New System.Drawing.Point(28, 72)
            Me.dgvDict.Name = "dgvDict"
            Me.dgvDict.ReadOnly = True
            Me.dgvDict.RowHeadersVisible = False
            Me.dgvDict.SelectionMode = DataGridViewSelectionMode.FullRowSelect
            Me.dgvDict.Size = New System.Drawing.Size(660, 390)
            Me.dgvDict.TabIndex = 4
            '
            ' lblDictCount
            '
            Me.lblDictCount.AutoSize = True
            Me.lblDictCount.Font = New System.Drawing.Font("Microsoft YaHei", 9.0!)
            Me.lblDictCount.ForeColor = muted
            Me.lblDictCount.Location = New System.Drawing.Point(28, 470)
            Me.lblDictCount.Name = "lblDictCount"
            Me.lblDictCount.Size = New System.Drawing.Size(120, 17)
            Me.lblDictCount.TabIndex = 5
            Me.lblDictCount.Text = "共 0 条"
            '
            ' lblDictHint
            '
            Me.lblDictHint.AutoSize = True
            Me.lblDictHint.ForeColor = muted
            Me.lblDictHint.Location = New System.Drawing.Point(160, 470)
            Me.lblDictHint.Name = "lblDictHint"
            Me.lblDictHint.Size = New System.Drawing.Size(520, 17)
            Me.lblDictHint.TabIndex = 6
            Me.lblDictHint.Text = "双击词条可直接带到查词页；个人词库仅你可见"
            '
            ' pnlLog
            '
            Me.pnlLog.BackColor = canvas
            Me.pnlLog.Controls.Add(Me.lblLogHint)
            Me.pnlLog.Controls.Add(Me.btnRefreshLog)
            Me.pnlLog.Controls.Add(Me.dgvLogs)
            Me.pnlLog.Dock = DockStyle.Fill
            Me.pnlLog.Location = New System.Drawing.Point(0, 72)
            Me.pnlLog.Name = "pnlLog"
            Me.pnlLog.Size = New System.Drawing.Size(720, 528)
            Me.pnlLog.Visible = False
            '
            ' btnRefreshLog
            '
            Me.btnRefreshLog.BackColor = System.Drawing.Color.FromArgb(31, 58, 95)
            Me.btnRefreshLog.FlatAppearance.BorderSize = 0
            Me.btnRefreshLog.FlatStyle = FlatStyle.Flat
            Me.btnRefreshLog.Font = New System.Drawing.Font("Microsoft YaHei", 10.0!)
            Me.btnRefreshLog.ForeColor = System.Drawing.Color.White
            Me.btnRefreshLog.Location = New System.Drawing.Point(28, 20)
            Me.btnRefreshLog.Name = "btnRefreshLog"
            Me.btnRefreshLog.Size = New System.Drawing.Size(120, 38)
            Me.btnRefreshLog.TabIndex = 0
            Me.btnRefreshLog.Text = "刷新日志"
            Me.btnRefreshLog.UseVisualStyleBackColor = False
            '
            ' lblLogHint
            '
            Me.lblLogHint.AutoSize = True
            Me.lblLogHint.ForeColor = muted
            Me.lblLogHint.Location = New System.Drawing.Point(164, 30)
            Me.lblLogHint.Name = "lblLogHint"
            Me.lblLogHint.Size = New System.Drawing.Size(520, 17)
            Me.lblLogHint.TabIndex = 1
            Me.lblLogHint.Text = "按查询次数降序排列，快速定位高频薄弱词汇"
            '
            ' dgvLogs
            '
            Me.dgvLogs.AllowUserToAddRows = False
            Me.dgvLogs.AllowUserToDeleteRows = False
            Me.dgvLogs.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            Me.dgvLogs.BackgroundColor = System.Drawing.Color.White
            Me.dgvLogs.BorderStyle = BorderStyle.None
            Me.dgvLogs.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize
            Me.dgvLogs.Location = New System.Drawing.Point(28, 72)
            Me.dgvLogs.Name = "dgvLogs"
            Me.dgvLogs.ReadOnly = True
            Me.dgvLogs.RowHeadersVisible = False
            Me.dgvLogs.SelectionMode = DataGridViewSelectionMode.FullRowSelect
            Me.dgvLogs.Size = New System.Drawing.Size(660, 420)
            Me.dgvLogs.TabIndex = 2
            '
            ' pnlAbout
            '
            Me.pnlAbout.BackColor = canvas
            Me.pnlAbout.Controls.Add(Me.lblAboutBody)
            Me.pnlAbout.Controls.Add(Me.lblAboutTitle)
            Me.pnlAbout.Dock = DockStyle.Fill
            Me.pnlAbout.Location = New System.Drawing.Point(0, 72)
            Me.pnlAbout.Name = "pnlAbout"
            Me.pnlAbout.Size = New System.Drawing.Size(720, 528)
            Me.pnlAbout.Visible = False
            '
            ' lblAboutTitle
            '
            Me.lblAboutTitle.AutoSize = True
            Me.lblAboutTitle.Font = New System.Drawing.Font("Microsoft YaHei", 20.0!, System.Drawing.FontStyle.Bold)
            Me.lblAboutTitle.ForeColor = System.Drawing.Color.FromArgb(31, 58, 95)
            Me.lblAboutTitle.Location = New System.Drawing.Point(32, 30)
            Me.lblAboutTitle.Name = "lblAboutTitle"
            Me.lblAboutTitle.Size = New System.Drawing.Size(300, 38)
            Me.lblAboutTitle.Text = "词 · 典"
            '
            ' lblAboutBody
            '
            Me.lblAboutBody.Font = New System.Drawing.Font("Microsoft YaHei", 11.0!)
            Me.lblAboutBody.ForeColor = ink
            Me.lblAboutBody.Location = New System.Drawing.Point(32, 90)
            Me.lblAboutBody.Name = "lblAboutBody"
            Me.lblAboutBody.Size = New System.Drawing.Size(620, 360)
            Me.lblAboutBody.TabIndex = 0
            Me.lblAboutBody.Text = "轻量级桌面个人词典" & Environment.NewLine & Environment.NewLine &
                "架构：C/S 客户端-服务端" & Environment.NewLine &
                "技术：VB.NET / .NET Framework 4.8" & Environment.NewLine &
                "通信：TCP 短连接，制表符分隔文本" & Environment.NewLine &
                "存储：纯文本文件，无数据库依赖" & Environment.NewLine & Environment.NewLine &
                "公共词库对所有用户只读，个人词库按用户隔离。" & Environment.NewLine &
                "每一次查询都会记录次数与日期，帮助你找到薄弱词汇。" & Environment.NewLine &
                Environment.NewLine &
                "社区共建：查不到的词可一键投稿到 GitHub Issue，" & Environment.NewLine &
                "维护者核对后合并进公共词库；点下方按钮可拉取最新版本。"
            '
            ' frmMain
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 17.0!)
            Me.AutoScaleMode = AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(900, 600)
            Me.Controls.Add(Me.pnlContent)
            Me.Controls.Add(Me.pnlNav)
            Me.MinimumSize = New System.Drawing.Size(900, 600)
            Me.Name = "frmMain"
            Me.StartPosition = FormStartPosition.CenterScreen
            Me.Text = "LikWord · 上岸词典"
            Me.pnlNav.ResumeLayout(False)
            Me.pnlNav.PerformLayout()
            Me.pnlBrand.ResumeLayout(False)
            Me.pnlBrand.PerformLayout()
            Me.pnlNavFoot.ResumeLayout(False)
            Me.pnlNavFoot.PerformLayout()
            Me.pnlContent.ResumeLayout(False)
            Me.pnlHeader.ResumeLayout(False)
            Me.pnlHeader.PerformLayout()
            Me.pnlQuery.ResumeLayout(False)
            Me.pnlQuery.PerformLayout()
            Me.pnlSearchCard.ResumeLayout(False)
            Me.pnlSearchCard.PerformLayout()
            Me.pnlResultCard.ResumeLayout(False)
            Me.pnlResultCard.PerformLayout()
            Me.tblDetails.ResumeLayout(False)
            Me.pnlCandidates.ResumeLayout(False)
            Me.pnlDict.ResumeLayout(False)
            Me.pnlDict.PerformLayout()
            Me.pnlLog.ResumeLayout(False)
            Me.pnlLog.PerformLayout()
            Me.pnlAbout.ResumeLayout(False)
            Me.pnlAbout.PerformLayout()
            CType(Me.dgvDict, System.ComponentModel.ISupportInitialize).EndInit()
            CType(Me.dgvLogs, System.ComponentModel.ISupportInitialize).EndInit()
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents pnlNav As Panel
        Friend WithEvents pnlBrand As Panel
        Friend WithEvents lblBrand As Label
        Friend WithEvents lblBrandSub As Label
        Friend WithEvents navQuery As Button
        Friend WithEvents navDict As Button
        Friend WithEvents navLog As Button
        Friend WithEvents navAbout As Button
        Friend WithEvents pnlNavFoot As Panel
        Friend WithEvents lblNavUser As Label
        Friend WithEvents lblNavTip As Label
        Friend WithEvents pnlContent As Panel
        Friend WithEvents pnlHeader As Panel
        Friend WithEvents lblTitle As Label
        Friend WithEvents lblSubtitle As Label
        Friend WithEvents pnlQuery As Panel
        Friend WithEvents pnlSearchCard As Panel
        Friend WithEvents txtWord As TextBox
        Friend WithEvents btnQuery As Button
        Friend WithEvents pnlResultCard As Panel
        Friend WithEvents lblWordBig As Label
        Friend WithEvents lblSourceBadge As Label
        Friend WithEvents lblPhonetic As Label
        Friend WithEvents tblDetails As TableLayoutPanel
        Friend WithEvents lblChineseTitle As Label
        Friend WithEvents txtChinese As TextBox
        Friend WithEvents lblEnglishTitle As Label
        Friend WithEvents txtEnglish As TextBox
        Friend WithEvents lblPhrasesTitle As Label
        Friend WithEvents txtPhrases As TextBox
        Friend WithEvents lblExampleTitle As Label
        Friend WithEvents txtExample As TextBox
        Friend WithEvents pnlCandidates As Panel
        Friend WithEvents btnAddWord As Button
        Friend WithEvents lblSearchHint As Label
        Friend WithEvents pnlDict As Panel
        Friend WithEvents lblDictScope As Label
        Friend WithEvents txtFilter As TextBox
        Friend WithEvents lblFilterLabel As Label
        Friend WithEvents dgvDict As DataGridView
        Friend WithEvents lblDictCount As Label
        Friend WithEvents lblDictHint As Label
        Friend WithEvents pnlLog As Panel
        Friend WithEvents btnRefreshLog As Button
        Friend WithEvents lblLogHint As Label
        Friend WithEvents dgvLogs As DataGridView
        Friend WithEvents pnlAbout As Panel
        Friend WithEvents lblAboutTitle As Label
        Friend WithEvents lblAboutBody As Label

    End Class

End Namespace
