using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Bai2
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        string ReceviceData = String.Empty;
        string TransmitData = String.Empty;

        private void Form1_Load(object sender, EventArgs e)
        {
            comboBox_COM.Items.Clear();
            timer_Clock.Interval = 1000;
            timer_Clock.Start();

            string[] ports = SerialPort.GetPortNames();
            btn_Disconnect.Enabled = false;
            textBox_Connect.ReadOnly = true;
            textBox_Connect.Enabled = true;

            groupBox_Control.Enabled = false;
            groupBox_CurrentTime.Enabled = true;
            groupBox_LightTiming.Enabled = false;
            groupBox_CurrenStatus.Enabled = false;

            textBox_Connect.BackColor = Color.Red;
            textBox_Connect.ForeColor = Color.Black;
            textBox_Connect.Font = new Font("Segoe UI", 9, FontStyle.Bold);

            foreach (string port in ports)
            {
                comboBox_COM.Items.Add(port);
            }
            for (int i = 1; i <= 9; i++)
            {
                comboBox_Red.Items.Add(i.ToString());
                comboBox_Yellow.Items.Add(i.ToString());
                comboBox_Green.Items.Add(i.ToString());
            }
            if (serialPort1.IsOpen) SendTimeToPIC();
            comboBox_Red.KeyPress += ComboBox_OnlyNumeric_KeyPress;
            comboBox_Yellow.KeyPress += ComboBox_OnlyNumeric_KeyPress;
            comboBox_Green.KeyPress += ComboBox_OnlyNumeric_KeyPress;
        }

        private void comboBox_COM_SelectedIndexChanged(object sender, EventArgs e)
        {
            serialPort1.PortName = comboBox_COM.Text;
            serialPort1.BaudRate = 9600;
            serialPort1.DataBits = 8;
            serialPort1.Parity = Parity.None;
            serialPort1.StopBits = StopBits.One;

            if (comboBox_COM.Text != null)
            {
                btn_Connect.Enabled = true;
            }
        }

        private void timer_Clock_Tick(object sender, EventArgs e)
        {
            DateTime now = DateTime.Now;
            label_Clock.Text = now.ToString("HH:mm:ss");
            if (serialPort1.IsOpen) SendTimeToPIC();
        }

        private void SendTimeToPIC()
        {
            if (!serialPort1.IsOpen) return;

            DateTime now = DateTime.Now;

            // Gửi định dạng: T + HH + MM + SS + #
            string data =
                "T" +
                now.Hour.ToString("D2") +
                now.Minute.ToString("D2") +
                now.Second.ToString("D2") +
                "#";

            serialPort1.Write(data);
        }

        private void btn_Connect_Click(object sender, EventArgs e)
        {
            if (comboBox_COM.Text == "")
            {
                MessageBox.Show(comboBox_COM.Text + "Select COM Port please.", "Warning",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else
            {
                try
                {
                    if (serialPort1.IsOpen)
                    {
                        MessageBox.Show(comboBox_COM.Text + "COM Port is connected and ready for user.", "Information",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        serialPort1.Open();

                        comboBox_COM.Enabled = false;
                        btn_Connect.Enabled = false;
                        btn_Disconnect.Enabled = true;

                        button_Mode1.Enabled = false;
                        button_Mode2.Enabled = false;
                        button_Mode3.Enabled = false;

                        groupBox_Control.Enabled = true;
                        groupBox_CurrentTime.Enabled = true;
                        groupBox_LightTiming.Enabled = true;
                        groupBox_CurrenStatus.Enabled = true;

                        SendTimeToPIC();
                        label_Status.Text = "MANUAL";

                        textBox_Connect.Text = "Connected!";
                        textBox_Connect.BackColor = Color.Green;
                        textBox_Connect.ForeColor = Color.Black;
                        textBox_Connect.Font = new Font("Segoe UI", 9, FontStyle.Bold);
                    }
                }
                catch (Exception)
                {
                    MessageBox.Show(comboBox_COM.Text + "COM Port is not found. Please check your COM Port or Cable", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btn_Disconnect_Click(object sender, EventArgs e)
        {
            try
            {
                if (serialPort1.IsOpen)
                {
                    serialPort1.Close();
                    comboBox_COM.Enabled = true;
                    btn_Connect.Enabled = true;
                    btn_Disconnect.Enabled = false;

                    groupBox_Control.Enabled = false;
                    groupBox_CurrentTime.Enabled = false;
                    groupBox_LightTiming.Enabled = false;
                    groupBox_CurrenStatus.Enabled = false;

                    checkBox_GUI.Checked = false;
                    checkBox_Manual.Checked = false;

                    comboBox_Red.Text = "";
                    comboBox_Yellow.Text = "";
                    comboBox_Green.Text = "";
                    label_Status.Text = "";

                    pictureBox_Light.Image = Properties.Resources.none;
                    pictureBox_7Seg.Image = null;

                    textBox_Connect.Text = "Disconnected!";
                    textBox_Connect.BackColor = Color.Red;
                    textBox_Connect.ForeColor = Color.Black;
                    textBox_Connect.Font = new Font("Segoe UI", 9, FontStyle.Bold);                    
                }
                else
                {
                    MessageBox.Show(comboBox_COM.Text + "COM Port is Disconnected.", "Information",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception)
            {
                MessageBox.Show(comboBox_COM.Text + " COM Port is not found. Please check your COM Port or Cable", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void serialPort1_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            string data = serialPort1.ReadExisting();
            if (string.IsNullOrEmpty(data)) return;

            this.BeginInvoke(new Action(() =>
            {
                foreach (char c in data)
                {
                    // 1. Cập nhật ảnh đèn giao thông (r, g, y) 
                    if ("rgyn".Contains(c))
                    {
                        UpdateLightImage(c);
                    }
                    // 2. Cập nhật ảnh LED 7 đoạn (0-9)
                    else if (char.IsDigit(c) || c == 'b')
                    {
                        Update7SegImage(c);
                    }
                    else if ("BOP".Contains(c))
                    {
                        UpdateModeUI(c);
                    }
                }
            }));
        }

        private void UpdateLightImage(char color)
        {
            switch (color)
            {
                case 'r': pictureBox_Light.Image = Properties.Resources.r; break;
                case 'g': pictureBox_Light.Image = Properties.Resources.g; break;
                case 'y': pictureBox_Light.Image = Properties.Resources.y; break;
                case 'n': pictureBox_Light.Image = Properties.Resources.none; break;
            }
        }

        private void Update7SegImage(char number)
        {
            if (number == 'b')
            {
                pictureBox_7Seg.Image = null; // Tắt hiển thị số
            }
            else
            {
                pictureBox_7Seg.Image = (Image)Properties.Resources.ResourceManager.GetObject(number.ToString());
            }
        }

        private void UpdateModeUI(char mode)
        {
            switch (mode)
            {
                case 'B': label_Status.Text = "MODE 1"; break;
                case 'O': label_Status.Text = "MODE 2"; break;
                case 'P': label_Status.Text = "MODE 3"; break;
            }
        }

        private void checkBox_Manual_CheckedChanged(object sender, EventArgs e)
        {
            if (!serialPort1.IsOpen) return;

            if (checkBox_Manual.Checked)
            {
                checkBox_GUI.Checked = false;
                button_Mode1.Enabled = false;
                button_Mode2.Enabled = false;
                button_Mode3.Enabled = false;

                TransmitData = "M";
                serialPort1.Write(TransmitData);
            }
        }

        private void checkBox_GUI_CheckedChanged(object sender, EventArgs e)
        {
            if (!serialPort1.IsOpen) return;

            if (checkBox_GUI.Checked)
            {
                checkBox_Manual.Checked = false;
                button_Mode1.Enabled = true;
                button_Mode2.Enabled = true;
                button_Mode3.Enabled = true;

                TransmitData = "U";
                serialPort1.Write(TransmitData);
            }
        }

        private void button_Mode1_Click(object sender, EventArgs e)
        {
            try
            {
                if (serialPort1.IsOpen)
                {
                    TransmitData = "Q";
                    serialPort1.Write(TransmitData);
                }
                else
                {
                    MessageBox.Show(comboBox_COM.Text + "COM Port is Disconnected. please reconnect to use.", "Information",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch
            {
                MessageBox.Show(comboBox_COM.Text + "The control appear error. Action can not performed.", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button_Mode2_Click(object sender, EventArgs e)
        {
            try
            {
                if (serialPort1.IsOpen)
                {
                    TransmitData = "W";
                    serialPort1.Write(TransmitData);
                }
                else
                {
                    MessageBox.Show(comboBox_COM.Text + "COM Port is Disconnected. please reconnect to use.", "Information",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch
            {
                MessageBox.Show(comboBox_COM.Text + "The control appear error. Action can not performed.", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button_Mode3_Click(object sender, EventArgs e)
        {
            try
            {
                if (serialPort1.IsOpen)
                {
                    TransmitData = "E";
                    serialPort1.Write(TransmitData);
                }
                else
                {
                    MessageBox.Show(comboBox_COM.Text + "COM Port is Disconnected. please reconnect to use.", "Information",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch
            {
                MessageBox.Show(comboBox_COM.Text + "The control appear error. Action can not performed.", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button_SetTime_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(comboBox_Red.Text) || string.IsNullOrEmpty(comboBox_Yellow.Text) ||
                string.IsNullOrEmpty(comboBox_Green.Text))
            {
                MessageBox.Show("Vui lòng chọn thời gian cho cả 3 đèn (0-9).");
                return;
            }

            if (serialPort1.IsOpen)
            {
                // Gửi định dạng: S + Đỏ + Vàng + Xanh + #
                string setTimeFrame = "S" + comboBox_Red.Text + comboBox_Yellow.Text + comboBox_Green.Text + "#";
                MessageBox.Show(comboBox_COM.Text + "The time has been set!", "Information",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
                serialPort1.Write(setTimeFrame);
            }
        }

        private bool ConfirmExit()
        {
            DialogResult answer = MessageBox.Show("Do you want to exit the program?", "Question",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (answer == DialogResult.Yes)
            {
                if (serialPort1.IsOpen)
                    serialPort1.Close();

                return true;
            }

            return false;
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!ConfirmExit())
            {
                e.Cancel = true;
            }
        }

        private void ComboBox_OnlyNumeric_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true; // Chặn ký tự không phải số
                MessageBox.Show("Vui lòng chỉ nhập số!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            ComboBox combo = sender as ComboBox;
            string fullText = combo.Text.Insert(combo.SelectionStart, e.KeyChar.ToString());

            if (!char.IsControl(e.KeyChar)) // Nếu không phải phím Backspace
            {
                int value;
                if (int.TryParse(fullText, out value))
                {
                    if (value < 1 || value > 9)
                    {
                        e.Handled = true; // Chặn nếu nằm ngoài khoảng 1-9
                        MessageBox.Show("Giá trị phải nằm trong khoảng từ 1 đến 9!", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    }
                }
            }
        }
    }
}
