Imports System.Drawing
Imports System.Windows.Forms
Imports System.Runtime.InteropServices
Imports System.Net
Imports System.Text
Imports System.Configuration
Imports System.Text.RegularExpressions

Public Class SessionTimerOverlay
    Inherits Form

    Private lblStudentName As Label
    Private lblTimer As Label
    Private lblIdleWarning As Label
    Private btnLogout As Button
    Private btnMinimize As Button

    Private sessionTimer As Timer
    Private elapsedSeconds As Integer = 0

    Public Property StudentID As String = ""
    Public Property StudentName As String = "Juan Dela Cruz"

    Private isLoggingOut As Boolean = False
    Private allowClose As Boolean = False
    Private idleLogoutStarted As Boolean = False

    ' =========================
    ' STUDENT IDLE SETTINGS
    ' =========================
    Private Const studentIdleLimitSeconds As Integer = 300 ' 5 minutes
    Private Const warningStartSeconds As Integer = 60      ' alert when 1 minute left
    Private warningAlreadyBeeped As Boolean = False

    <DllImport("user32.dll")>
    Private Shared Function ReleaseCapture() As Boolean
    End Function

    <DllImport("user32.dll")>
    Private Shared Function SendMessage(hWnd As IntPtr, msg As Integer, wParam As Integer, lParam As Integer) As Integer
    End Function

    <StructLayout(LayoutKind.Sequential)>
    Private Structure LASTINPUTINFO
        Public cbSize As UInteger
        Public dwTime As UInteger
    End Structure

    <DllImport("user32.dll")>
    Private Shared Function GetLastInputInfo(ByRef plii As LASTINPUTINFO) As Boolean
    End Function

    Private Const WM_NCLBUTTONDOWN As Integer = &HA1
    Private Const HTCAPTION As Integer = 2

    Public Sub New()
        Me.Text = "Session Timer Overlay"
        Me.FormBorderStyle = FormBorderStyle.None
        Me.StartPosition = FormStartPosition.Manual
        Me.TopMost = True
        Me.ShowInTaskbar = False
        Me.ControlBox = False
        Me.MinimizeBox = False
        Me.MaximizeBox = False
        Me.KeyPreview = True
        Me.BackColor = Color.FromArgb(30, 47, 140)
        Me.Size = New Size(230, 108)
        Me.MinimumSize = New Size(230, 108)
        Me.MaximumSize = New Size(230, 108)

        BuildUI()
        StartSessionTimer()

        AddHandler Me.MouseDown, AddressOf DragForm
    End Sub

    Private Sub BuildUI()
        Dim topBar As New Panel With {
            .Dock = DockStyle.Top,
            .Height = 18,
            .BackColor = Color.FromArgb(17, 30, 120),
            .Cursor = Cursors.SizeAll
        }
        AddHandler topBar.MouseDown, AddressOf DragForm
        Me.Controls.Add(topBar)

        btnMinimize = New Button With {
            .Text = "—",
            .Font = New Font("Segoe UI", 8, FontStyle.Bold),
            .Size = New Size(24, 16),
            .Location = New Point(174, 1),
            .BackColor = Color.FromArgb(242, 239, 233),
            .ForeColor = Color.FromArgb(30, 47, 140),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand,
            .TabStop = False
        }
        btnMinimize.FlatAppearance.BorderSize = 0
        AddHandler btnMinimize.Click, AddressOf btnMinimize_Click
        topBar.Controls.Add(btnMinimize)

        lblStudentName = New Label With {
            .Text = StudentName,
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold),
            .ForeColor = Color.White,
            .AutoSize = False,
            .Size = New Size(205, 16),
            .Location = New Point(10, 23),
            .TextAlign = ContentAlignment.MiddleLeft
        }
        Me.Controls.Add(lblStudentName)
        AddHandler lblStudentName.MouseDown, AddressOf DragForm

        lblTimer = New Label With {
            .Text = "00:00:00",
            .Font = New Font("Segoe UI", 14, FontStyle.Bold),
            .ForeColor = Color.White,
            .AutoSize = False,
            .Size = New Size(105, 24),
            .Location = New Point(10, 43),
            .TextAlign = ContentAlignment.MiddleLeft
        }
        Me.Controls.Add(lblTimer)
        AddHandler lblTimer.MouseDown, AddressOf DragForm

        btnLogout = New Button With {
            .Text = "Logout",
            .Font = New Font("Segoe UI", 7.8F, FontStyle.Bold),
            .Size = New Size(70, 24),
            .Location = New Point(145, 45),
            .BackColor = Color.FromArgb(242, 239, 233),
            .ForeColor = Color.FromArgb(30, 47, 140),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnLogout.FlatAppearance.BorderSize = 0
        AddHandler btnLogout.Click, AddressOf btnLogout_Click
        Me.Controls.Add(btnLogout)

        lblIdleWarning = New Label With {
            .Text = "Idle logout in 05:00",
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold),
            .ForeColor = Color.White,
            .AutoSize = False,
            .Size = New Size(205, 22),
            .Location = New Point(10, 76),
            .TextAlign = ContentAlignment.MiddleLeft
        }
        Me.Controls.Add(lblIdleWarning)
        AddHandler lblIdleWarning.MouseDown, AddressOf DragForm
    End Sub

    Protected Overrides Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)

        lblStudentName.Text = If(String.IsNullOrWhiteSpace(StudentName), "Student", StudentName)

        Dim workingArea As Rectangle = Screen.PrimaryScreen.WorkingArea
        Me.Location = New Point(
            workingArea.Right - Me.Width - 8,
            workingArea.Bottom - Me.Height - 8
        )
    End Sub

    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        If Not allowClose Then
            e.Cancel = True
            Return
        End If

        If Not isLoggingOut Then
            SetComputerOfflineApi()
        End If

        MyBase.OnFormClosing(e)
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If keyData = (Keys.Control Or Keys.Shift Or Keys.X) Then
            allowClose = True
            Application.Exit()
            Return True
        End If

        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    Private Sub DragForm(sender As Object, e As MouseEventArgs)
        If e.Button = MouseButtons.Left Then
            ReleaseCapture()
            SendMessage(Me.Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0)
        End If
    End Sub

    Private Sub btnMinimize_Click(sender As Object, e As EventArgs)
        ' Sa kiosk/overlay setup, avoid true minimize kay basin lisod na ibalik.
        ' Instead, move it to bottom-right and keep it visible.
        Dim workingArea As Rectangle = Screen.PrimaryScreen.WorkingArea
        Me.Location = New Point(
            workingArea.Right - Me.Width - 8,
            workingArea.Bottom - Me.Height - 8
        )
        Me.TopMost = True
        Me.BringToFront()
    End Sub

    Private Sub StartSessionTimer()
        If sessionTimer IsNot Nothing Then
            sessionTimer.Stop()
            RemoveHandler sessionTimer.Tick, AddressOf SessionTimer_Tick
            sessionTimer.Dispose()
        End If

        sessionTimer = New Timer With {
            .Interval = 1000
        }

        AddHandler sessionTimer.Tick, AddressOf SessionTimer_Tick
        sessionTimer.Start()
    End Sub

    Private Sub SessionTimer_Tick(sender As Object, e As EventArgs)
        If isLoggingOut OrElse idleLogoutStarted Then Return

        elapsedSeconds += 1

        Dim ts As TimeSpan = TimeSpan.FromSeconds(elapsedSeconds)
        lblTimer.Text = ts.ToString("hh\:mm\:ss")

        UpdateIdleStatus()
    End Sub

    Private Function GetSystemIdleSeconds() As Integer
        Try
            Dim lastInput As New LASTINPUTINFO()
            lastInput.cbSize = CUInt(Marshal.SizeOf(lastInput))

            If GetLastInputInfo(lastInput) Then
                Dim tickCount As UInteger = CUInt(Environment.TickCount And Integer.MaxValue)
                Dim idleMilliseconds As UInteger = tickCount - lastInput.dwTime

                Return CInt(idleMilliseconds \ 1000UI)
            End If
        Catch
        End Try

        Return 0
    End Function

    Private Sub UpdateIdleStatus()
        If isLoggingOut OrElse idleLogoutStarted Then Return

        Dim idleSeconds As Integer = GetSystemIdleSeconds()
        Dim remaining As Integer = studentIdleLimitSeconds - idleSeconds

        If remaining < 0 Then remaining = 0

        Dim minutes As Integer = remaining \ 60
        Dim seconds As Integer = remaining Mod 60

        If remaining <= warningStartSeconds Then
            lblIdleWarning.Text = $"Auto logout in {minutes:D2}:{seconds:D2}"
            lblIdleWarning.ForeColor = Color.Yellow
            Me.BackColor = Color.FromArgb(30, 47, 140)

            If Not warningAlreadyBeeped Then
                warningAlreadyBeeped = True

                Try
                    System.Media.SystemSounds.Exclamation.Play()
                Catch
                End Try
            End If
        Else
            lblIdleWarning.Text = $"Idle logout in {minutes:D2}:{seconds:D2}"
            lblIdleWarning.ForeColor = Color.White
            Me.BackColor = Color.FromArgb(30, 47, 140)
            warningAlreadyBeeped = False
        End If

        If idleSeconds >= studentIdleLimitSeconds Then
            idleLogoutStarted = True
            lblIdleWarning.Text = "Logging out..."
            lblIdleWarning.ForeColor = Color.Red
            Me.BackColor = Color.FromArgb(120, 20, 20)

            If sessionTimer IsNot Nothing Then
                sessionTimer.Stop()
            End If

            Me.Refresh()
            Application.DoEvents()

            AutoLogoutDueToIdle()
        End If
    End Sub

    Private Sub AutoLogoutDueToIdle()
        If isLoggingOut Then Return

        Try
            Me.BeginInvoke(New Action(Sub()
                                          LogoutStudentSession("Idle timeout")
                                      End Sub))
        Catch
            allowClose = True
            Me.Close()
        End Try
    End Sub

    Private Function GetApiBaseUrl() As String
        Dim apiUrl As String = ""

        Try
            apiUrl = ConfigurationManager.AppSettings("API_URL")
        Catch
            apiUrl = ""
        End Try

        If String.IsNullOrWhiteSpace(apiUrl) Then
            Try
                Dim baseUrl As String = ConfigurationManager.AppSettings("BASE_URL")
                If Not String.IsNullOrWhiteSpace(baseUrl) Then
                    Return baseUrl.TrimEnd("/"c) & "/"
                End If
            Catch
            End Try

            Return "http://192.168.1.66/dmsf_lrc/"
        End If

        apiUrl = apiUrl.Trim()

        Try
            Dim uri As New Uri(apiUrl)
            Dim path As String = uri.AbsolutePath
            Dim basePath As String = path

            If basePath.Contains("/") Then
                basePath = basePath.Substring(0, basePath.LastIndexOf("/"c) + 1)
            End If

            Dim builder As New UriBuilder(uri)
            builder.Path = basePath
            builder.Query = ""
            builder.Fragment = ""

            Return builder.Uri.ToString().TrimEnd("/"c) & "/"
        Catch
            Return apiUrl.Replace("api_login.php", "").TrimEnd("/"c) & "/"
        End Try
    End Function

    Private Function IsSuccessResponse(responseText As String) As Boolean
        If String.IsNullOrWhiteSpace(responseText) Then Return False

        Return Regex.IsMatch(responseText, """success""\s*:\s*true", RegexOptions.IgnoreCase Or RegexOptions.Singleline)
    End Function

    Private Function PostForm(url As String, formValues As Dictionary(Of String, String)) As String
        ServicePointManager.Expect100Continue = False

        Dim data As New StringBuilder()

        For Each item In formValues
            If data.Length > 0 Then
                data.Append("&")
            End If

            data.Append(Uri.EscapeDataString(item.Key))
            data.Append("=")
            data.Append(Uri.EscapeDataString(If(item.Value, "")))
        Next

        Dim requestData As Byte() = Encoding.UTF8.GetBytes(data.ToString())

        Dim request As HttpWebRequest = CType(WebRequest.Create(url), HttpWebRequest)
        request.Method = "POST"
        request.ContentType = "application/x-www-form-urlencoded"
        request.ContentLength = requestData.Length
        request.Timeout = 15000
        request.ReadWriteTimeout = 15000

        Using requestStream As IO.Stream = request.GetRequestStream()
            requestStream.Write(requestData, 0, requestData.Length)
        End Using

        Using response As HttpWebResponse = CType(request.GetResponse(), HttpWebResponse)
            Using reader As New IO.StreamReader(response.GetResponseStream())
                Return reader.ReadToEnd()
            End Using
        End Using
    End Function

    Private Sub SetComputerOfflineApi()
        Try
            Dim pcName As String = Environment.MachineName.Trim()
            Dim apiUrl As String = GetApiBaseUrl() & "api_set_offline.php"

            Dim formValues As New Dictionary(Of String, String) From {
                {"pc_name", pcName}
            }

            PostForm(apiUrl, formValues)
        Catch
            ' silent lang aron dili mo interrupt sa closing flow
        End Try
    End Sub

    Private Sub LogoutStudentSession(Optional reason As String = "Manual logout")
        If isLoggingOut Then Return

        Try
            isLoggingOut = True

            If sessionTimer IsNot Nothing Then
                sessionTimer.Stop()
            End If

            If btnLogout IsNot Nothing Then
                btnLogout.Enabled = False
            End If

            lblIdleWarning.Text = "Logging out..."
            lblIdleWarning.ForeColor = Color.White

            Dim pcName As String = Environment.MachineName.Trim()
            Dim apiUrl As String = GetApiBaseUrl() & "api_logout.php"

            Dim formValues As New Dictionary(Of String, String) From {
                {"student_id", StudentID},
                {"duration", lblTimer.Text},
                {"pc_name", pcName},
                {"reason", reason}
            }

            Dim responseText As String = PostForm(apiUrl, formValues)

            If Not IsSuccessResponse(responseText) Then
                If reason <> "Idle timeout" Then
                    MessageBox.Show("Logout failed. Please check server response.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    isLoggingOut = False
                    If btnLogout IsNot Nothing Then btnLogout.Enabled = True
                    StartSessionTimer()
                    Exit Sub
                End If
            End If

        Catch ex As Exception
            If reason <> "Idle timeout" Then
                MessageBox.Show("Logout Error: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                isLoggingOut = False
                If btnLogout IsNot Nothing Then btnLogout.Enabled = True
                StartSessionTimer()
                Exit Sub
            End If
        End Try

        allowClose = True

        ' IMPORTANT:
        ' Do NOT create New LoginForm here.
        ' LoginForm will show again after overlay.ShowDialog() closes.
        Me.Close()
    End Sub

    Private Sub btnLogout_Click(sender As Object, e As EventArgs)
        LogoutStudentSession("Manual logout")
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        Try
            If sessionTimer IsNot Nothing Then
                sessionTimer.Stop()
                RemoveHandler sessionTimer.Tick, AddressOf SessionTimer_Tick
                sessionTimer.Dispose()
                sessionTimer = Nothing
            End If
        Catch
        End Try

        MyBase.OnFormClosed(e)
    End Sub
End Class
