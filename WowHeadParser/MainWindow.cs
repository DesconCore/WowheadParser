/*
 * * Created by Traesh for AshamaneProject (https://github.com/AshamaneProject)
 */
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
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
            m_parseButtonText = parseBtn.Text;

            // Restore the entity and the options checked last time, so
            // reopening the program does not mean ticking boxes again.
            int savedEntity = Properties.Settings.Default.selectedEntity;
            if (savedEntity < 0 || savedEntity >= comboBoxEntity.Items.Count)
                savedEntity = 0;
            comboBoxEntity.SelectedIndex = savedEntity;
            RestoreCheckedOptions();

            ToolTip tips = new ToolTip();
            tips.SetToolTip(textBoxFrom,
                "One ID, several IDs (3, 5, 9), a range (3-10) or a pasted Wowhead URL");
            tips.SetToolTip(leftListView, "Ctrl+A: check all   Ctrl+D: uncheck all");
            tips.SetToolTip(rightListView, "Ctrl+A: check all   Ctrl+D: uncheck all");
            leftListView.KeyDown += OptionsListKeyDown;
            rightListView.KeyDown += OptionsListKeyDown;
            CheckParsable();
            this.Text = "Wowhead Parser v" + UpdateChecker.CurrentVersion;
        }

        private void MainWindow_Load(object sender, EventArgs e)
        {
            comboBoxLocale.SelectedIndex = 0;
            for (int i = 0; i < comboBoxLocale.Items.Count; ++i)
                if (Properties.Settings.Default.wowheadLocale == (String)comboBoxLocale.Items[i])
                    comboBoxLocale.SelectedIndex = i;

            // Fire and forget: the check runs in the background and
            // only speaks up when a newer release exists.
            CheckForUpdateAsync();
        }

        private async void CheckForUpdateAsync()
        {
            UpdateChecker.UpdateInfo update =
                await UpdateChecker.CheckForUpdateAsync();
            if (update == null || IsDisposed)
                return;
            if (m_isParsing)
            {
                // Do not interrupt a parse with a popup; the prompt
                // is shown when parsing finishes instead.
                m_pendingUpdate = update;
                return;
            }
            UpdateChecker.ShowUpdatePrompt(update);
        }

        private void parseBtn_Click(object sender, EventArgs e)
        {
            // While parsing, the same button is the Stop button: the
            // entity being fetched finishes, the rest is skipped.
            if (m_isParsing)
            {
                m_cancelRequested = true;
                if (m_currentRange != null)
                    m_currentRange.Cancel();
                if (m_currentZone != null)
                    m_currentZone.Cancel();
                parseBtn.Enabled = false;
                parseBtn.Text = "Stopping...";
                return;
            }

            List<String> parsedIds = ExtractIds(textBoxFrom.Text);
            if (parsedIds.Count == 0)
            {
                MessageBox.Show("Enter at least one numeric ID, several IDs (3, 5, 9), " +
                    "a range (3-10) or paste a Wowhead URL.", "WowHeadParser");
                return;
            }
            if (comboBoxChoice.SelectedIndex == 1 && ExtractIds(textBoxTo.Text).Count == 0)
            {
                MessageBox.Show("Enter the last ID of the range.", "WowHeadParser");
                return;
            }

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

            ids = parsedIds;
            currentId = 0;
            m_cancelRequested = false;
            m_optionName = "_" + comboBoxEntity.Items[comboBoxEntity.SelectedIndex].ToString();
            m_fileName = Tools.GetFileNameForCurrentTime(m_optionName);
            Tools.AppendSql(m_fileName,
                "-- Entity: " + comboBoxEntity.Items[comboBoxEntity.SelectedIndex] +
                " | Locale: " + selectedLocale +
                " | Options: " + String.Join(", ", CheckedOptionNames()) + "\r\n");
            m_isParsing = true;
            if (StartParsing())
                SetStartButtonEnableState(false);
            else
            {
                m_isParsing = false;
                SetStartButtonEnableState(true);
            }
         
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

                    m_currentRange = new Range(this, m_fileName, m_optionName);
                    success = m_currentRange.StartParsing(firstId, firstId);

                    break;
                }
                case 1:
                {
                    int firstId = Int32.Parse(ExtractIds(textBoxFrom.Text)[0]);
                    int lastId = Int32.Parse(ExtractIds(textBoxTo.Text)[0]);
                    if (lastId < firstId)
                    {
                        int swap = firstId;
                        firstId = lastId;
                        lastId = swap;
                    }

                    m_currentRange = new Range(this, m_fileName, m_optionName);
                    success = m_currentRange.StartParsing(firstId, lastId);

                    break;
                }
                case 2:
                {
                    m_currentZone = new Zone(this, m_optionName, m_fileName);
                    success = m_currentZone.StartParsing(ids[currentId]);

                    break;
                }
            }

            return success;
        }

        public void SetStartButtonEnableState(bool state)
        {
            if (state)
            {
                m_isParsing = false;
                m_currentRange = null;
                m_currentZone = null;
                parseBtn.Text = m_parseButtonText;
                CheckParsable();
                if (m_pendingUpdate != null)
                {
                    UpdateChecker.UpdateInfo update = m_pendingUpdate;
                    m_pendingUpdate = null;
                    UpdateChecker.ShowUpdatePrompt(update);
                }
            }
            else
            {
                // Parsing: the button stays enabled as Stop.
                parseBtn.Enabled = true;
                parseBtn.Text = "Stop";
            }
        }

        // Accepts "3", "3, 5 9", "3-10" and pasted Wowhead URLs such
        // as https://www.wowhead.com/wotlk/object=2040/mithril-deposit
        // Duplicates are removed, order is kept.
        public static List<String> ExtractIds(String text)
        {
            List<String> result = new List<String>();
            if (String.IsNullOrWhiteSpace(text))
                return result;

            MatchCollection urls = Regex.Matches(text,
                @"(?:npc|item|object|quest|zone)=(\d+)", RegexOptions.IgnoreCase);
            if (urls.Count > 0)
            {
                foreach (Match match in urls)
                    if (!result.Contains(match.Groups[1].Value))
                        result.Add(match.Groups[1].Value);
                return result;
            }

            foreach (String token in Regex.Split(text, @"[\s,;]+"))
            {
                Match range = Regex.Match(token, @"^(\d+)\s*-\s*(\d+)$");
                if (range.Success)
                {
                    int from = Int32.Parse(range.Groups[1].Value);
                    int to = Int32.Parse(range.Groups[2].Value);
                    if (to < from) { int swap = from; from = to; to = swap; }
                    // Safety cap so a typo cannot queue a million pages.
                    if (to - from > 10000)
                        to = from + 10000;
                    for (int id = from; id <= to; ++id)
                        if (!result.Contains(id.ToString()))
                            result.Add(id.ToString());
                    continue;
                }
                if (Regex.IsMatch(token, @"^\d+$") && !result.Contains(token))
                    result.Add(token);
            }
            return result;
        }

        private List<String> CheckedOptionNames()
        {
            List<String> names = new List<String>();
            for (int i = 0; i < leftListView.Items.Count; ++i)
                if (leftListView.Items[i].Checked)
                    names.Add(leftListView.Items[i].Text);
            for (int i = 0; i < rightListView.Items.Count; ++i)
                if (rightListView.Items[i].Checked)
                    names.Add(rightListView.Items[i].Text);
            return names;
        }

        private void RestoreCheckedOptions()
        {
            if (Properties.Settings.Default.checkedList == null)
                return;
            foreach (ListView list in new ListView[] { leftListView, rightListView })
                for (int i = 0; i < list.Items.Count; ++i)
                    if (Properties.Settings.Default.checkedList.Contains(list.Items[i].Text))
                        list.Items[i].Checked = true;
        }

        private void OptionsListKeyDown(object sender, KeyEventArgs e)
        {
            if (!e.Control)
                return;
            ListView list = sender as ListView;
            if (list == null)
                return;
            if (e.KeyCode == Keys.A || e.KeyCode == Keys.D)
            {
                for (int i = 0; i < list.Items.Count; ++i)
                    list.Items[i].Checked = e.KeyCode == Keys.A;
                e.Handled = true;
                e.SuppressKeyPress = true;
                CheckParsable();
            }
        }

        public void setProgressBar(int progress)
        {
            if (progress < 0)
                progress = 0;
            if (progress > 100)
                progress = 100;

            this.progressBar1.Value = progress;
            this.ProgressBarValue.Text = progress + "%";
        }

        public void SetTimeLeft(int seconds)
        {
            if (seconds < 0)
                seconds = 0;
            int hours = seconds / 3600;
            seconds %= 3600;

            int minutes = seconds / 60;
            seconds %= 60;

            timeLeftLabel.Text = hours.ToString("00") + "h" + minutes.ToString("00") + "m" + seconds.ToString("00") + "s";
        }

        public void SetWorkDone()
        {
            if (!m_cancelRequested && ids.Count > ++currentId)
            {
                StartParsing();

                setProgressBar(100);
                timeLeftLabel.Text = "Finished (" + (currentId + 1) + "/" + ids.Count + ")";
            }
            else
            {
                setProgressBar(100);
                timeLeftLabel.Text = "Finished";
                bool wasCancelled = m_cancelRequested;
                m_cancelRequested = false;
                SetStartButtonEnableState(true);
                if (!String.IsNullOrEmpty(m_fileName))
                {
                    DialogResult open = MessageBox.Show(
                        (wasCancelled ? "Stopped. SQL saved to:\r\n" : "SQL saved to:\r\n") +
                        m_fileName + "\r\n\r\nOpen the file now?",
                        "WowHeadParser", MessageBoxButtons.YesNo);
                    if (open == DialogResult.Yes)
                    {
                        try { System.Diagnostics.Process.Start(m_fileName); }
                        catch { /* No .sql association: the path is above. */ }
                    }
                }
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
                    rightListView.Items.Add("objective of");
                    break;
                }
                // Gameobject
                case 1:
                {
                    leftDataGroup.Show();
                    leftDataGroup.Text = "Data";
                    leftListView.Items.Add("template");
                    leftListView.Items.Add("herbalism");
                    leftListView.Items.Add("locale");
                    leftListView.Items.Add("loot");
                    leftListView.Items.Add("mining");
                    leftListView.Items.Add("quest starter");
                    leftListView.Items.Add("quest ender");
                    leftListView.Items.Add("objective of");
                    break;
                }
                // Item
                case 2:
                {
                    leftDataGroup.Show();
                    leftDataGroup.Text = "Data";
                    leftListView.Items.Add("template");
                    leftListView.Items.Add("create item");
                    leftListView.Items.Add("dropped by");
                    leftListView.Items.Add("sold by");
                    leftListView.Items.Add("locale");
                    leftListView.Items.Add("loot");
                    leftListView.Items.Add("contained in");
                    leftListView.Items.Add("disenchanting");
                    leftListView.Items.Add("prospecting");
                    leftListView.Items.Add("milling");
                    leftListView.Items.Add("reward from");
                    leftListView.Items.Add("objective of");
                    break;
                }
                // Quest
                case 3:
                {
                    leftDataGroup.Show();
                    leftDataGroup.Text = "Data";
                    leftListView.Items.Add("template");
                    leftListView.Items.Add("class");
                    leftListView.Items.Add("serie");
                    leftListView.Items.Add("starter/ender");
                    leftListView.Items.Add("team");
                    leftListView.Items.Add("locale");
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
        private bool m_isParsing;
        private bool m_cancelRequested;
        private Range m_currentRange;
        private Zone m_currentZone;
        private String m_parseButtonText;
        private UpdateChecker.UpdateInfo m_pendingUpdate;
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
}
