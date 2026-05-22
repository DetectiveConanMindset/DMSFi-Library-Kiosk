Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Imaging
Imports System.Windows.Forms
Imports System.IO
Imports System.Text.RegularExpressions
Imports System.Net
Imports System.Net.Sockets
Imports System.Net.NetworkInformation
Imports System.Linq
Imports System.Net.Http
Imports System.Collections.Generic
Imports System.Configuration
Imports System.Threading.Tasks

Public Class LoginForm
    Inherits Form
    Private pnlBackground As Panel
    Private pnlLogin As Panel
    Private pnlAccent As Panel
    Private pnlLeft As Panel
    Private pnlFormArea As Panel

    Private picLogo As PictureBox
    Private watermarkLogo As Image
    Private backgroundImageFile As Image

    Private lblPortal As Label
    Private lblWelcome As Label
    Private lblSubtitle As Label
    Private lblInfoTitle As Label
    Private lblInfoText As Label
    Private lblFooter As Label
    Private lblIdleTimer As Label

    Private txtStudentID As TextBox
    Private btnLogin As Button

    Private lblYearLevel As Label
    Private cboYearLevel As ComboBox
    Private lblYearUpdateHint As Label

    Private ReadOnly clrSidebar As Color = Color.FromArgb(242, 238, 230)
    Private ReadOnly clrSidebarBorder As Color = Color.FromArgb(190, 190, 190)
    Private ReadOnly clrPageBg As Color = Color.FromArgb(239, 235, 225)
    Private ReadOnly clrCardOverlay As Color = Color.FromArgb(215, 255, 255, 255)
    Private ReadOnly clrLeftOverlay As Color = Color.FromArgb(230, 247, 243, 236)
    Private ReadOnly clrFormOverlay As Color = Color.FromArgb(220, 255, 255, 255)
    Private ReadOnly clrHeaderBlue As Color = Color.FromArgb(30, 47, 140)
    Private ReadOnly clrAccentBlue As Color = Color.FromArgb(17, 30, 120)
    Private ReadOnly clrText As Color = Color.FromArgb(45, 45, 45)
    Private ReadOnly clrMuted As Color = Color.FromArgb(100, 95, 85)
    Private ReadOnly clrBorder As Color = Color.FromArgb(215, 255, 255, 255)
    Private ReadOnly clrInputBg As Color = Color.FromArgb(248, 248, 248)

    Private isLoggingIn As Boolean = False
    Private isYearUpdateMode As Boolean = False
    Private pendingEmail As String = ""
    Private isYearLevelDropdownOpen As Boolean = False
    Private isSessionActive As Boolean = False

    Private focusTimer As New System.Windows.Forms.Timer()
    Private idleShutdownTimer As New System.Windows.Forms.Timer()
    Private idleSeconds As Integer = 0
    Private lastMousePosition As Point = Point.Empty
    Private Const idleShutdownLimitSeconds As Integer = 300
    Private Const PlaceholderEmail As String = "School Email Address"
    Private lastFocusRestore As DateTime = DateTime.MinValue

    ' REMOTE ADMIN FORCE LOGOUT
    Private remoteLogoutTimer As New System.Windows.Forms.Timer()
    Private currentOverlay As SessionTimerOverlay = Nothing
    Private currentLoggedEmail As String = ""
    Private isRemoteLogoutProcessing As Boolean = False

    ' REMOTE ADMIN MESSAGE
    Private adminMessageTimer As New System.Windows.Forms.Timer()
    Private isAdminMessageProcessing As Boolean = False

    ' HEARTBEAT / AUTO OFFLINE DETECTION
    Private heartbeatTimer As New System.Windows.Forms.Timer()
    Private isHeartbeatProcessing As Boolean = False

    Public Sub New()
        Me.Text = "DMSF LRC and Virtual Library"
        Me.WindowState = FormWindowState.Maximized
        Me.FormBorderStyle = FormBorderStyle.None
        Me.TopMost = True
        Me.StartPosition = FormStartPosition.CenterScreen
        Me.BackColor = clrPageBg
        Me.KeyPreview = True
        Me.DoubleBuffered = True

        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer, True)
        UpdateStyles()

        BuildUI()
    End Sub

    Private Sub BuildUI()
        pnlBackground = New Panel With {
                .Dock = DockStyle.Fill,
                .BackColor = clrPageBg
            }
        AddHandler pnlBackground.Paint, AddressOf pnlBackground_Paint
        Me.Controls.Add(pnlBackground)

        pnlLogin = New Panel With {
                .Size = New Size(980, 560),
                .BackColor = Color.White
            }
        AddHandler pnlLogin.Paint, AddressOf pnlLogin_Paint
        pnlBackground.Controls.Add(pnlLogin)

        pnlAccent = New Panel With {
                .Dock = DockStyle.Top,
                .Height = 6,
                .BackColor = clrHeaderBlue
            }
        pnlLogin.Controls.Add(pnlAccent)

        pnlLeft = New Panel With {
                .Size = New Size(340, 554),
                .Location = New Point(0, 6),
                .BackColor = clrLeftOverlay
            }
        pnlLogin.Controls.Add(pnlLeft)

        Dim leftLine As New Panel With {
                .Dock = DockStyle.Right,
                .Width = 2,
                .BackColor = clrSidebarBorder
            }
        pnlLeft.Controls.Add(leftLine)

        picLogo = New PictureBox With {
                .Size = New Size(140, 140),
                .Location = New Point(98, 38),
                .BackColor = Color.Transparent,
                .SizeMode = PictureBoxSizeMode.Zoom
            }
        pnlLeft.Controls.Add(picLogo)

        LoadLogo()
        LoadBackgroundImage()

        lblPortal = New Label With {
                .Text = "DMSF LRC and Virtual Library",
                .Font = New Font("Segoe UI", 14, FontStyle.Bold),
                .ForeColor = clrText,
                .AutoSize = False,
                .Size = New Size(280, 56),
                .Location = New Point(30, 188),
                .TextAlign = ContentAlignment.MiddleCenter,
                .BackColor = Color.Transparent
            }
        pnlLeft.Controls.Add(lblPortal)

        lblInfoTitle = New Label With {
                .Text = "Student Login Portal",
                .Font = New Font("Segoe UI", 15, FontStyle.Bold),
                .ForeColor = clrHeaderBlue,
                .AutoSize = False,
                .Size = New Size(260, 34),
                .Location = New Point(40, 272),
                .TextAlign = ContentAlignment.MiddleCenter,
                .BackColor = Color.Transparent
            }
        pnlLeft.Controls.Add(lblInfoTitle)

        lblInfoText = New Label With {
                .Text = "Enter your registered school email address to access the library or laboratory workstation securely.",
                .Font = New Font("Segoe UI", 10.2F, FontStyle.Regular),
                .ForeColor = clrMuted,
                .AutoSize = False,
                .Size = New Size(250, 92),
                .Location = New Point(45, 315),
                .TextAlign = ContentAlignment.TopCenter,
                .BackColor = Color.Transparent
            }
        pnlLeft.Controls.Add(lblInfoText)

        Dim leftBottomBar As New Panel With {
                .Size = New Size(250, 4),
                .Location = New Point(45, 430),
                .BackColor = clrHeaderBlue
            }
        pnlLeft.Controls.Add(leftBottomBar)

        pnlFormArea = New Panel With {
                .Size = New Size(638, 554),
                .Location = New Point(340, 6),
                .BackColor = clrFormOverlay
            }
        pnlLogin.Controls.Add(pnlFormArea)

        lblWelcome = New Label With {
                .Text = "Welcome Back",
                .Font = New Font("Segoe UI", 25, FontStyle.Bold),
                .ForeColor = clrText,
                .AutoSize = False,
                .Size = New Size(420, 48),
                .Location = New Point(70, 78),
                .TextAlign = ContentAlignment.MiddleLeft,
                .BackColor = Color.Transparent
            }
        pnlFormArea.Controls.Add(lblWelcome)

        lblSubtitle = New Label With {
                .Text = "Enter your email to continue using this computer.",
                .Font = New Font("Segoe UI", 11, FontStyle.Regular),
                .ForeColor = clrMuted,
                .AutoSize = False,
                .Size = New Size(470, 28),
                .Location = New Point(72, 128),
                .TextAlign = ContentAlignment.MiddleLeft,
                .BackColor = Color.Transparent
            }
        pnlFormArea.Controls.Add(lblSubtitle)

        Dim lblEmail As New Label With {
                .Text = "School Email Address",
                .Font = New Font("Segoe UI", 10, FontStyle.Bold),
                .ForeColor = clrText,
                .AutoSize = True,
                .Location = New Point(74, 210),
                .BackColor = Color.Transparent
            }
        pnlFormArea.Controls.Add(lblEmail)

        txtStudentID = New TextBox With {
                .Size = New Size(470, 42),
                .Location = New Point(78, 234),
                .Font = New Font("Segoe UI", 11),
                .Text = PlaceholderEmail,
                .ForeColor = Color.Gray,
                .BorderStyle = BorderStyle.FixedSingle,
                .BackColor = clrInputBg
            }
        AddHandler txtStudentID.Enter, AddressOf txtStudentID_Enter
        AddHandler txtStudentID.Leave, AddressOf txtStudentID_Leave
        AddHandler txtStudentID.KeyDown, AddressOf txtStudentID_KeyDown
        AddHandler txtStudentID.TextChanged, AddressOf AnyActivity
        pnlFormArea.Controls.Add(txtStudentID)

        lblYearLevel = New Label With {
                .Text = "Year Level",
                .Font = New Font("Segoe UI", 10, FontStyle.Bold),
                .ForeColor = clrText,
                .AutoSize = True,
                .Location = New Point(74, 290),
                .BackColor = Color.Transparent,
                .Visible = False
            }
        pnlFormArea.Controls.Add(lblYearLevel)

        cboYearLevel = New ComboBox With {
                .Size = New Size(470, 42),
                .Location = New Point(78, 314),
                .Font = New Font("Segoe UI", 11),
                .DropDownStyle = ComboBoxStyle.DropDownList,
                .BackColor = clrInputBg,
                .Visible = False
            }

        cboYearLevel.Items.AddRange(New Object() {
                "1st Year",
                "2nd Year",
                "3rd Year",
                "4th Year",
                "5th Year",
                "6th Year"
            })

        AddHandler cboYearLevel.SelectedIndexChanged, AddressOf AnyActivity
        AddHandler cboYearLevel.DropDown, AddressOf cboYearLevel_DropDown
        AddHandler cboYearLevel.DropDownClosed, AddressOf cboYearLevel_DropDownClosed
        AddHandler cboYearLevel.MouseDown, AddressOf cboYearLevel_MouseDown
        AddHandler cboYearLevel.Click, AddressOf cboYearLevel_Click
        pnlFormArea.Controls.Add(cboYearLevel)

        lblYearUpdateHint = New Label With {
                .Text = "Your account requires a year level update before you can continue.",
                .Font = New Font("Segoe UI", 9.5F, FontStyle.Regular),
                .ForeColor = Color.FromArgb(160, 95, 25),
                .AutoSize = False,
                .Size = New Size(470, 38),
                .Location = New Point(80, 364),
                .TextAlign = ContentAlignment.MiddleLeft,
                .BackColor = Color.Transparent,
                .Visible = False
            }
        pnlFormArea.Controls.Add(lblYearUpdateHint)

        btnLogin = New Button With {
                .Text = "LOGIN",
                .Size = New Size(470, 46),
                .Location = New Point(78, 410),
                .Font = New Font("Segoe UI", 10.5F, FontStyle.Bold),
                .BackColor = clrHeaderBlue,
                .ForeColor = Color.White,
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand
            }
        btnLogin.FlatAppearance.BorderSize = 0
        AddHandler btnLogin.Click, AddressOf btnLogin_Click
        pnlFormArea.Controls.Add(btnLogin)

        Dim lblHint As New Label With {
                .Text = "Students may log in using their registered school email address.",
                .Font = New Font("Segoe UI", 9.2F, FontStyle.Regular),
                .ForeColor = clrMuted,
                .AutoSize = False,
                .Size = New Size(470, 38),
                .Location = New Point(80, 470),
                .TextAlign = ContentAlignment.MiddleLeft,
                .BackColor = Color.Transparent
            }
        pnlFormArea.Controls.Add(lblHint)

        lblFooter = New Label With {
                .Text = "Property of DMSF - Unauthorized use is prohibited.",
                .AutoSize = False,
                .Height = 30,
                .TextAlign = ContentAlignment.MiddleCenter,
                .ForeColor = Color.White,
                .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold),
                .BackColor = Color.Transparent
            }
        pnlBackground.Controls.Add(lblFooter)

        lblIdleTimer = Nothing

        AddHandler Me.Load, AddressOf LoginForm_Load
        AddHandler Me.Resize, AddressOf LoginForm_Resize
        AddHandler btnLogin.MouseEnter, AddressOf btnLogin_MouseEnter
        AddHandler btnLogin.MouseLeave, AddressOf btnLogin_MouseLeave
        AddHandler Me.MouseMove, AddressOf AnyActivity
        AddHandler pnlBackground.MouseMove, AddressOf AnyActivity
        AddHandler pnlLogin.MouseMove, AddressOf AnyActivity
        AddHandler pnlLeft.MouseMove, AddressOf AnyActivity
        AddHandler pnlFormArea.MouseMove, AddressOf AnyActivity
    End Sub

    Private Sub StopRemoteLogoutChecker()
        If remoteLogoutTimer IsNot Nothing Then
            remoteLogoutTimer.Stop()
        End If
    End Sub

    Private Function GetBaseUrl() As String
        Dim baseUrl As String = ConfigurationManager.AppSettings("BASE_URL")

        If String.IsNullOrWhiteSpace(baseUrl) Then
            baseUrl = "http://192.168.1.66/dmsf_lrc"
        End If

        Return baseUrl.TrimEnd("/"c)
    End Function

    Private Sub StartAdminMessageChecker()
        adminMessageTimer.Interval = 5000
        RemoveHandler adminMessageTimer.Tick, AddressOf AdminMessageTimer_Tick
        AddHandler adminMessageTimer.Tick, AddressOf AdminMessageTimer_Tick
        adminMessageTimer.Start()
    End Sub

    Private Sub StopAdminMessageChecker()
        If adminMessageTimer IsNot Nothing Then
            adminMessageTimer.Stop()
        End If
    End Sub

    Private Async Sub AdminMessageTimer_Tick(sender As Object, e As EventArgs)
        If Not isSessionActive Then Return
        If isAdminMessageProcessing Then Return

        Try
            isAdminMessageProcessing = True
            adminMessageTimer.Stop()

            Using client As New HttpClient()
                client.Timeout = TimeSpan.FromSeconds(10)

                Dim formValues As New List(Of KeyValuePair(Of String, String)) From {
                    New KeyValuePair(Of String, String)("pc_name", GetMachineName()),
                    New KeyValuePair(Of String, String)("pc_number", GetCurrentPCNumber()),
                    New KeyValuePair(Of String, String)("mac_address", GetMacAddress())
                }

                Dim response As HttpResponseMessage = Await client.PostAsync(
                    GetBaseUrl() & "/check_admin_message.php",
                    New FormUrlEncodedContent(formValues)
                )

                Dim responseText As String = Await response.Content.ReadAsStringAsync()

                If response.IsSuccessStatusCode AndAlso
                   Regex.IsMatch(responseText, """has_message""\s*:\s*true", RegexOptions.IgnoreCase Or RegexOptions.Singleline) Then

                    Dim adminMsg As String = ExtractJsonValue(responseText, "admin_message", "")

                    Await ResetAdminMessageAsync()

                    If Not String.IsNullOrWhiteSpace(adminMsg) Then
                        ShowForcedAdminMessage(adminMsg)
                    End If
                End If
            End Using

        Catch
        Finally
            isAdminMessageProcessing = False

            If isSessionActive AndAlso adminMessageTimer IsNot Nothing Then
                adminMessageTimer.Start()
            End If
        End Try
    End Sub

    Private Sub ShowForcedAdminMessage(adminMsg As String)
        If String.IsNullOrWhiteSpace(adminMsg) Then Return

        Try
            If Me.InvokeRequired Then
                Me.Invoke(New Action(Sub() ShowForcedAdminMessage(adminMsg)))
                Return
            End If

            Using alertForm As New Form()
                alertForm.Text = "Message from Admin"
                alertForm.FormBorderStyle = FormBorderStyle.None
                alertForm.StartPosition = FormStartPosition.Manual
                alertForm.WindowState = FormWindowState.Maximized
                alertForm.TopMost = True
                alertForm.ShowInTaskbar = False
                alertForm.BackColor = Color.FromArgb(20, 20, 20)
                alertForm.Opacity = 0.97
                alertForm.KeyPreview = True
                alertForm.ControlBox = False
                alertForm.MinimizeBox = False
                alertForm.MaximizeBox = False

                Dim card As New Panel With {
                    .Size = New Size(720, 390),
                    .BackColor = Color.White
                }

                Dim header As New Panel With {
                    .Dock = DockStyle.Top,
                    .Height = 72,
                    .BackColor = clrHeaderBlue
                }

                Dim lblTitle As New Label With {
                    .Text = "MESSAGE FROM ADMIN",
                    .Font = New Font("Segoe UI", 18, FontStyle.Bold),
                    .ForeColor = Color.White,
                    .Dock = DockStyle.Fill,
                    .TextAlign = ContentAlignment.MiddleCenter
                }
                header.Controls.Add(lblTitle)

                Dim lblInstruction As New Label With {
                    .Text = "Please read the message below before continuing.",
                    .Font = New Font("Segoe UI", 10.5F, FontStyle.Regular),
                    .ForeColor = Color.FromArgb(90, 90, 90),
                    .AutoSize = False,
                    .Location = New Point(36, 92),
                    .Size = New Size(648, 28),
                    .TextAlign = ContentAlignment.MiddleCenter
                }

                Dim txtMessage As New TextBox With {
                    .Multiline = True,
                    .ReadOnly = True,
                    .BorderStyle = BorderStyle.FixedSingle,
                    .BackColor = Color.FromArgb(250, 250, 250),
                    .ForeColor = Color.FromArgb(35, 35, 35),
                    .Font = New Font("Segoe UI", 13, FontStyle.Regular),
                    .Text = adminMsg,
                    .Location = New Point(36, 130),
                    .Size = New Size(648, 150),
                    .ScrollBars = ScrollBars.Vertical,
                    .TabStop = False
                }

                Dim btnOk As New Button With {
                    .Text = "Ok",
                    .Size = New Size(180, 48),
                    .Font = New Font("Segoe UI", 10.5F, FontStyle.Bold),
                    .BackColor = clrHeaderBlue,
                    .ForeColor = Color.White,
                    .FlatStyle = FlatStyle.Flat,
                    .Cursor = Cursors.Hand
                }
                btnOk.FlatAppearance.BorderSize = 0
                btnOk.Location = New Point((card.Width - btnOk.Width) \ 2, 312)

                AddHandler btnOk.Click,
                    Sub()
                        alertForm.DialogResult = DialogResult.OK
                        alertForm.Close()
                    End Sub

                AddHandler alertForm.KeyDown,
                    Sub(sender As Object, e As KeyEventArgs)
                        If e.KeyCode = Keys.Enter OrElse e.KeyCode = Keys.Space Then
                            e.SuppressKeyPress = True
                            alertForm.DialogResult = DialogResult.OK
                            alertForm.Close()
                        End If

                        If e.KeyCode = Keys.Escape OrElse (e.Alt AndAlso e.KeyCode = Keys.F4) Then
                            e.Handled = True
                            e.SuppressKeyPress = True
                        End If
                    End Sub

                card.Controls.Add(header)
                card.Controls.Add(lblInstruction)
                card.Controls.Add(txtMessage)
                card.Controls.Add(btnOk)
                alertForm.Controls.Add(card)

                AddHandler alertForm.Shown,
                    Sub()
                        card.Left = (alertForm.ClientSize.Width - card.Width) \ 2
                        card.Top = (alertForm.ClientSize.Height - card.Height) \ 2
                        alertForm.Activate()
                        alertForm.BringToFront()
                        btnOk.Focus()

                        Try
                            System.Media.SystemSounds.Exclamation.Play()
                        Catch
                        End Try
                    End Sub

                AddHandler alertForm.Resize,
                    Sub()
                        card.Left = (alertForm.ClientSize.Width - card.Width) \ 2
                        card.Top = (alertForm.ClientSize.Height - card.Height) \ 2
                    End Sub

                alertForm.ShowDialog()
            End Using

        Catch
            Try
                MessageBox.Show(adminMsg, "Message from Admin", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch
            End Try
        End Try
    End Sub

    Private Async Function ResetAdminMessageAsync() As Task
        Try
            Using client As New HttpClient()
                client.Timeout = TimeSpan.FromSeconds(10)

                Dim formValues As New List(Of KeyValuePair(Of String, String)) From {
                        New KeyValuePair(Of String, String)("pc_name", GetMachineName()),
                        New KeyValuePair(Of String, String)("pc_number", GetCurrentPCNumber()),
                        New KeyValuePair(Of String, String)("mac_address", GetMacAddress())
                    }

                Await client.PostAsync(
                        GetBaseUrl() & "/reset_admin_message.php",
                        New FormUrlEncodedContent(formValues)
                    )
            End Using
        Catch
        End Try
    End Function


    Private Sub StartHeartbeatChecker()
        heartbeatTimer.Interval = 10000 ' 10 seconds
        RemoveHandler heartbeatTimer.Tick, AddressOf HeartbeatTimer_Tick
        AddHandler heartbeatTimer.Tick, AddressOf HeartbeatTimer_Tick
        heartbeatTimer.Start()
    End Sub

    Private Sub StopHeartbeatChecker()
        If heartbeatTimer IsNot Nothing Then
            heartbeatTimer.Stop()
        End If
    End Sub

    Private Async Sub HeartbeatTimer_Tick(sender As Object, e As EventArgs)
        If Not isSessionActive Then Return
        If isHeartbeatProcessing Then Return

        Try
            isHeartbeatProcessing = True

            Using client As New HttpClient()
                client.Timeout = TimeSpan.FromSeconds(10)

                Dim formValues As New List(Of KeyValuePair(Of String, String)) From {
                        New KeyValuePair(Of String, String)("pc_name", GetMachineName()),
                        New KeyValuePair(Of String, String)("pc_number", GetCurrentPCNumber()),
                        New KeyValuePair(Of String, String)("mac_address", GetMacAddress()),
                        New KeyValuePair(Of String, String)("email", currentLoggedEmail)
                    }

                Dim response As HttpResponseMessage = Await client.PostAsync(
                        GetBaseUrl() & "/heartbeat.php",
                        New FormUrlEncodedContent(formValues)
                    )

                Await response.Content.ReadAsStringAsync()
            End Using

        Catch
            ' Silent heartbeat: no popup, no screen display.
        Finally
            isHeartbeatProcessing = False
        End Try
    End Sub

    Private Sub LoadLogo()
        Try
            Dim logoPath As String = Path.Combine(Application.StartupPath, "logodmsf.png")

            If File.Exists(logoPath) Then
                Dim originalImage As Image = Image.FromFile(logoPath)
                picLogo.Image = CType(originalImage.Clone(), Image)
                watermarkLogo = CType(originalImage.Clone(), Image)
                originalImage.Dispose()
            Else
                picLogo.Image = Nothing
                watermarkLogo = Nothing
            End If
        Catch
            picLogo.Image = Nothing
            watermarkLogo = Nothing
        End Try
    End Sub

    Private Sub LoadBackgroundImage()
        Try
            Dim basePath As String = Application.StartupPath
            Dim bgPath As String = System.IO.Path.Combine(basePath, "login_bg.jpg")

            If System.IO.File.Exists(bgPath) Then
                Dim originalImage As Image = Image.FromFile(bgPath)
                backgroundImageFile = CType(originalImage.Clone(), Image)
                originalImage.Dispose()
            Else
                MessageBox.Show("Background not found: " & bgPath)
                backgroundImageFile = Nothing
            End If
        Catch ex As Exception
            MessageBox.Show("Error loading background: " & ex.Message)
            backgroundImageFile = Nothing
        End Try
    End Sub

    Private Sub LoginForm_Load(sender As Object, e As EventArgs)
        Me.WindowState = FormWindowState.Maximized
        Me.FormBorderStyle = FormBorderStyle.None
        Me.TopMost = True

        CenterControls()

        txtStudentID.Text = ""
        txtStudentID.ForeColor = clrText
        txtStudentID.Focus()

        ' Slower focus checker. Avoids textbox/button blinking while user clicks or types.
        focusTimer.Interval = 1500
        RemoveHandler focusTimer.Tick, AddressOf ForceFocus
        AddHandler focusTimer.Tick, AddressOf ForceFocus
        focusTimer.Start()

        ' Idle sleep disabled
        If lblIdleTimer IsNot Nothing Then
            lblIdleTimer.Text = "Idle Sleep Disabled"
            lblIdleTimer.BackColor = Color.FromArgb(45, 45, 45)
        End If
    End Sub

    Private Sub LoginForm_Resize(sender As Object, e As EventArgs)
        CenterControls()
        pnlBackground.Invalidate()
        pnlLogin.Invalidate()
        ResetIdleTimer()
    End Sub

    Private Sub CenterControls()
        pnlLogin.Location = New Point(
                (Me.ClientSize.Width - pnlLogin.Width) \ 2,
                Math.Max(10, ((Me.ClientSize.Height - pnlLogin.Height) \ 2) - 15)
            )

        lblFooter.Width = Me.ClientSize.Width
        lblFooter.Location = New Point(0, Me.ClientSize.Height - 38)

        If lblIdleTimer IsNot Nothing Then
            lblIdleTimer.Location = New Point(
                    Me.ClientSize.Width - lblIdleTimer.Width - 24,
                    Me.ClientSize.Height - lblIdleTimer.Height - 54
                )
            lblIdleTimer.BringToFront()
        End If
    End Sub

    Private Sub DrawImageCover(g As Graphics, img As Image, targetRect As Rectangle)
        If img Is Nothing Then Exit Sub
        If targetRect.Width <= 0 OrElse targetRect.Height <= 0 Then Exit Sub

        Dim imageRatio As Double = CDbl(img.Width) / img.Height
        Dim rectRatio As Double = CDbl(targetRect.Width) / targetRect.Height

        Dim srcWidth As Integer
        Dim srcHeight As Integer
        Dim srcX As Integer
        Dim srcY As Integer

        If imageRatio > rectRatio Then
            srcHeight = img.Height
            srcWidth = CInt(img.Height * rectRatio)
            srcX = (img.Width - srcWidth) \ 2
            srcY = 0
        Else
            srcWidth = img.Width
            srcHeight = CInt(img.Width / rectRatio)
            srcX = 0
            srcY = (img.Height - srcHeight) \ 2
        End If

        g.DrawImage(img, targetRect, New Rectangle(srcX, srcY, srcWidth, srcHeight), GraphicsUnit.Pixel)
    End Sub

    Private Function CreateBackgroundCanvas() As Bitmap
        Dim bmp As New Bitmap(Math.Max(1, pnlBackground.ClientSize.Width), Math.Max(1, pnlBackground.ClientSize.Height))

        Using g As Graphics = Graphics.FromImage(bmp)
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.InterpolationMode = InterpolationMode.HighQualityBicubic
            g.PixelOffsetMode = PixelOffsetMode.HighQuality

            If backgroundImageFile IsNot Nothing Then
                DrawImageCover(g, backgroundImageFile, New Rectangle(0, 0, bmp.Width, bmp.Height))

                Using overlayBrush As New SolidBrush(Color.FromArgb(78, 0, 0, 0))
                    g.FillRectangle(overlayBrush, 0, 0, bmp.Width, bmp.Height)
                End Using
            Else
                Using br As New LinearGradientBrush(
                        New Rectangle(0, 0, bmp.Width, bmp.Height),
                        Color.FromArgb(243, 239, 229),
                        Color.FromArgb(232, 227, 214),
                        LinearGradientMode.Vertical
                    )
                    g.FillRectangle(br, 0, 0, bmp.Width, bmp.Height)
                End Using
            End If
        End Using

        Return bmp
    End Function

    Private Function FastBlur(source As Bitmap, blurAmount As Integer) As Bitmap
        If blurAmount < 1 Then
            Return CType(source.Clone(), Bitmap)
        End If

        Dim scale As Integer = Math.Max(2, blurAmount)
        Dim smallW As Integer = Math.Max(1, source.Width \ scale)
        Dim smallH As Integer = Math.Max(1, source.Height \ scale)

        Dim small As New Bitmap(smallW, smallH)
        Using g As Graphics = Graphics.FromImage(small)
            g.InterpolationMode = InterpolationMode.HighQualityBilinear
            g.DrawImage(source, New Rectangle(0, 0, smallW, smallH))
        End Using

        Dim blurred As New Bitmap(source.Width, source.Height)
        Using g As Graphics = Graphics.FromImage(blurred)
            g.InterpolationMode = InterpolationMode.HighQualityBilinear
            g.DrawImage(small, New Rectangle(0, 0, source.Width, source.Height))
        End Using

        small.Dispose()
        Return blurred
    End Function

    Private Function GetBlurredBackgroundPiece(targetRect As Rectangle) As Bitmap
        Dim canvas As Bitmap = CreateBackgroundCanvas()
        Dim safeRect As Rectangle = Rectangle.Intersect(New Rectangle(Point.Empty, canvas.Size), targetRect)

        If safeRect.Width <= 0 OrElse safeRect.Height <= 0 Then
            Dim fallback As New Bitmap(1, 1)
            canvas.Dispose()
            Return fallback
        End If

        Dim piece As New Bitmap(safeRect.Width, safeRect.Height)
        Using g As Graphics = Graphics.FromImage(piece)
            g.DrawImage(canvas, New Rectangle(0, 0, piece.Width, piece.Height), safeRect, GraphicsUnit.Pixel)
        End Using

        canvas.Dispose()

        Dim blurred As Bitmap = FastBlur(piece, 7)
        piece.Dispose()

        Return blurred
    End Function

    Private Sub pnlBackground_Paint(sender As Object, e As PaintEventArgs)
        Dim g As Graphics = e.Graphics
        g.SmoothingMode = SmoothingMode.AntiAlias
        g.InterpolationMode = InterpolationMode.HighQualityBicubic
        g.PixelOffsetMode = PixelOffsetMode.HighQuality

        If backgroundImageFile IsNot Nothing Then
            DrawImageCover(g, backgroundImageFile, pnlBackground.ClientRectangle)

            Using overlayBrush As New SolidBrush(Color.FromArgb(78, 0, 0, 0))
                g.FillRectangle(overlayBrush, pnlBackground.ClientRectangle)
            End Using
        Else
            Using br As New LinearGradientBrush(
                    pnlBackground.ClientRectangle,
                    Color.FromArgb(243, 239, 229),
                    Color.FromArgb(232, 227, 214),
                    LinearGradientMode.Vertical
                )
                g.FillRectangle(br, pnlBackground.ClientRectangle)
            End Using
        End If
    End Sub

    Private Sub pnlLogin_Paint(sender As Object, e As PaintEventArgs)
        Dim g As Graphics = e.Graphics
        g.SmoothingMode = SmoothingMode.AntiAlias
        g.InterpolationMode = InterpolationMode.HighQualityBicubic
        g.PixelOffsetMode = PixelOffsetMode.HighQuality

        Dim fullRect As New Rectangle(0, 0, pnlLogin.Width - 1, pnlLogin.Height - 1)

        Using blurredPiece As Bitmap = GetBlurredBackgroundPiece(pnlLogin.Bounds)
            g.DrawImage(blurredPiece, 0, 0, pnlLogin.Width, pnlLogin.Height)
        End Using

        Using glassBrush As New SolidBrush(clrCardOverlay)
            g.FillRectangle(glassBrush, fullRect)
        End Using

        Using borderPen As New Pen(clrBorder, 1.5F)
            g.DrawRectangle(borderPen, fullRect)
        End Using
    End Sub

    Private Sub txtStudentID_Enter(sender As Object, e As EventArgs)
        ResetIdleTimer()

        If txtStudentID.Text.Trim().Equals(PlaceholderEmail, StringComparison.OrdinalIgnoreCase) OrElse
           txtStudentID.Text.Trim().Equals("Email Address", StringComparison.OrdinalIgnoreCase) Then
            txtStudentID.Text = ""
            txtStudentID.ForeColor = clrText
        End If
    End Sub

    Private Sub txtStudentID_Leave(sender As Object, e As EventArgs)
        ResetIdleTimer()

        If String.IsNullOrWhiteSpace(txtStudentID.Text) Then
            txtStudentID.Text = PlaceholderEmail
            txtStudentID.ForeColor = Color.Gray
        End If
    End Sub

    Private Sub txtStudentID_KeyDown(sender As Object, e As KeyEventArgs)
        ResetIdleTimer()

        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            btnLogin.PerformClick()
        End If
    End Sub

    Private Sub cboYearLevel_DropDown(sender As Object, e As EventArgs)
        ResetIdleTimer()
        isYearLevelDropdownOpen = True
        focusTimer.Stop()
    End Sub

    Private Sub cboYearLevel_DropDownClosed(sender As Object, e As EventArgs)
        ResetIdleTimer()
        isYearLevelDropdownOpen = False

        If Not isLoggingIn Then
            focusTimer.Start()
        End If
    End Sub

    Private Sub cboYearLevel_MouseDown(sender As Object, e As MouseEventArgs)
        ResetIdleTimer()

        If cboYearLevel.Visible AndAlso cboYearLevel.Enabled Then
            isYearLevelDropdownOpen = True
            focusTimer.Stop()
            cboYearLevel.DroppedDown = True
        End If
    End Sub

    Private Sub cboYearLevel_Click(sender As Object, e As EventArgs)
        ResetIdleTimer()

        If cboYearLevel.Visible AndAlso cboYearLevel.Enabled Then
            isYearLevelDropdownOpen = True
            focusTimer.Stop()
            cboYearLevel.DroppedDown = True
        End If
    End Sub

    Private Sub btnLogin_MouseEnter(sender As Object, e As EventArgs)
        ResetIdleTimer()

        If Not isLoggingIn Then
            btnLogin.BackColor = clrAccentBlue
        End If
    End Sub

    Private Sub btnLogin_MouseLeave(sender As Object, e As EventArgs)
        ResetIdleTimer()

        If Not isLoggingIn Then
            btnLogin.BackColor = clrHeaderBlue
        End If
    End Sub

    Private Sub AnyActivity(sender As Object, e As EventArgs)
        If TypeOf e Is MouseEventArgs Then
            Dim currentPos As Point = Cursor.Position

            If currentPos = lastMousePosition Then Return

            lastMousePosition = currentPos
        End If

        ResetIdleTimer()
    End Sub

    Private Sub ResetIdleTimer()
        idleSeconds = 0

        If lblIdleTimer IsNot Nothing Then
            lblIdleTimer.Text = "Idle Sleep Disabled"
            lblIdleTimer.BackColor = Color.FromArgb(45, 45, 45)
            lblIdleTimer.BringToFront()
        End If
    End Sub

    Private Sub StopLoginTimers()
        If idleShutdownTimer IsNot Nothing Then
            idleShutdownTimer.Stop()
        End If

        If focusTimer IsNot Nothing Then
            focusTimer.Stop()
        End If
    End Sub

    Private Sub StartLoginTimers()
        idleSeconds = 0

        If lblIdleTimer IsNot Nothing Then
            lblIdleTimer.Text = "Idle Sleep Disabled"
            lblIdleTimer.BackColor = Color.FromArgb(45, 45, 45)
            lblIdleTimer.BringToFront()
        End If

        If focusTimer IsNot Nothing Then
            focusTimer.Start()
        End If
    End Sub

    Private Sub ResetLoginScreen()
        isSessionActive = False
        isLoggingIn = False

        StopRemoteLogoutChecker()
        StopAdminMessageChecker()
        StopHeartbeatChecker()

        ExitYearUpdateMode()

        txtStudentID.Enabled = True
        btnLogin.Enabled = True
        cboYearLevel.Enabled = True

        txtStudentID.Clear()
        txtStudentID.ForeColor = clrText
        btnLogin.Text = "LOGIN"
        btnLogin.BackColor = clrHeaderBlue
        Me.Cursor = Cursors.Default

        Me.Show()
        Me.WindowState = FormWindowState.Maximized
        Me.FormBorderStyle = FormBorderStyle.None
        Me.TopMost = True
        Me.Activate()
        Me.BringToFront()
        txtStudentID.Focus()

        StartLoginTimers()
    End Sub

    Private Sub UpdateIdleTimerDisplay()
        If lblIdleTimer Is Nothing Then Return
    End Sub

    Private Sub IdleShutdownTimer_Tick(sender As Object, e As EventArgs)
        ' Idle sleep disabled completely.
        Return
    End Sub

    Private Function GetMachineName() As String
        Return Environment.MachineName.Trim()
    End Function

    Private Function GetCurrentPCNumber() As String
        Dim machineName As String = Environment.MachineName.Trim()
        Dim match As Match = Regex.Match(machineName, "(?: PC)?(\d+)$", RegexOptions.IgnoreCase)

        If match.Success Then
            Return match.Groups(1).Value
        End If

        Dim digits As String = New String(machineName.Where(Function(c) Char.IsDigit(c)).ToArray())

        If digits <> "" Then Return digits

        Return "1"
    End Function

    Private Function GetCurrentLocation(machineName As String) As String
        Dim upperPc As String = machineName.ToUpperInvariant()

        If upperPc.Contains("LAB") Then
            Return "Lab"
        ElseIf upperPc.Contains("LIB") OrElse upperPc.Contains("LIBRARY") Then
            Return "Library"
        Else
            Return "Unknown"
        End If
    End Function

    Private Function GetLocalIPAddress() As String
        Try
            Dim host = Dns.GetHostEntry(Dns.GetHostName())

            For Each ip In host.AddressList
                If ip.AddressFamily = AddressFamily.InterNetwork AndAlso Not IPAddress.IsLoopback(ip) Then
                    Return ip.ToString()
                End If
            Next
        Catch
        End Try

        Return "Unknown"
    End Function

    Private Function GetMacAddress() As String
        Try
            For Each nic As NetworkInterface In NetworkInterface.GetAllNetworkInterfaces()
                If nic.OperationalStatus = OperationalStatus.Up AndAlso
                       nic.NetworkInterfaceType <> NetworkInterfaceType.Loopback AndAlso
                       nic.NetworkInterfaceType <> NetworkInterfaceType.Tunnel Then

                    Dim bytes = nic.GetPhysicalAddress().GetAddressBytes()

                    If bytes IsNot Nothing AndAlso bytes.Length > 0 Then
                        Return String.Join("-", bytes.Select(Function(b) b.ToString("X2")))
                    End If
                End If
            Next
        Catch
        End Try

        Return "Unknown"
    End Function

    Private Function IsValidEmail(email As String) As Boolean
        If String.IsNullOrWhiteSpace(email) Then Return False

        Try
            Dim addr = New System.Net.Mail.MailAddress(email)
            Return addr.Address = email
        Catch
            Return False
        End Try
    End Function

    Private Function ExtractJsonValue(json As String, key As String, Optional defaultValue As String = "") As String
        If String.IsNullOrWhiteSpace(json) Then Return defaultValue

        Try
            Dim pattern As String = """" & Regex.Escape(key) & """" & "\s*:\s*""(.*?)"""
            Dim match As Match = Regex.Match(json, pattern, RegexOptions.IgnoreCase Or RegexOptions.Singleline)

            If match.Success Then
                Return match.Groups(1).Value.Replace("\""", """").Trim()
            End If
        Catch
        End Try

        Return defaultValue
    End Function

    Private Function IsSuccessResponse(responseText As String) As Boolean
        If String.IsNullOrWhiteSpace(responseText) Then Return False

        Return Regex.IsMatch(responseText, """success""\s*:\s*true", RegexOptions.IgnoreCase Or RegexOptions.Singleline)
    End Function

    Private Function RequiresYearUpdate(responseText As String) As Boolean
        If String.IsNullOrWhiteSpace(responseText) Then Return False

        Return Regex.IsMatch(responseText, """require_year_update""\s*:\s*true", RegexOptions.IgnoreCase Or RegexOptions.Singleline)
    End Function

    Private Sub EnterYearUpdateMode(email As String, Optional message As String = "")
        ResetIdleTimer()

        isYearUpdateMode = True
        pendingEmail = email

        lblWelcome.Text = "Year Level Update Required"
        lblSubtitle.Text = "Select your updated year level to continue using this computer."

        lblYearLevel.Visible = True
        cboYearLevel.Visible = True
        lblYearUpdateHint.Visible = True

        lblYearUpdateHint.Text = If(String.IsNullOrWhiteSpace(message), "Your account requires a year level update before you can continue.", message)

        btnLogin.Text = "UPDATE & LOGIN"
        txtStudentID.Enabled = False
        If focusTimer IsNot Nothing Then focusTimer.Stop()
        cboYearLevel.Focus()
    End Sub

    Private Sub ExitYearUpdateMode()
        ResetIdleTimer()

        isYearUpdateMode = False
        pendingEmail = ""
        isYearLevelDropdownOpen = False

        lblWelcome.Text = "Welcome Back"
        lblSubtitle.Text = "Enter your email to continue using this computer."

        lblYearLevel.Visible = False
        cboYearLevel.Visible = False
        lblYearUpdateHint.Visible = False
        cboYearLevel.SelectedIndex = -1

        btnLogin.Text = "LOGIN"
        txtStudentID.Enabled = True
    End Sub

    Private Sub SetLoadingState(loading As Boolean)
        isLoggingIn = loading

        If focusTimer IsNot Nothing Then
            If loading Then
                focusTimer.Stop()
            ElseIf Not isSessionActive AndAlso Not isYearLevelDropdownOpen Then
                focusTimer.Start()
            End If
        End If

        btnLogin.Enabled = Not loading
        txtStudentID.Enabled = Not loading AndAlso Not isYearUpdateMode
        cboYearLevel.Enabled = Not loading

        If loading Then
            btnLogin.Text = If(isYearUpdateMode, "UPDATING...", "LOGGING IN...")
            btnLogin.BackColor = clrAccentBlue
            Me.Cursor = Cursors.WaitCursor
        Else
            btnLogin.Text = If(isYearUpdateMode, "UPDATE & LOGIN", "LOGIN")
            btnLogin.BackColor = clrHeaderBlue
            Me.Cursor = Cursors.Default
        End If
    End Sub

    Private Async Sub btnLogin_Click(sender As Object, e As EventArgs)
        ResetIdleTimer()

        If isLoggingIn Then Exit Sub

        If focusTimer IsNot Nothing Then focusTimer.Stop()
        Await PerformLoginAsync()
    End Sub

    Private Async Function PerformLoginAsync() As Task
        Dim email As String = If(isYearUpdateMode AndAlso Not String.IsNullOrWhiteSpace(pendingEmail), pendingEmail.Trim(), txtStudentID.Text.Trim())

        If email = "" OrElse email.Equals("Email Address", StringComparison.OrdinalIgnoreCase) OrElse email.Equals(PlaceholderEmail, StringComparison.OrdinalIgnoreCase) Then
            MessageBox.Show("Please enter your email address.", "Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtStudentID.Focus()
            Return
        End If

        If Not IsValidEmail(email) Then
            MessageBox.Show("Please enter a valid email address.", "Invalid Email", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtStudentID.Focus()
            txtStudentID.SelectAll()
            Return
        End If

        If isYearUpdateMode AndAlso (cboYearLevel.SelectedItem Is Nothing OrElse cboYearLevel.Text.Trim() = "") Then
            MessageBox.Show("Please select your updated year level.", "Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            cboYearLevel.Focus()
            Return
        End If

        Try
            SetLoadingState(True)

            Dim machineName As String = GetMachineName()
            Dim pcNumber As String = GetCurrentPCNumber()
            Dim location As String = GetCurrentLocation(machineName)
            Dim ipAddress As String = GetLocalIPAddress()
            Dim macAddress As String = GetMacAddress()

            Dim apiUrl As String = ConfigurationManager.AppSettings("API_URL")

            If String.IsNullOrWhiteSpace(apiUrl) Then
                ' Fallback for deployment if API_URL is not present in App.config.
                apiUrl = GetBaseUrl() & "/login.php"
            End If

            If Not Uri.IsWellFormedUriString(apiUrl, UriKind.Absolute) Then
                MessageBox.Show("The API_URL in App.config is invalid.", "Configuration Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return
            End If

            Using client As New HttpClient()
                client.Timeout = TimeSpan.FromSeconds(15)

                Dim formValues As New List(Of KeyValuePair(Of String, String)) From {
                        New KeyValuePair(Of String, String)("email", email),
                        New KeyValuePair(Of String, String)("pc_name", machineName),
                        New KeyValuePair(Of String, String)("pc_number", pcNumber),
                        New KeyValuePair(Of String, String)("ip_address", ipAddress),
                        New KeyValuePair(Of String, String)("mac_address", macAddress),
                        New KeyValuePair(Of String, String)("location", location)
                    }

                If isYearUpdateMode AndAlso cboYearLevel.SelectedItem IsNot Nothing Then
                    formValues.Add(New KeyValuePair(Of String, String)("new_year_level", cboYearLevel.SelectedItem.ToString()))
                End If

                Dim response As HttpResponseMessage = Await client.PostAsync(apiUrl, New FormUrlEncodedContent(formValues))
                Dim responseText As String = Await response.Content.ReadAsStringAsync()

                If response.IsSuccessStatusCode AndAlso IsSuccessResponse(responseText) Then
                    Dim fullName As String = ExtractJsonValue(responseText, "full_name", "Student")

                    ExitYearUpdateMode()

                    isSessionActive = True
                    StopLoginTimers()
                    SetLoadingState(False)
                    Me.Hide()

                    Using overlay As New SessionTimerOverlay()
                        currentOverlay = overlay
                        currentLoggedEmail = email

                        overlay.StudentName = fullName

                        Try
                            overlay.StudentID = email
                        Catch
                        End Try

                        StartAdminMessageChecker()
                        StartHeartbeatChecker()

                        overlay.ShowDialog()

                        StopAdminMessageChecker()
                        StopHeartbeatChecker()

                        currentOverlay = Nothing
                        currentLoggedEmail = ""
                    End Using

                    ResetLoginScreen()

                ElseIf response.IsSuccessStatusCode AndAlso RequiresYearUpdate(responseText) Then
                    Dim message As String = ExtractJsonValue(responseText, "message", "Please update your year level before continuing.")
                    EnterYearUpdateMode(email, message)

                Else
                    Dim errorMessage As String = ExtractJsonValue(responseText, "message", "Login failed.")
                    MessageBox.Show(errorMessage, "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Error)

                    If Not isYearUpdateMode Then
                        txtStudentID.Focus()
                        txtStudentID.SelectAll()
                    Else
                        cboYearLevel.Focus()
                    End If
                End If
            End Using

        Catch ex As TaskCanceledException
            MessageBox.Show("Connection timeout. Please check your server or network.", "Timeout", MessageBoxButtons.OK, MessageBoxIcon.Error)

        Catch ex As HttpRequestException
            MessageBox.Show("Unable to connect to the server. Please check your API and network connection.", "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error)

        Catch ex As Exception
            MessageBox.Show("Connection Error: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)

        Finally
            SetLoadingState(False)
        End Try
    End Function

    Private Sub LoginForm_KeyDown(sender As Object, e As KeyEventArgs) Handles Me.KeyDown
        ResetIdleTimer()

        If e.Alt AndAlso (e.KeyCode = Keys.F4 OrElse e.KeyCode = Keys.Tab) Then
            e.Handled = True
            e.SuppressKeyPress = True
        End If
    End Sub

    Private Function ShouldSkipFocusRestore() As Boolean
        If Me.IsDisposed OrElse Not Me.Visible OrElse isLoggingIn OrElse isSessionActive Then Return True

        If cboYearLevel IsNot Nothing AndAlso cboYearLevel.Visible AndAlso
           (isYearLevelDropdownOpen OrElse cboYearLevel.DroppedDown OrElse cboYearLevel.Focused) Then
            Return True
        End If

        If Me.ContainsFocus OrElse Form.ActiveForm Is Me Then Return True

        ' Prevent rapid activation loops that make the email textbox/button blink.
        If (DateTime.Now - lastFocusRestore).TotalMilliseconds < 1200 Then Return True

        Return False
    End Function

    Private Sub RestoreKioskFocus()
        If ShouldSkipFocusRestore() Then Return

        lastFocusRestore = DateTime.Now

        Try
            If Me.WindowState <> FormWindowState.Maximized Then
                Me.WindowState = FormWindowState.Maximized
            End If

            If Not Me.TopMost Then Me.TopMost = True
            Me.BringToFront()
            Me.Activate()
        Catch
        End Try
    End Sub

    Private Sub ForceFocus(sender As Object, e As EventArgs)
        RestoreKioskFocus()
    End Sub

    Protected Overrides Sub OnDeactivate(e As EventArgs)
        MyBase.OnDeactivate(e)

        If Not ShouldSkipFocusRestore() Then
            Me.BeginInvoke(New Action(Sub() RestoreKioskFocus()))
        End If
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        ResetIdleTimer()

        If keyData = (Keys.Alt Or Keys.F4) Then Return True
        If keyData = (Keys.Alt Or Keys.Tab) Then Return True
        If keyData = Keys.LWin OrElse keyData = Keys.RWin Then Return True

        If keyData = (Keys.Control Or Keys.Shift Or Keys.X) Then
            Application.Exit()
            Return True
        End If

        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    Protected Overrides Sub OnLostFocus(e As EventArgs)
        MyBase.OnLostFocus(e)

        If Not ShouldSkipFocusRestore() Then
            Me.BeginInvoke(New Action(Sub() RestoreKioskFocus()))
        End If
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        Try
            If heartbeatTimer IsNot Nothing Then
                heartbeatTimer.Stop()
                heartbeatTimer.Dispose()
            End If

            If adminMessageTimer IsNot Nothing Then
                adminMessageTimer.Stop()
                adminMessageTimer.Dispose()
            End If

            If remoteLogoutTimer IsNot Nothing Then
                remoteLogoutTimer.Stop()
                remoteLogoutTimer.Dispose()
            End If

            If focusTimer IsNot Nothing Then
                focusTimer.Stop()
                focusTimer.Dispose()
            End If

            If idleShutdownTimer IsNot Nothing Then
                idleShutdownTimer.Stop()
                idleShutdownTimer.Dispose()
            End If

            If picLogo IsNot Nothing AndAlso picLogo.Image IsNot Nothing Then
                picLogo.Image.Dispose()
            End If

            If watermarkLogo IsNot Nothing Then
                watermarkLogo.Dispose()
            End If

            If backgroundImageFile IsNot Nothing Then
                backgroundImageFile.Dispose()
            End If
        Catch
        End Try

        MyBase.OnFormClosed(e)
    End Sub

End Class