Imports System.Drawing
Imports System.Windows.Forms
Imports MySql.Data.MySqlClient
Imports System.Runtime.InteropServices
Imports System.Data
Imports RsiOPCAuto

Public Class Form1
    Inherits Form

    ' --- Elementos de UI ---
    Private WithEvents btnConectar As Button
    Private WithEvents btnDesconectar As Button
    Private WithEvents btnGuardarBD As Button
    Private WithEvents btnSetPreset As Button
    Private WithEvents pboxStart As PictureBox
    Private WithEvents pboxStop As PictureBox
    Private numPresetInput As NumericUpDown
    Private lblTitle As Label
    Private lblAccValue As Label
    Private lblPreTitle As Label
    Private lblPreValue As Label
    Private rtxtMensajes As RichTextBox
    Private dgvRegistros As DataGridView ' Tabla para el historial
    Private WithEvents Timer1 As Timer

    ' --- Variables OPC ---
    Private WithEvents ServidorOPC As OPCServer
    Private WithEvents GrupoOPC As OPCGroup
    Private GruposOPC As OPCGroups
    Private ItemOPC(10) As OPCItem

    Public Conectado As Boolean = False
    Public Mensaje As String
    Public Detalle_Error As String

    ' --- Control de ciclo para Auto-guardado ---
    Private wasDone As Boolean = False
    Private lastAcc As Integer = 0
    Private lastPre As Integer = 0

    ' --- Base de datos (lee de variable de entorno SCADA_MYSQL_CONN si existe) ---
    Private connString As String = If(String.IsNullOrEmpty(Environment.GetEnvironmentVariable("SCADA_MYSQL_CONN")), "Server=localhost;Database=scada;Uid=root;Pwd=TU_PASSWORD;", Environment.GetEnvironmentVariable("SCADA_MYSQL_CONN"))

    Public Sub New()
        InitializeComponent()
        InitializeUI()
    End Sub

    Private Sub InitializeUI()
        ' Configuración principal del Formulario ampliado
        Me.Text = "HMI OPC - Timer Automático"
        Me.Size = New Size(750, 700) ' Más alto para acomodar la tabla
        Me.BackColor = Color.FromArgb(30, 32, 36)
        Me.StartPosition = FormStartPosition.CenterScreen
        Me.FormBorderStyle = FormBorderStyle.FixedSingle
        Me.MaximizeBox = False

        lblTitle = New Label()
        lblTitle.Text = "HMI TIMER PLC"
        lblTitle.Font = New Font("Segoe UI", 24, FontStyle.Bold)
        lblTitle.ForeColor = Color.White
        lblTitle.AutoSize = True
        lblTitle.Location = New Point(260, 10)
        Me.Controls.Add(lblTitle)

        btnConectar = CreateButton("Conectar OPC", 20, 80, Color.FromArgb(46, 204, 113))
        btnDesconectar = CreateButton("Desconectar", 20, 130, Color.FromArgb(231, 76, 60))
        btnGuardarBD = CreateButton("Guardar Manual", 20, 180, Color.FromArgb(52, 152, 219))

        Me.Controls.Add(btnConectar)
        Me.Controls.Add(btnDesconectar)
        Me.Controls.Add(btnGuardarBD)

        Dim lblInputPre As New Label()
        lblInputPre.Text = "Nuevo Preset:"
        lblInputPre.Font = New Font("Segoe UI", 12, FontStyle.Bold)
        lblInputPre.ForeColor = Color.White
        lblInputPre.AutoSize = True
        lblInputPre.Location = New Point(20, 240)
        Me.Controls.Add(lblInputPre)

        numPresetInput = New NumericUpDown()
        numPresetInput.Location = New Point(20, 270)
        numPresetInput.Size = New Size(140, 30)
        numPresetInput.Font = New Font("Segoe UI", 12)
        numPresetInput.Minimum = 0
        numPresetInput.Maximum = 32767
        Me.Controls.Add(numPresetInput)

        btnSetPreset = CreateButton("Enviar Preset", 20, 310, Color.FromArgb(243, 156, 18))
        Me.Controls.Add(btnSetPreset)

        pboxStart = New PictureBox()
        pboxStart.Size = New Size(90, 90)
        pboxStart.Location = New Point(200, 110)
        pboxStart.SizeMode = PictureBoxSizeMode.StretchImage
        pboxStart.Cursor = Cursors.Hand
        Try
            pboxStart.Image = Image.FromFile(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "Boton_Verde.png"))
        Catch
            pboxStart.BackColor = Color.Green
        End Try
        Me.Controls.Add(pboxStart)

        pboxStop = New PictureBox()
        pboxStop.Size = New Size(90, 90)
        pboxStop.Location = New Point(200, 220)
        pboxStop.SizeMode = PictureBoxSizeMode.StretchImage
        pboxStop.Cursor = Cursors.Hand
        Try
            pboxStop.Image = Image.FromFile(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "Boton_Rojo.png"))
        Catch
            pboxStop.BackColor = Color.Red
        End Try
        Me.Controls.Add(pboxStop)

        Dim lblAccTitle As New Label()
        lblAccTitle.Text = "TIEMPO (ACC)"
        lblAccTitle.Font = New Font("Segoe UI", 16, FontStyle.Bold)
        lblAccTitle.ForeColor = Color.LightGray
        lblAccTitle.AutoSize = True
        lblAccTitle.Location = New Point(430, 90)
        Me.Controls.Add(lblAccTitle)

        lblAccValue = New Label()
        lblAccValue.Text = "0"
        lblAccValue.Font = New Font("Segoe UI", 36, FontStyle.Bold)
        lblAccValue.ForeColor = Color.FromArgb(46, 204, 113)
        lblAccValue.AutoSize = True
        lblAccValue.Location = New Point(480, 120)
        Me.Controls.Add(lblAccValue)

        lblPreTitle = New Label()
        lblPreTitle.Text = "PRESET ACTUAL"
        lblPreTitle.Font = New Font("Segoe UI", 16, FontStyle.Bold)
        lblPreTitle.ForeColor = Color.LightGray
        lblPreTitle.AutoSize = True
        lblPreTitle.Location = New Point(430, 210)
        Me.Controls.Add(lblPreTitle)

        lblPreValue = New Label()
        lblPreValue.Text = "0"
        lblPreValue.Font = New Font("Segoe UI", 28, FontStyle.Bold)
        lblPreValue.ForeColor = Color.FromArgb(241, 196, 15)
        lblPreValue.AutoSize = True
        lblPreValue.Location = New Point(480, 240)
        Me.Controls.Add(lblPreValue)

        rtxtMensajes = New RichTextBox()
        rtxtMensajes.Location = New Point(20, 360)
        rtxtMensajes.Size = New Size(690, 80)
        rtxtMensajes.BackColor = Color.Black
        rtxtMensajes.ForeColor = Color.Lime
        rtxtMensajes.Font = New Font("Consolas", 10, FontStyle.Regular)
        rtxtMensajes.ReadOnly = True
        Me.Controls.Add(rtxtMensajes)

        ' Tabla (DataGridView) para el historial
        Dim lblTablaTitle As New Label()
        lblTablaTitle.Text = "Últimos 10 Registros en MySQL:"
        lblTablaTitle.Font = New Font("Segoe UI", 12, FontStyle.Bold)
        lblTablaTitle.ForeColor = Color.White
        lblTablaTitle.AutoSize = True
        lblTablaTitle.Location = New Point(20, 450)
        Me.Controls.Add(lblTablaTitle)

        dgvRegistros = New DataGridView()
        dgvRegistros.Location = New Point(20, 480)
        dgvRegistros.Size = New Size(690, 160)
        dgvRegistros.BackgroundColor = Color.FromArgb(45, 45, 48)
        dgvRegistros.ForeColor = Color.Black
        dgvRegistros.ReadOnly = True
        dgvRegistros.AllowUserToAddRows = False
        dgvRegistros.RowHeadersVisible = False
        dgvRegistros.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        Me.Controls.Add(dgvRegistros)

        ' Timer más rápido (500ms) para mejor respuesta
        Timer1 = New Timer()
        Timer1.Interval = 500

        ' Cargar datos inicialmente al abrir la app
        CargarHistorial()
    End Sub

    Private Function CreateButton(texto As String, x As Integer, y As Integer, colorFondo As Color) As Button
        Dim btn As New Button()
        btn.Text = texto
        btn.Location = New Point(x, y)
        btn.Size = New Size(140, 40)
        btn.FlatStyle = FlatStyle.Flat
        btn.FlatAppearance.BorderSize = 0
        btn.BackColor = colorFondo
        btn.ForeColor = Color.White
        btn.Font = New Font("Segoe UI", 10, FontStyle.Bold)
        btn.Cursor = Cursors.Hand
        Return btn
    End Function

    Private Sub LogMensaje(msg As String)
        rtxtMensajes.AppendText(DateTime.Now.ToString("HH:mm:ss") & " - " & msg & vbCrLf)
        rtxtMensajes.ScrollToCaret()
    End Sub

    ' --- Lógica OPC ---
    Public Function Conectar() As Boolean
        If Conectado Then Return False

        Try
            LogMensaje("Conectando con el servidor OPC (RSLinx)...")
            ServidorOPC = New OPCServer()
            ServidorOPC.Connect("RSLinx OPC Server")

            LogMensaje("Añadiendo grupo al servidor OPC...")
            GruposOPC = ServidorOPC.OPCGroups
            GrupoOPC = GruposOPC.Add("OPC_TIMER")
            GrupoOPC.IsActive = True

            ' Tasa de actualización más rápida (500ms) para mayor fluidez
            GrupoOPC.UpdateRate = 500
            GrupoOPC.IsSubscribed = True

            Dim items = GrupoOPC.OPCItems
            ' Usando los tags directos de tu OPC Test
            ItemOPC(0) = items.AddItem("[TIMER]START", 0)
            ItemOPC(1) = items.AddItem("[TIMER]STOP", 1)
            ItemOPC(2) = items.AddItem("[TIMER]T4:0.PRE", 2)
            ItemOPC(3) = items.AddItem("[TIMER]T4:0.ACC", 3)
            ItemOPC(4) = items.AddItem("[TIMER]T4:0.DN", 4)

            LogMensaje("Conexión OPC establecida.")
            Conectado = True
            Timer1.Start()
            Return True

        Catch ex As Exception
            LogMensaje("Error de conexión: " & ex.Message)
            Desconectar()
            Return False
        End Try
    End Function

    Public Function Desconectar() As Boolean
        Try
            LogMensaje("Desconectando...")
            Timer1.Stop()

            If ServidorOPC IsNot Nothing Then
                ServidorOPC.OPCGroups.RemoveAll()
                ServidorOPC.Disconnect()
            End If

            For i As Integer = 0 To ItemOPC.Length - 1
                ItemOPC(i) = Nothing
            Next
            GrupoOPC = Nothing
            GruposOPC = Nothing
            ServidorOPC = Nothing

            LogMensaje("Desconexión completada.")
            Conectado = False
            wasDone = False
            Return True
        Catch ex As Exception
            LogMensaje("Error al desconectar: " & ex.Message)
            Return False
        End Try
    End Function

    ' --- Escritura OPC Segura (SyncWrite) ---
    Private Sub EscribirPLC(indexItem As Integer, valor As Integer)
        Try
            Dim Dims() As Integer = {1}
            Dim Bounds() As Integer = {1}
            Dim Serverhandles As Array = Array.CreateInstance(GetType(Integer), Dims, Bounds)
            Dim Errores As Array = Array.CreateInstance(GetType(Integer), Dims, Bounds)
            Dim Valores As Array = Array.CreateInstance(GetType(Object), Dims, Bounds)

            Serverhandles.SetValue(ItemOPC(indexItem).ServerHandle, 1)
            Errores.SetValue(0, 1)

            Valores.SetValue(CType(valor, Short), 1)

            GrupoOPC.SyncWrite(1, Serverhandles, Valores, Errores)
        Catch ex As Exception
            LogMensaje("Error al escribir en PLC: " & ex.Message)
        End Try
    End Sub

    ' --- Eventos UI ---
    Private Sub btnConectar_Click(sender As Object, e As EventArgs) Handles btnConectar.Click
        Conectar()
    End Sub

    Private Sub btnDesconectar_Click(sender As Object, e As EventArgs) Handles btnDesconectar.Click
        Desconectar()
    End Sub

    Private Sub btnSetPreset_Click(sender As Object, e As EventArgs) Handles btnSetPreset.Click
        If Not Conectado Then
            LogMensaje("Conecta primero el OPC.")
            Return
        End If
        ' Enviar Preset a [TIMER]T4:0.PRE (Índice 2)
        EscribirPLC(2, CInt(numPresetInput.Value))
        LogMensaje("Preset enviado al PLC: " & numPresetInput.Value.ToString())
    End Sub

    Private Sub pboxStart_MouseDown(sender As Object, e As MouseEventArgs) Handles pboxStart.MouseDown
        If Not Conectado Then Return
        EscribirPLC(0, 1) ' Escribe 1 en START
        LogMensaje("Botón START Presionado (1).")
    End Sub

    Private Sub pboxStart_MouseUp(sender As Object, e As MouseEventArgs) Handles pboxStart.MouseUp
        If Not Conectado Then Return
        EscribirPLC(0, 0) ' Escribe 0 en START
    End Sub

    Private Sub pboxStop_MouseDown(sender As Object, e As MouseEventArgs) Handles pboxStop.MouseDown
        If Not Conectado Then Return
        EscribirPLC(1, 1) ' Escribe 1 en STOP
        LogMensaje("Botón STOP Presionado (1).")

        ' Guardar estado actual al presionar Stop manualmente
        LogMensaje("Paro manual: Guardando auto en BD...")
        GuardarEnMySQL(lastPre, lastAcc)
    End Sub

    Private Sub pboxStop_MouseUp(sender As Object, e As MouseEventArgs) Handles pboxStop.MouseUp
        If Not Conectado Then Return
        EscribirPLC(1, 0) ' Escribe 0 en STOP
    End Sub

    ' --- Lectura Cíclica y Auto-Guardado ---
    Private Sub Timer1_Tick(sender As Object, e As EventArgs) Handles Timer1.Tick
        If Not Conectado Then Return

        ' ¡CLAVE PARA EVITAR CONGELAMIENTO (PETA LA APP)! 
        Timer1.Enabled = False

        Try
            Dim Valor As Object = Nothing
            Dim Calidad As Object = Nothing
            Dim TimeStamp As Object = Nothing

            ' Leer ACC (Índice 3)
            ItemOPC(3).Read(2, Valor, Calidad, TimeStamp)
            If Valor IsNot Nothing Then
                lastAcc = Convert.ToInt32(Valor)
                lblAccValue.Text = lastAcc.ToString()
            End If

            ' Leer PRE (Índice 2)
            ItemOPC(2).Read(2, Valor, Calidad, TimeStamp)
            If Valor IsNot Nothing Then
                lastPre = Convert.ToInt32(Valor)
                lblPreValue.Text = lastPre.ToString()
            End If

            ' Leer DN (Índice 4)
            ItemOPC(4).Read(2, Valor, Calidad, TimeStamp)
            If Valor IsNot Nothing Then
                Dim isDone As Boolean = Convert.ToBoolean(Valor)

                ' Auto guardado cuando termina (DN = True)
                If isDone AndAlso Not wasDone Then
                    LogMensaje("¡Timer finalizado automáticamente! Guardando en BD...")
                    GuardarEnMySQL(lastPre, lastAcc)
                End If
                wasDone = isDone
            End If

        Catch ex As Exception
            ' Ignorar errores para que no colapse
        Finally
            If Conectado Then Timer1.Enabled = True
        End Try
    End Sub

    ' --- Base de Datos ---
    Private Sub btnGuardarBD_Click(sender As Object, e As EventArgs) Handles btnGuardarBD.Click
        GuardarEnMySQL(lastPre, lastAcc)
    End Sub

    Private Sub GuardarEnMySQL(preset As Integer, acumulado As Integer)
        Try
            Using conn As New MySqlConnection(connString)
                conn.Open()
                Dim query As String = "INSERT INTO registro_timer (tiempo_preset, tiempo_acumulado) VALUES (@pre, @acc)"
                Using cmd As New MySqlCommand(query, conn)
                    cmd.Parameters.AddWithValue("@pre", preset)
                    cmd.Parameters.AddWithValue("@acc", acumulado)
                    cmd.ExecuteNonQuery()
                End Using
            End Using
            LogMensaje(">> Guardado en MySQL: PRE=" & preset & ", ACC=" & acumulado)

            ' Actualizar la tabla después de guardar un nuevo registro
            CargarHistorial()
        Catch ex As Exception
            LogMensaje("Error MySQL: " & ex.Message)
        End Try
    End Sub

    Private Sub CargarHistorial()
        Try
            Using conn As New MySqlConnection(connString)
                conn.Open()
                ' Ajusta los nombres de las columnas a como las hayas creado en la tabla 'registro_timer'
                Dim query As String = "SELECT * FROM registro_timer ORDER BY id_registro DESC LIMIT 10"
                Using cmd As New MySqlCommand(query, conn)
                    Using da As New MySqlDataAdapter(cmd)
                        Dim dt As New DataTable()
                        da.Fill(dt)
                        dgvRegistros.DataSource = dt
                    End Using
                End Using
            End Using

            ' Ajustar el ancho de las columnas automáticamente
            If dgvRegistros.Columns.Count > 0 Then
                dgvRegistros.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            End If
        Catch ex As Exception
            LogMensaje("Error al cargar tabla MySQL: " & ex.Message)
        End Try
    End Sub

    Private Sub Form1_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        If Conectado Then
            Desconectar()
        End If
    End Sub

    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load

    End Sub
End Class
