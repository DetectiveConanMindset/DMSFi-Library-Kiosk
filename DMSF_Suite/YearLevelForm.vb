Imports System.Drawing
Imports System.Windows.Forms

Public Class YearLevelForm
    Inherits Form

    Private lblTitle As Label
    Private cboYearLevel As ComboBox
    Private btnSave As Button

    Public Property SelectedYearLevel As String = ""

    Public Sub New()
        Me.Text = "Select Year Level"
        Me.Size = New Size(360, 220)
        Me.StartPosition = FormStartPosition.CenterScreen
        Me.FormBorderStyle = FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.TopMost = True
        Me.BackColor = Color.White

        BuildUI()
    End Sub

    Private Sub BuildUI()
        lblTitle = New Label With {
            .Text = "Please select your year level",
            .Font = New Font("Segoe UI", 12, FontStyle.Bold),
            .AutoSize = False,
            .Size = New Size(280, 30),
            .Location = New Point(35, 25),
            .TextAlign = ContentAlignment.MiddleCenter
        }
        Me.Controls.Add(lblTitle)

        cboYearLevel = New ComboBox With {
            .DropDownStyle = ComboBoxStyle.DropDownList,
            .Font = New Font("Segoe UI", 10),
            .Size = New Size(260, 34),
            .Location = New Point(45, 75)
        }
        cboYearLevel.Items.AddRange(New Object() {
            "1st Year",
            "2nd Year",
            "3rd Year",
            "4th Year"
        })
        Me.Controls.Add(cboYearLevel)

        btnSave = New Button With {
            .Text = "Save",
            .Font = New Font("Segoe UI", 10, FontStyle.Bold),
            .Size = New Size(260, 38),
            .Location = New Point(45, 125),
            .BackColor = Color.FromArgb(30, 47, 140),
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat
        }
        btnSave.FlatAppearance.BorderSize = 0
        AddHandler btnSave.Click, AddressOf btnSave_Click
        Me.Controls.Add(btnSave)
    End Sub

    Private Sub btnSave_Click(sender As Object, e As EventArgs)
        If cboYearLevel.SelectedIndex = -1 Then
            MessageBox.Show("Please select your year level.", "Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Exit Sub
        End If

        SelectedYearLevel = cboYearLevel.SelectedItem.ToString()
        Me.DialogResult = DialogResult.OK
        Me.Close()
    End Sub
End Class