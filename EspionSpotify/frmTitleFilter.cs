using System;
using System.Drawing;
using System.Windows.Forms;
using EspionSpotify.Enums;
using EspionSpotify.Models;
using EspionSpotify.Properties;

namespace EspionSpotify
{
    /// <summary>
    /// Lightweight modal editor for the user-defined title-match expression
    /// plus grouped-continuous-recording settings (capture-based merge,
    /// numeric range).
    /// </summary>
    internal sealed class FrmTitleFilter : Form
    {
        private const string DefaultDieDreiPattern = @"^(\d{1,4}\s*[A-Za-z]?)\s*-\s*(.+?)\s*-\s*Teil\s*\d+";

        private readonly UserSettings _userSettings;
        private ComboBox _cbMode;
        private TextBox _txtExpression;
        private CheckBox _chkIncludeArtist;
        private CheckBox _chkInvert;
        private CheckBox _chkGroup;
        private NumericUpDown _numMin;
        private NumericUpDown _numMax;
        private Label _lblHelp;

        public FrmTitleFilter(UserSettings userSettings)
        {
            _userSettings = userSettings ?? throw new ArgumentNullException(nameof(userSettings));
            BuildUi();
            LoadFromSettings();
            UpdateHelp();
        }

        private void BuildUi()
        {
            Text = "Title filter";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(480, 430);
            BackColor = Color.FromArgb(17, 17, 17);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 9F);

            var lblMode = new Label
            {
                Text = "Match mode:",
                Location = new Point(12, 15),
                Size = new Size(120, 23),
                TextAlign = ContentAlignment.MiddleLeft
            };
            _cbMode = new ComboBox
            {
                Location = new Point(138, 12),
                Size = new Size(320, 23),
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(34, 34, 34),
                ForeColor = Color.White
            };
            _cbMode.Items.AddRange(new object[]
            {
                "Off — record everything (default)",
                "Contains — plain substring (case-insensitive)",
                "Wildcard — supports * and ?",
                "Regex — .NET regular expression"
            });
            _cbMode.SelectedIndexChanged += (s, e) => UpdateHelp();

            var lblExpr = new Label
            {
                Text = "Expression:",
                Location = new Point(12, 50),
                Size = new Size(120, 23),
                TextAlign = ContentAlignment.MiddleLeft
            };
            _txtExpression = new TextBox
            {
                Location = new Point(138, 48),
                Size = new Size(320, 23),
                BackColor = Color.FromArgb(34, 34, 34),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            _chkIncludeArtist = new CheckBox
            {
                Text = "Match against \"Artist - Title\" (otherwise title only)",
                Location = new Point(138, 82),
                Size = new Size(320, 23),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _chkInvert = new CheckBox
            {
                Text = "Invert — SKIP matches instead of recording them",
                Location = new Point(138, 108),
                Size = new Size(320, 23),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _chkGroup = new CheckBox
            {
                Text = "Group consecutive matches (same 1st capture) into ONE file",
                Location = new Point(138, 138),
                Size = new Size(320, 23),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            var lblRange = new Label
            {
                Text = "Number range:",
                Location = new Point(12, 170),
                Size = new Size(120, 23),
                TextAlign = ContentAlignment.MiddleLeft
            };
            _numMin = new NumericUpDown
            {
                Location = new Point(138, 168),
                Size = new Size(70, 23),
                Minimum = 0,
                Maximum = 99999,
                BackColor = Color.FromArgb(34, 34, 34),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            var lblTo = new Label
            {
                Text = "to",
                Location = new Point(215, 170),
                Size = new Size(20, 23),
                TextAlign = ContentAlignment.MiddleCenter
            };
            _numMax = new NumericUpDown
            {
                Location = new Point(240, 168),
                Size = new Size(70, 23),
                Minimum = 0,
                Maximum = 99999,
                BackColor = Color.FromArgb(34, 34, 34),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            var lblRangeHint = new Label
            {
                Text = "(0/0 = no range)",
                Location = new Point(316, 170),
                Size = new Size(140, 23),
                ForeColor = Color.Silver,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var btnDieDrei = new Button
            {
                Text = "Preset: Die drei ??? (001–300)",
                Location = new Point(138, 200),
                Size = new Size(320, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(34, 34, 34),
                ForeColor = Color.White
            };
            btnDieDrei.Click += (s, e) =>
            {
                _cbMode.SelectedIndex = (int) TitleMatchMode.Regex;
                _txtExpression.Text = DefaultDieDreiPattern;
                _chkIncludeArtist.Checked = false;
                _chkInvert.Checked = false;
                _chkGroup.Checked = true;
                _numMin.Value = 1;
                _numMax.Value = 300;
                UpdateHelp();
            };

            _lblHelp = new Label
            {
                Location = new Point(12, 240),
                Size = new Size(456, 130),
                ForeColor = Color.Silver,
                Text = string.Empty
            };

            var btnOk = new Button
            {
                Text = "OK",
                DialogResult = DialogResult.OK,
                Location = new Point(302, 390),
                Size = new Size(75, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(34, 34, 34),
                ForeColor = Color.White
            };
            btnOk.Click += OnOk;

            var btnCancel = new Button
            {
                Text = "Cancel",
                DialogResult = DialogResult.Cancel,
                Location = new Point(383, 390),
                Size = new Size(75, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(34, 34, 34),
                ForeColor = Color.White
            };

            Controls.AddRange(new Control[]
            {
                lblMode, _cbMode,
                lblExpr, _txtExpression,
                _chkIncludeArtist, _chkInvert, _chkGroup,
                lblRange, _numMin, lblTo, _numMax, lblRangeHint,
                btnDieDrei,
                _lblHelp,
                btnOk, btnCancel
            });

            AcceptButton = btnOk;
            CancelButton = btnCancel;
        }

        private void LoadFromSettings()
        {
            var modeIdx = (int) _userSettings.TitleMatchMode;
            if (modeIdx < 0 || modeIdx >= _cbMode.Items.Count) modeIdx = 0;
            _cbMode.SelectedIndex = modeIdx;
            _txtExpression.Text = _userSettings.TitleMatchExpression ?? string.Empty;
            _chkIncludeArtist.Checked = _userSettings.TitleMatchIncludeArtist;
            _chkInvert.Checked = _userSettings.TitleMatchInvert;
            _chkGroup.Checked = _userSettings.TitleMatchGroupByCapture;
            _numMin.Value = _userSettings.TitleMatchNumberMin ?? 0;
            _numMax.Value = _userSettings.TitleMatchNumberMax ?? 0;
        }

        private void UpdateHelp()
        {
            switch ((TitleMatchMode) _cbMode.SelectedIndex)
            {
                case TitleMatchMode.None:
                    _lblHelp.Text = "Filter is disabled — every normally-playing track is captured.";
                    break;
                case TitleMatchMode.Contains:
                    _lblHelp.Text = "Example:  Remix\nOnly tracks whose title (or \"Artist - Title\") contains this text are recorded.";
                    break;
                case TitleMatchMode.Wildcard:
                    _lblHelp.Text = "Example:  001 - *Teil*\n\"*\" matches any characters, \"?\" matches one character.\nUse \"Group consecutive matches\" to merge same-numbered parts into one file.";
                    break;
                case TitleMatchMode.Regex:
                    _lblHelp.Text =
                        "Example:  ^(\\d{1,4}\\s*[A-Za-z]?)\\s*-\\s*(.+?)\\s*-\\s*Teil\\s*\\d+\n" +
                        "Group 1 = key  (e.g. \"001\", \"0026\", \"100 B\").  Group 2 = clean title.\n" +
                        "Leading zeros are ignored for grouping + range, so \"026\" and \"0026\"\n" +
                        "are treated as episode 26 and merge with their neighbours.\n" +
                        "With \"Group consecutive\" on, consecutive tracks sharing the same key are\n" +
                        "merged into ONE file; when the key changes a new file starts.\n" +
                        "The saved file is named \"{key} - {clean title}\" (Teil suffix stripped).\n" +
                        "Number range (if both > 0) restricts the numeric part of the key.";
                    break;
            }
        }

        private void OnOk(object sender, EventArgs e)
        {
            var mode = (TitleMatchMode) _cbMode.SelectedIndex;
            var expr = _txtExpression.Text ?? string.Empty;
            var includeArtist = _chkIncludeArtist.Checked;
            var invert = _chkInvert.Checked;
            var group = _chkGroup.Checked;
            int? minN = _numMin.Value > 0 ? (int?) _numMin.Value : null;
            int? maxN = _numMax.Value > 0 ? (int?) _numMax.Value : null;

            _userSettings.TitleMatchMode = mode;
            _userSettings.TitleMatchExpression = expr;
            _userSettings.TitleMatchIncludeArtist = includeArtist;
            _userSettings.TitleMatchInvert = invert;
            _userSettings.TitleMatchGroupByCapture = group;
            _userSettings.TitleMatchNumberMin = minN;
            _userSettings.TitleMatchNumberMax = maxN;

            Settings.Default.advanced_title_match_mode = (int) mode;
            Settings.Default.advanced_title_match_expression = expr;
            Settings.Default.advanced_title_match_include_artist = includeArtist;
            Settings.Default.advanced_title_match_invert = invert;
            Settings.Default.advanced_title_match_group_by_capture = group;
            Settings.Default.advanced_title_match_number_min = minN ?? -1;
            Settings.Default.advanced_title_match_number_max = maxN ?? -1;
            Settings.Default.Save();
        }
    }
}
