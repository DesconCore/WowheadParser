/*
 * * Created by Traesh for AshamaneProject (https://github.com/AshamaneProject)
 */
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using WowHeadParser.Entities;

namespace WowHeadParser
{
    public partial class MainWindow : Form
    {
        public enum LocaleConstant
        {
            enUS = 0,
            koKR = 1,
            frFR = 2,
            deDE = 3,
            zhCN = 4,
            zhTW = 5,
            esES = 6,
            esMX = 7,
            ruRU = 8,
            ptBR = 9,
            itIT = 10,
        };

        public MainWindow()
        {
            InitializeComponent();
            ReplaceProgressBarWithDarkOne();
            ApplyWowheadTheme();

            // Wowhead icon in the window title bar / taskbar (the exe icon
            // itself comes from ApplicationIcon in the project file).
            try
            {
                using (Stream iconStream = Assembly.GetExecutingAssembly()
                    .GetManifestResourceStream("WowHeadParser.wowhead.ico"))
                {
                    if (iconStream != null)
                        this.Icon = new Icon(iconStream);
                }
            }
            catch
            {
                // Keep the default icon if the embedded one cannot load.
            }

            comboBoxChoice.Items.Add("Single");
            comboBoxChoice.Items.Add("Range");
            comboBoxChoice.Items.Add("Zone");

            comboBoxEntity.Items.Add("Creature");
            comboBoxEntity.Items.Add("Gameobject");
            comboBoxEntity.Items.Add("Item");
            comboBoxEntity.Items.Add("Quest");
            comboBoxEntity.Items.Add("Zone");

            comboBoxLocale.Items.Add("www");
            comboBoxLocale.Items.Add("fr");
            comboBoxLocale.Items.Add("es");
            comboBoxLocale.Items.Add("de");
            comboBoxLocale.Items.Add("it");
            comboBoxLocale.Items.Add("pt");
            comboBoxLocale.Items.Add("ru");

            comboBoxChoice.SelectedIndex = 0;

            comboBoxVersion.Items.Add("3.3.5.12340");
            comboBoxVersion.SelectedIndex = 0;

            HideToTextbox(true);
            HideDataGroups(true);

            ids = new List<String>();
            currentId = 0;
        }



        // The stock ProgressBar ignores BackColor under visual styles and
        // renders as a big white bar on the dark theme, so swap it for an
        // owner-drawn one in the same place.
        private void ReplaceProgressBarWithDarkOne()
        {
            DarkProgressBar dark = new DarkProgressBar();
            dark.Name = progressBar1.Name;
            dark.Location = progressBar1.Location;
            dark.Size = progressBar1.Size;
            dark.Anchor = progressBar1.Anchor;
            dark.Minimum = progressBar1.Minimum;
            dark.Maximum = progressBar1.Maximum;
            dark.Value = progressBar1.Value;
            Control parent = progressBar1.Parent;
            int index = parent.Controls.GetChildIndex(progressBar1);
            parent.Controls.Remove(progressBar1);
            progressBar1.Dispose();
            progressBar1 = dark;
            parent.Controls.Add(progressBar1);
            parent.Controls.SetChildIndex(progressBar1, index);
        }

        // Wowhead-style dark background/theme for the whole window:
        // near-black background, dark panels, light text, gold accents
        // and the Wowhead red on the parse button / top strip.
        private void ApplyWowheadTheme()
        {
            DoubleBuffered = true;
            BackColor = Color.FromArgb(34, 34, 34);
            ForeColor = Color.FromArgb(221, 221, 221);

            ApplyWowheadThemeToControls(Controls, BackColor);

            parseBtn.BackColor = Color.FromArgb(163, 26, 25);
            parseBtn.ForeColor = Color.White;
            parseBtn.FlatStyle = FlatStyle.Flat;
            parseBtn.FlatAppearance.BorderColor = Color.FromArgb(122, 31, 31);
            parseBtn.FlatAppearance.MouseOverBackColor = Color.FromArgb(184, 38, 36);
            parseBtn.FlatAppearance.MouseDownBackColor = Color.FromArgb(128, 20, 19);
            parseBtn.FlatAppearance.BorderSize = 1;
            parseBtn.Font = new Font(parseBtn.Font, FontStyle.Bold);
            parseBtn.Cursor = Cursors.Hand;

            ProgressBarValue.ForeColor = Color.FromArgb(255, 209, 0);
            timeLeftLabel.ForeColor = Color.FromArgb(255, 209, 0);
        }

        private void ApplyWowheadThemeToControls(Control.ControlCollection controls, Color parentBackColor)
        {
            foreach (Control control in controls)
            {
                if (control is GroupBox)
                {
                    control.BackColor = Color.FromArgb(43, 43, 43);
                    control.ForeColor = Color.FromArgb(255, 209, 0);
                }
                else if (control is CheckedListBox || control is ListBox)
                {
                    control.BackColor = Color.FromArgb(34, 34, 34);
                    control.ForeColor = Color.FromArgb(221, 221, 221);
                    ((ListBox)control).BorderStyle = BorderStyle.FixedSingle;
                }
                else if (control is ComboBox)
                {
                    ComboBox combo = (ComboBox)control;
                    combo.BackColor = Color.FromArgb(51, 51, 51);
                    combo.ForeColor = Color.FromArgb(255, 255, 255);
                    combo.FlatStyle = FlatStyle.Flat;
                    // DropDownList stops the focused combo from showing
                    // its text selected in the default Windows blue.
                    combo.DropDownStyle = ComboBoxStyle.DropDownList;
                }
                else if (control is TextBox)
                {
                    TextBox textBox = (TextBox)control;
                    textBox.BackColor = Color.FromArgb(34, 34, 34);
                    textBox.ForeColor = Color.FromArgb(255, 255, 255);
                    textBox.BorderStyle = BorderStyle.FixedSingle;
                }
                else if (control is Button)
                {
                    Button button = (Button)control;
                    button.BackColor = Color.FromArgb(51, 51, 51);
                    button.ForeColor = Color.FromArgb(255, 255, 255);
                    button.FlatStyle = FlatStyle.Flat;
                    button.FlatAppearance.BorderColor = Color.FromArgb(85, 85, 85);
                }
                else if (control is Label)
                {
                    control.BackColor = parentBackColor;
                    control.ForeColor = Color.FromArgb(221, 221, 221);
                }
                else if (control is ProgressBar)
                {
                    control.BackColor = Color.FromArgb(34, 34, 34);
                    control.ForeColor = Color.FromArgb(255, 209, 0);
                }
                else
                {
                    control.BackColor = Color.FromArgb(34, 34, 34);
                    control.ForeColor = Color.FromArgb(221, 221, 221);
                }

                if (control.HasChildren)
                    ApplyWowheadThemeToControls(control.Controls, control.BackColor);
            }
        }

        // Dark vertical gradient with the Wowhead red strip on top.
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (System.Drawing.Drawing2D.LinearGradientBrush brush =
                new System.Drawing.Drawing2D.LinearGradientBrush(
                    ClientRectangle,
                    Color.FromArgb(48, 48, 48),
                    Color.FromArgb(30, 30, 30),
                    System.Drawing.Drawing2D.LinearGradientMode.Vertical))
            {
                e.Graphics.FillRectangle(brush, ClientRectangle);
            }

            using (SolidBrush strip = new SolidBrush(Color.FromArgb(122, 31, 31)))
                e.Graphics.FillRectangle(strip, 0, 0, ClientRectangle.Width, 2);
        }

        private void MainWindow_Load(object sender, EventArgs e)
        {
            for (int i = 0; i < comboBoxLocale.Items.Count; ++i)
                if (Properties.Settings.Default.wowheadLocale == (String)comboBoxLocale.Items[i])
                    comboBoxLocale.SelectedIndex = i;
        }

        private void parseBtn_Click(object sender, EventArgs e)
        {
            String selectedLocale = comboBoxLocale.Items[comboBoxLocale.SelectedIndex].ToString();
            String selectedVersion = comboBoxVersion.Items[comboBoxVersion.SelectedIndex].ToString();
            Properties.Settings.Default.wowheadLocale = selectedLocale;
            Properties.Settings.Default.selectedEntity = comboBoxEntity.SelectedIndex;
            Properties.Settings.Default.version = selectedVersion;
            Entity.ReloadWowheadBaseUrl();
            UpdateCheckboxSettings(); // Must be done before Properties.Settings.Default.Save

            switch (selectedLocale)
            {
                case "www": Properties.Settings.Default.localIndex = (int)LocaleConstant.enUS; break;
                case "fr": Properties.Settings.Default.localIndex = (int)LocaleConstant.frFR; break;
                case "es": Properties.Settings.Default.localIndex = (int)LocaleConstant.esES; break;
                case "de": Properties.Settings.Default.localIndex = (int)LocaleConstant.deDE; break;
                case "it": Properties.Settings.Default.localIndex = (int)LocaleConstant.itIT; break;
                case "pt": Properties.Settings.Default.localIndex = (int)LocaleConstant.ptBR; break;
                case "ru": Properties.Settings.Default.localIndex = (int)LocaleConstant.ruRU; break;
                default: Properties.Settings.Default.localIndex = (int)LocaleConstant.frFR; break;
            }

            Properties.Settings.Default.Save();

            ids = new List<String>(textBoxFrom.Text.Split(' '));
            m_optionName = "_" + comboBoxEntity.Items[comboBoxEntity.SelectedIndex].ToString();
            m_fileName = Tools.GetFileNameForCurrentTime(m_optionName);
            if (StartParsing())
                SetStartButtonEnableState(false);
            else
                SetStartButtonEnableState(true);
         
        }

        public bool StartParsing()
        {
            Boolean success = false;
            setProgressBar(0);
            if (comboBoxEntity.SelectedIndex < 0)
            {
                System.Windows.Forms.MessageBox.Show("Not implemented.", "Error!");
                return success;
            }

            switch (comboBoxChoice.SelectedIndex)
            {
                case 0:
                {
                    int firstId = Int32.Parse(ids[currentId]);

                    Range range = new Range(this, m_fileName, m_optionName);
                    success = range.StartParsing(firstId, firstId);

                    break;
                }
                case 1:
                {
                    int firstId = Int32.Parse(textBoxFrom.Text);
                    int lastId = Int32.Parse(textBoxTo.Text);

                    Range range = new Range(this, m_fileName, m_optionName);
                    success = range.StartParsing(firstId, lastId);

                    break;
                }
                case 2:
                {
                    Zone zone = new Zone(this, m_optionName, m_fileName);
                    success = zone.StartParsing(ids[currentId]);

                    break;
                }
            }

            return success;
        }

        public void SetStartButtonEnableState(bool state)
        {
            parseBtn.Enabled = state;
        }

        public void setProgressBar(int progress)
        {
            if (progress < 0)
                progress = 0;

            this.progressBar1.Value = progress;
            this.progressBar1.Invalidate();
            this.ProgressBarValue.Text = progress + "%";
        }

        public void SetTimeLeft(int seconds)
        {
            int hours = seconds / 3600;
            seconds %= 3600;

            int minutes = seconds / 60;
            seconds %= 60;

            timeLeftLabel.Text = hours.ToString("00") + "h" + minutes.ToString("00") + "m" + seconds.ToString("00") + "s";
        }

        public void SetWorkDone()
        {
            if (ids.Count > ++currentId)
            {
                StartParsing();

                setProgressBar(100);
                timeLeftLabel.Text = "Finished (" + (currentId + 1) + "/" + ids.Count + ")";
            }
            else
            {
                setProgressBar(100);
                timeLeftLabel.Text = "Finished";
                SetStartButtonEnableState(true);
                if (!String.IsNullOrEmpty(m_fileName))
                    MessageBox.Show("SQL saved to:\r\n" + m_fileName, "WowHeadParser");
                currentId = 0;
                if (m_zeroPercentLootChance)
                {
                    m_zeroPercentLootChance = false;
                    ShowZeroPercentPopup();
                }               
            }
        }

        private void comboBoxChoice_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBoxChoice.SelectedIndex == 1)
            {
                labelFrom.Text = "Start:";
                HideToTextbox(false);
            }
                
            else
            {
                labelFrom.Text = "ID:";
                HideToTextbox(true);
            }  
        }

        private void HideToTextbox(bool hide)
        {
            if (hide)
            {
                textBoxTo.Hide();
                labelTo.Hide();
            }
            else
            {
                textBoxTo.Show();
                labelTo.Show();
            }
        }

        private void HideDataGroups(bool hide)
        {
            if (hide)
            {
                leftDataGroup.Hide();
                rightDataGroup.Hide();
            }
            else
            {
                leftDataGroup.Show();
                rightDataGroup.Show();
            }
        }


        private void comboBoxEntity_SelectedIndexChanged(object sender, EventArgs e)
        {
            leftListView.Clear();
            rightListView.Clear();
            HideDataGroups(true);
            comboBoxChoice.Enabled = true;

            switch (comboBoxEntity.SelectedIndex)
            {
                // Creature
                case 0:
                {
                    HideDataGroups(false);
                    leftDataGroup.Text = "Data";
                    leftListView.Items.Add("is dungeon/raid boss");
                    leftListView.Items.Add("locale");
                    leftListView.Items.Add("money");
                    leftListView.Items.Add("simple faction");
                    leftListView.Items.Add("template");
                    rightDataGroup.Text = "Extra";
                    rightListView.Items.Add("loot");
                    rightListView.Items.Add("pickpocketing");
                    rightListView.Items.Add("quest starter");
                    rightListView.Items.Add("quest ender");
                    rightListView.Items.Add("skinning");
                    rightListView.Items.Add("trainer");
                    rightListView.Items.Add("vendor");
                    break;
                }
                // Gameobject
                case 1:
                {
                    leftDataGroup.Show();
                    leftDataGroup.Text = "Data";
                    leftListView.Items.Add("herbalism");
                    leftListView.Items.Add("locale");
                    leftListView.Items.Add("loot");
                    leftListView.Items.Add("mining");
                    break;
                }
                // Item
                case 2:
                {
                    leftDataGroup.Show();
                    leftDataGroup.Text = "Data";
                    leftListView.Items.Add("create item");
                    leftListView.Items.Add("dropped by");
                    leftListView.Items.Add("sold by");
                    leftListView.Items.Add("locale");
                    leftListView.Items.Add("loot");
                    break;
                }
                // Quest
                case 3:
                {
                    leftDataGroup.Show();
                    leftDataGroup.Text = "Data";
                    leftListView.Items.Add("class");
                    leftListView.Items.Add("serie");
                    leftListView.Items.Add("starter/ender");
                    leftListView.Items.Add("team");
                    break;
                }
                // Zone
                case 4:
                {
                    leftDataGroup.Show();
                    leftDataGroup.Text = "Data";
                    leftListView.Items.Add("Fishing");
                    break;
                }
            }
        }

        public void UpdateCheckboxSettings()
        {
            if (Properties.Settings.Default.checkedList == null)
                Properties.Settings.Default.checkedList = new System.Collections.Specialized.StringCollection();
            else
                Properties.Settings.Default.checkedList.Clear();

            for (int i = 0; i < leftListView.Items.Count; ++i)
                if (leftListView.Items[i].Checked)
                    Properties.Settings.Default.checkedList.Add(leftListView.Items[i].Text);

            for (int i = 0; i < rightListView.Items.Count; ++i)
                if (rightListView.Items[i].Checked)
                    Properties.Settings.Default.checkedList.Add(rightListView.Items[i].Text);
        }

        public Entity CreateNeededEntity(int id = 0)
        {
            switch (Properties.Settings.Default.selectedEntity)
            {
                case 0: return new Creature(id);
                case 1: return new Gameobject(id);
                case 2: return new Item(id);
                case 3: return new Quest(id);
                case 4: return new ZoneEntity(id);
            }

            return null;
        }

        public void ShowZeroPercentPopup()
        {
            string message = "Wowhead does not have a drop percentage for one or more items dropped by this creature.\r\n\r\nPlease fill the chance in manually as it was set to 0.";
            string caption = "Creature Loot - Warning!";
            MessageBoxButtons buttons = MessageBoxButtons.OK;
            MessageBoxIcon icon = MessageBoxIcon.Warning;
            MessageBox.Show(message, caption, buttons, icon);
        }

        public static bool m_zeroPercentLootChance;
        private int currentId;
        private List<String> ids;
        private String m_fileName;
        private String m_optionName;

        public void CheckParsable()
        {
            Boolean options = false;
            for (int i = 0; i < leftListView.Items.Count; ++i)
                if (leftListView.Items[i].Checked)
                    options = true;

            for (int i = 0; i < rightListView.Items.Count; ++i)
                if (rightListView.Items[i].Checked)
                    options = true;

            if (options && !String.IsNullOrEmpty(textBoxFrom.Text) && (comboBoxChoice.SelectedIndex == 0 || comboBoxChoice.SelectedIndex == 2))
                parseBtn.Enabled = true;
            else if (options && !String.IsNullOrEmpty(textBoxFrom.Text) && !String.IsNullOrEmpty(textBoxTo.Text) && comboBoxChoice.SelectedIndex == 1)
                parseBtn.Enabled = true;
            else
                parseBtn.Enabled = false;
        }

        private void leftListView_ItemChecked(object sender, ItemCheckedEventArgs e)
        {
            CheckParsable();
        }

        private void rightListView_ItemChecked(object sender, ItemCheckedEventArgs e)
        {
            CheckParsable();
        }

        private void textBoxFrom_TextChanged(object sender, EventArgs e)
        {
            CheckParsable();
        }

        private void textBoxTo_TextChanged(object sender, EventArgs e)
        {
            CheckParsable();
        }
    }

    // Owner-drawn progress bar matching the dark theme: dark track,
    // gold fill and a thin border instead of the white stock bar.
    public class DarkProgressBar : ProgressBar
    {
        public DarkProgressBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle rect = ClientRectangle;
            using (SolidBrush track = new SolidBrush(Color.FromArgb(34, 34, 34)))
                e.Graphics.FillRectangle(track, rect);

            int range = Maximum - Minimum;
            if (range > 0 && Value > Minimum)
            {
                int fillWidth = (int)((rect.Width - 2) * (Value - Minimum) / (double)range);
                if (fillWidth > 0)
                {
                    Rectangle fill = new Rectangle(rect.X + 1, rect.Y + 1, fillWidth, rect.Height - 2);
                    using (System.Drawing.Drawing2D.LinearGradientBrush brush =
                        new System.Drawing.Drawing2D.LinearGradientBrush(
                            fill,
                            Color.FromArgb(255, 209, 0),
                            Color.FromArgb(184, 38, 36),
                            System.Drawing.Drawing2D.LinearGradientMode.Horizontal))
                        e.Graphics.FillRectangle(brush, fill);
                }
            }

            using (Pen border = new Pen(Color.FromArgb(85, 85, 85)))
                e.Graphics.DrawRectangle(border, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
        }
    }
}
