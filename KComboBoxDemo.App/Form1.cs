namespace KComboBoxDemo.App;

using KiroControls;

public partial class Form1 : Form
{
    private readonly KComboBox _comboDropDown;
    private readonly KComboBox _comboDropDownList;

    public Form1()
    {
        InitializeComponent();

        Text = "KComboBox Demo";

        _comboDropDown = new KComboBox
        {
            Location = new Point(20, 20),
            Size = new Size(320, 35),
            DropDownStyle = KComboBoxDropDownStyle.DropDown,
            Font = new Font("Î¢ÈíÑÅºÚ", 20),
            ItemHeight = 20
        };

        _comboDropDownList = new KComboBox
        {
            Location = new Point(20, 64),
            Size = new Size(320, 35),
            DropDownStyle = KComboBoxDropDownStyle.DropDownList,
            Font = new Font("Î¢ÈíÑÅºÚ", 20),
            ItemHeight = 20
        };

        object[] items =
        {
            "Apple",
            "Banana",
            "Cherry",
            "Durian",
            "Elderberry",
            "Fig",
            "Grape",
            "Honeydew",
            "Indian Fig",
            "Jackfruit",
            "Kiwi",
            "Lemon",
            "Mango",
            "Nectarine",
            "Orange",
            "Papaya",
            "Quince",
            "Raspberry",
            "Strawberry",
            "Tangerine",
            "Ugli Fruit",
            "Watermelon"
        };

        _comboDropDown.Items.AddRange(items);
        _comboDropDownList.Items.AddRange(items);
        _comboDropDown.SelectedIndex = 2;
        _comboDropDownList.SelectedIndex = 2;

        Controls.Add(_comboDropDown);
        Controls.Add(_comboDropDownList);

        BuildSettingsPanel();
    }

    private void BuildSettingsPanel()
    {
        var group = new GroupBox
        {
            Text = "Settings",
            Location = new Point(20, 112),
            Size = new Size(760, 300)
        };

        var lblButtonWidth = new Label { Text = "DropDownButtonWidth", AutoSize = true, Location = new Point(16, 32) };
        var nudButtonWidth = new NumericUpDown { Location = new Point(180, 28), Width = 80, Minimum = 18, Maximum = 200, Value = _comboDropDown.DropDownButtonWidth };

        var lblArrowW = new Label { Text = "Arrow Width", AutoSize = true, Location = new Point(16, 64) };
        var nudArrowW = new NumericUpDown { Location = new Point(180, 60), Width = 80, Minimum = 4, Maximum = 60, Value = _comboDropDown.DropDownArrowSize.Width };

        var lblArrowH = new Label { Text = "Arrow Height", AutoSize = true, Location = new Point(16, 96) };
        var nudArrowH = new NumericUpDown { Location = new Point(180, 92), Width = 80, Minimum = 3, Maximum = 60, Value = _comboDropDown.DropDownArrowSize.Height };

        var lblScrollWidth = new Label { Text = "DropDownScrollBarWidth", AutoSize = true, Location = new Point(16, 128) };
        var nudScrollWidth = new NumericUpDown { Location = new Point(180, 124), Width = 80, Minimum = 10, Maximum = 60, Value = _comboDropDown.DropDownScrollBarWidth };

        var chkSorted = new CheckBox { Text = "Sorted", AutoSize = true, Location = new Point(16, 168), Checked = _comboDropDown.Sorted };
        var chkFocusCues = new CheckBox { Text = "ShowFocusCues", AutoSize = true, Location = new Point(100, 168), Checked = _comboDropDown.ShowFocusCues };

        var btnColor1 = new Button { Text = "Pick BorderHot", Location = new Point(16, 210), Width = 120 };
        var btnColor2 = new Button { Text = "Pick Selected", Location = new Point(144, 210), Width = 120 };

        nudButtonWidth.ValueChanged += (_, __) =>
        {
            _comboDropDown.DropDownButtonWidth = (int)nudButtonWidth.Value;
            _comboDropDownList.DropDownButtonWidth = (int)nudButtonWidth.Value;
        };

        void ApplyArrowSize()
        {
            var s = new Size((int)nudArrowW.Value, (int)nudArrowH.Value);
            _comboDropDown.DropDownArrowSize = s;
            _comboDropDownList.DropDownArrowSize = s;
        }

        nudArrowW.ValueChanged += (_, __) => ApplyArrowSize();
        nudArrowH.ValueChanged += (_, __) => ApplyArrowSize();

        nudScrollWidth.ValueChanged += (_, __) =>
        {
            int w = (int)nudScrollWidth.Value;
            _comboDropDown.DropDownScrollBarWidth = w;
            _comboDropDownList.DropDownScrollBarWidth = w;
        };

        chkSorted.CheckedChanged += (_, __) =>
        {
            _comboDropDown.Sorted = chkSorted.Checked;
            _comboDropDownList.Sorted = chkSorted.Checked;
        };

        chkFocusCues.CheckedChanged += (_, __) =>
        {
            _comboDropDown.ShowFocusCues = chkFocusCues.Checked;
            _comboDropDownList.ShowFocusCues = chkFocusCues.Checked;
        };

        btnColor1.Click += (_, __) =>
        {
            using var cd = new ColorDialog { Color = _comboDropDown.Colors.BorderHot };
            if (cd.ShowDialog(this) != DialogResult.OK)
                return;

            _comboDropDown.Colors.BorderHot = cd.Color;
            _comboDropDownList.Colors.BorderHot = cd.Color;
            _comboDropDown.Invalidate();
            _comboDropDownList.Invalidate();
        };

        btnColor2.Click += (_, __) =>
        {
            using var cd = new ColorDialog { Color = _comboDropDown.Colors.DropDownItemSelected };
            if (cd.ShowDialog(this) != DialogResult.OK)
                return;

            _comboDropDown.Colors.DropDownItemSelected = cd.Color;
            _comboDropDown.Colors.SelectionBackground = cd.Color;
            _comboDropDownList.Colors.DropDownItemSelected = cd.Color;
            _comboDropDownList.Colors.SelectionBackground = cd.Color;

            _comboDropDown.Invalidate();
            _comboDropDownList.Invalidate();
        };

        group.Controls.Add(lblButtonWidth);
        group.Controls.Add(nudButtonWidth);
        group.Controls.Add(lblArrowW);
        group.Controls.Add(nudArrowW);
        group.Controls.Add(lblArrowH);
        group.Controls.Add(nudArrowH);
        group.Controls.Add(lblScrollWidth);
        group.Controls.Add(nudScrollWidth);
        group.Controls.Add(chkSorted);
        group.Controls.Add(chkFocusCues);
        group.Controls.Add(btnColor1);
        group.Controls.Add(btnColor2);

        Controls.Add(group);
    }
}
