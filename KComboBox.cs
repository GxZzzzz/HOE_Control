using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace KiroControls
{
    public class KComboBox : Control
    {
        private const int DefaultButtonWidth = 28;
        private static readonly Padding DefaultTextPadding = new Padding(6, 2, 6, 2);

        private readonly KComboBoxObjectCollection _items;

        private string _text = string.Empty;
        private int _selectedIndex = -1;

        private KComboBoxDropDownStyle _dropDownStyle = KComboBoxDropDownStyle.DropDown;

        private bool _buttonHot;
        private bool _buttonPressed;
        private bool _textHot;
        private bool _mouseDownInside;

        private int _buttonWidth = DefaultButtonWidth;
        private Size _arrowSize = new Size(10, 6);
        private int _dropDownHeight = 0;
        private int _dropDownWidth = 0;
        private int _itemHeight = 18;
        private int _maxDropDownItems = 8;
        private bool _integralHeight = true;
        private bool _sorted;
        private bool _showFocusCues = true;

        private int _caretIndex;
        private int _selectionStart;
        private int _selectionLength;
        private readonly Timer _caretTimer;
        private bool _caretVisible;

        private KComboBoxColorScheme _colors;

        private DropDownPopup _dropDown;
        private DropDownListView _dropDownListView;
        private bool _suppressNextOpen;

        public KComboBox()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable |
                ControlStyles.StandardClick,
                true);

            TabStop = true;
            Size = new Size(121, 24);

            _items = new KComboBoxObjectCollection(this);
            _colors = KComboBoxColorScheme.CreateLight();

            _caretTimer = new Timer { Interval = 500 };
            _caretTimer.Tick += (_, __) =>
            {
                if (!Focused || _dropDownStyle == KComboBoxDropDownStyle.DropDownList)
                {
                    _caretVisible = false;
                    return;
                }
                _caretVisible = !_caretVisible;
                Invalidate(TextAreaRect);
            };
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Localizable(true)]
        public KComboBoxObjectCollection Items => _items;

        [DefaultValue(-1)]
        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                if (value < -1 || value >= _items.Count)
                    throw new ArgumentOutOfRangeException(nameof(value));

                if (_selectedIndex == value)
                    return;

                _selectedIndex = value;

                if (_selectedIndex >= 0)
                {
                    object item = _items[_selectedIndex];
                    _text = item?.ToString() ?? string.Empty;
                    _caretIndex = _text.Length;
                    ClearSelection();
                }
                else
                {
                    if (_dropDownStyle == KComboBoxDropDownStyle.DropDownList)
                    {
                        _text = string.Empty;
                        _caretIndex = 0;
                        ClearSelection();
                    }
                }

                Invalidate();
                OnSelectedIndexChanged(EventArgs.Empty);
                OnTextChanged(EventArgs.Empty);
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object SelectedItem
        {
            get => _selectedIndex >= 0 ? _items[_selectedIndex] : null;
            set
            {
                int index = _items.IndexOf(value);
                SelectedIndex = index;
            }
        }

        [DefaultValue(typeof(KComboBoxDropDownStyle), nameof(KComboBoxDropDownStyle.DropDown))]
        public KComboBoxDropDownStyle DropDownStyle
        {
            get => _dropDownStyle;
            set
            {
                if (_dropDownStyle == value)
                    return;

                _dropDownStyle = value;

                if (_dropDownStyle == KComboBoxDropDownStyle.DropDownList)
                {
                    ClearSelection();
                    _caretVisible = false;
                    _caretTimer.Stop();
                    if (_selectedIndex >= 0)
                        _text = _items[_selectedIndex]?.ToString() ?? string.Empty;
                    else
                        _text = string.Empty;
                }
                else
                {
                    EnsureCaretInRange();
                    if (Focused)
                        _caretTimer.Start();
                }

                Invalidate();
            }
        }

        [DefaultValue(DefaultButtonWidth)]
        public int DropDownButtonWidth
        {
            get => _buttonWidth;
            set
            {
                if (value < 18)
                    value = 18;
                if (_buttonWidth == value)
                    return;
                _buttonWidth = value;
                Invalidate();
            }
        }

        [DefaultValue(typeof(Size), "10, 6")]
        public Size DropDownArrowSize
        {
            get => _arrowSize;
            set
            {
                Size v = value;
                if (v.Width < 4) v.Width = 4;
                if (v.Height < 3) v.Height = 3;
                if (_arrowSize == v)
                    return;
                _arrowSize = v;
                Invalidate(ButtonRect);
            }
        }

        [DefaultValue(0)]
        public int DropDownHeight
        {
            get => _dropDownHeight;
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(value));
                if (_dropDownHeight == value)
                    return;
                _dropDownHeight = value;
            }
        }

        [DefaultValue(0)]
        public int DropDownWidth
        {
            get => _dropDownWidth;
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(value));
                if (_dropDownWidth == value)
                    return;
                _dropDownWidth = value;
            }
        }

        [DefaultValue(18)]
        public int ItemHeight
        {
            get => _itemHeight;
            set
            {
                int minHeight = GetMinimumItemHeightForFont(Font);
                if (value < minHeight)
                    value = minHeight;
                if (_itemHeight == value)
                    return;
                _itemHeight = value;
                if (_dropDownListView != null && !_dropDownListView.IsDisposed)
                    _dropDownListView.ItemHeight = _itemHeight;
                if (DroppedDown)
                    UpdateDropDownBounds();
            }
        }

        [DefaultValue(8)]
        public int MaxDropDownItems
        {
            get => _maxDropDownItems;
            set
            {
                if (value < 1)
                    throw new ArgumentOutOfRangeException(nameof(value));
                if (_maxDropDownItems == value)
                    return;
                _maxDropDownItems = value;
            }
        }

        [DefaultValue(true)]
        public bool IntegralHeight
        {
            get => _integralHeight;
            set
            {
                if (_integralHeight == value)
                    return;
                _integralHeight = value;
            }
        }

        [DefaultValue(false)]
        public bool Sorted
        {
            get => _sorted;
            set
            {
                if (_sorted == value)
                    return;
                _sorted = value;
                if (_sorted)
                    _items.SortInPlace();
                Invalidate();
            }
        }

        [DefaultValue(true)]
        public new bool ShowFocusCues
        {
            get => _showFocusCues;
            set
            {
                if (_showFocusCues == value)
                    return;
                _showFocusCues = value;
                Invalidate();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public KComboBoxColorScheme Colors
        {
            get => _colors;
            set
            {
                _colors = value ?? throw new ArgumentNullException(nameof(value));
                if (_dropDown != null && !_dropDown.IsDisposed)
                    _dropDown.BackColor = _colors.DropDownBorder;
                if (_dropDownListView != null && !_dropDownListView.IsDisposed)
                {
                    _dropDownListView.Colors = _colors;
                    _dropDownListView.ScrollBarWidth = _colors.ScrollBarWidth;
                }
                Invalidate();
            }
        }

        [DefaultValue(14)]
        public int DropDownScrollBarWidth
        {
            get => _colors.ScrollBarWidth;
            set
            {
                if (value < 10)
                    value = 10;
                if (_colors.ScrollBarWidth == value)
                    return;
                _colors.ScrollBarWidth = value;
                if (_dropDownListView != null && !_dropDownListView.IsDisposed)
                    _dropDownListView.ScrollBarWidth = value;
            }
        }

        [DefaultValue(typeof(Padding), "6, 2, 6, 2")]
        public Padding TextPadding { get; set; } = DefaultTextPadding;

        public override string Text
        {
            get => _text;
            set
            {
                string v = value ?? string.Empty;

                if (_dropDownStyle == KComboBoxDropDownStyle.DropDownList)
                {
                    int idx = FindStringExact(v);
                    if (idx >= 0)
                    {
                        SelectedIndex = idx;
                        return;
                    }
                    _text = _selectedIndex >= 0 ? _items[_selectedIndex]?.ToString() ?? string.Empty : string.Empty;
                    _caretIndex = _text.Length;
                    ClearSelection();
                    Invalidate();
                    return;
                }

                if (_text == v)
                    return;
                _text = v;
                _caretIndex = Math.Min(_caretIndex, _text.Length);
                ClearSelection();
                Invalidate();
                OnTextChanged(EventArgs.Empty);
            }
        }

        [DefaultValue(false)]
        public bool DroppedDown => _dropDown != null && !_dropDown.IsDisposed && _dropDown.Visible;

        public event EventHandler SelectedIndexChanged;
        public event EventHandler DropDown;
        public event EventHandler DropDownClosed;
        public event EventHandler<KComboBoxDrawItemEventArgs> DrawItem;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _caretTimer.Stop();
                _caretTimer.Dispose();
                CloseDropDown();
                if (_dropDown != null)
                {
                    _dropDown.Dispose();
                    _dropDown = null;
                }
                _dropDownListView = null;
            }
            base.Dispose(disposing);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            int minHeight = GetMinimumItemHeightForFont(Font);
            if (_itemHeight < minHeight)
                _itemHeight = minHeight;
            Invalidate();
            if (_dropDownListView != null && !_dropDownListView.IsDisposed)
            {
                _dropDownListView.Font = Font;
                _dropDownListView.ItemHeight = _itemHeight;
            }
            if (DroppedDown)
                UpdateDropDownBounds();
        }

        private static int GetMinimumItemHeightForFont(Font font)
        {
            int fontHeight = TextRenderer.MeasureText("Ag", font ?? Control.DefaultFont,
                new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Height;
            return Math.Max(12, fontHeight + 6);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            _caretVisible = true;
            if (_dropDownStyle == KComboBoxDropDownStyle.DropDown)
                _caretTimer.Start();
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            _caretVisible = false;
            _caretTimer.Stop();
            Invalidate();
            if (!DroppedDown)
                return;
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled)
            {
                _buttonPressed = false;
                _buttonHot = false;
                CloseDropDown();
                _caretVisible = false;
                _caretTimer.Stop();
            }
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_mouseDownInside)
                return;
            _buttonHot = false;
            _textHot = false;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool buttonHot = ButtonRect.Contains(e.Location);
            bool textHot = TextAreaRect.Contains(e.Location);
            if (_buttonHot != buttonHot || _textHot != textHot)
            {
                _buttonHot = buttonHot;
                _textHot = textHot;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left)
                return;

            _mouseDownInside = true;
            Focus();

            if (ButtonRect.Contains(e.Location))
            {
                _buttonPressed = true;
                Invalidate(ButtonRect);
                ToggleDropDown();
                return;
            }

            if (TextAreaRect.Contains(e.Location))
            {
                if (_dropDownStyle == KComboBoxDropDownStyle.DropDownList)
                {
                    ToggleDropDown();
                    return;
                }

                int caret = GetCaretIndexFromX(e.Location.X);
                if ((ModifierKeys & Keys.Shift) == Keys.Shift)
                    ExtendSelectionTo(caret);
                else
                    SetCaretAndClearSelection(caret);
                _caretVisible = true;
                Invalidate(TextAreaRect);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left)
                return;
            _mouseDownInside = false;
            if (_buttonPressed)
            {
                _buttonPressed = false;
                Invalidate(ButtonRect);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!Enabled)
                return;
            if (DroppedDown)
            {
                _dropDownListView?.ScrollByWheelDelta(e.Delta);
                return;
            }

            int direction = Math.Sign(e.Delta);
            if (direction == 0)
                return;
            int next = _selectedIndex - direction;
            next = Math.Max(-1, Math.Min(_items.Count - 1, next));
            if (next != _selectedIndex)
                SelectedIndex = next;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Enabled)
                return;

            if (e.KeyCode == Keys.F4 || (e.Alt && e.KeyCode == Keys.Down))
            {
                ToggleDropDown();
                e.Handled = true;
                return;
            }

            if (DroppedDown)
            {
                if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.Tab)
                {
                    e.Handled = true;
                    CloseDropDown();
                    return;
                }
                if (_dropDownListView != null && _dropDownListView.HandleKeyDown(e))
                {
                    e.Handled = true;
                    return;
                }
            }

            if (e.KeyCode == Keys.Down)
            {
                if (_items.Count > 0)
                    SelectedIndex = Math.Min(_items.Count - 1, _selectedIndex + 1);
                e.Handled = true;
                return;
            }

            if (e.KeyCode == Keys.Up)
            {
                if (_items.Count > 0)
                    SelectedIndex = Math.Max(0, _selectedIndex - 1);
                e.Handled = true;
                return;
            }

            if (_dropDownStyle == KComboBoxDropDownStyle.DropDownList)
            {
                if (e.KeyCode == Keys.Home)
                {
                    if (_items.Count > 0) SelectedIndex = 0;
                    e.Handled = true;
                    return;
                }
                if (e.KeyCode == Keys.End)
                {
                    if (_items.Count > 0) SelectedIndex = _items.Count - 1;
                    e.Handled = true;
                    return;
                }
                return;
            }

            if (e.Control && e.KeyCode == Keys.A)
            {
                SelectAll();
                e.Handled = true;
                return;
            }
            if (e.Control && e.KeyCode == Keys.C)
            {
                CopySelectionToClipboard();
                e.Handled = true;
                return;
            }
            if (e.Control && e.KeyCode == Keys.X)
            {
                CutSelectionToClipboard();
                e.Handled = true;
                return;
            }
            if (e.Control && e.KeyCode == Keys.V)
            {
                PasteFromClipboard();
                e.Handled = true;
                return;
            }

            if (e.KeyCode == Keys.Left)
            {
                MoveCaretLeft((ModifierKeys & Keys.Shift) == Keys.Shift, (ModifierKeys & Keys.Control) == Keys.Control);
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Right)
            {
                MoveCaretRight((ModifierKeys & Keys.Shift) == Keys.Shift, (ModifierKeys & Keys.Control) == Keys.Control);
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Home)
            {
                SetCaretWithSelection(0, (ModifierKeys & Keys.Shift) == Keys.Shift);
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.End)
            {
                SetCaretWithSelection(_text.Length, (ModifierKeys & Keys.Shift) == Keys.Shift);
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Back)
            {
                Backspace();
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Delete)
            {
                Delete();
                e.Handled = true;
                return;
            }
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            base.OnKeyPress(e);
            if (!Enabled)
                return;

            if (DroppedDown)
                return;

            if (_dropDownStyle == KComboBoxDropDownStyle.DropDownList)
            {
                if (!char.IsControl(e.KeyChar))
                {
                    int idx = FindStringStartsWith(_text + e.KeyChar);
                    if (idx < 0)
                        idx = FindStringStartsWith(e.KeyChar.ToString());
                    if (idx >= 0)
                        SelectedIndex = idx;
                    e.Handled = true;
                }
                return;
            }

            if (char.IsControl(e.KeyChar))
                return;

            InsertText(e.KeyChar.ToString());
            e.Handled = true;
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys keyCode = keyData & Keys.KeyCode;
            if (keyCode == Keys.Left || keyCode == Keys.Right || keyCode == Keys.Home || keyCode == Keys.End)
                return true;
            if (keyCode == Keys.Up || keyCode == Keys.Down)
                return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.Clear(Parent?.BackColor ?? SystemColors.Control);

            Rectangle bounds = ClientRectangle;
            if (bounds.Width <= 1 || bounds.Height <= 1)
                return;

            Rectangle outer = new Rectangle(bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);

            Color back = Enabled ? _colors.Background : _colors.BackgroundDisabled;
            Color border = Enabled ? (_textHot || _buttonHot || Focused ? _colors.BorderHot : _colors.Border) : _colors.BorderDisabled;
            using (var backBrush = new SolidBrush(back))
                g.FillRectangle(backBrush, outer);
            using (var borderPen = new Pen(border))
                g.DrawRectangle(borderPen, outer);

            Rectangle buttonRect = ButtonRect;
            DrawButton(g, buttonRect);

            Rectangle textRect = TextAreaRect;
            DrawTextArea(g, textRect);

            if (Focused && _showFocusCues)
            {
                Rectangle focusRect = new Rectangle(outer.X + 2, outer.Y + 2, outer.Width - 4, outer.Height - 4);
                ControlPaint.DrawFocusRectangle(g, focusRect, _colors.FocusRect, back);
            }
        }

        private void DrawButton(Graphics g, Rectangle rect)
        {
            Color bg;
            if (!Enabled) bg = _colors.ButtonBackgroundDisabled;
            else if (_buttonPressed) bg = _colors.ButtonBackgroundPressed;
            else if (_buttonHot) bg = _colors.ButtonBackgroundHot;
            else bg = _colors.ButtonBackground;

            using (var b = new SolidBrush(bg))
                g.FillRectangle(b, rect);

            using (var p = new Pen(Enabled ? _colors.ButtonSeparator : _colors.BorderDisabled))
                g.DrawLine(p, rect.Left, rect.Top + 1, rect.Left, rect.Bottom - 1);

            DrawArrowGlyph(g, rect);
        }

        private void DrawArrowGlyph(Graphics g, Rectangle buttonRect)
        {
            Color arrow = Enabled ? _colors.Arrow : _colors.ArrowDisabled;
            int centerX = buttonRect.Left + buttonRect.Width / 2;
            int centerY = buttonRect.Top + buttonRect.Height / 2;

            int w = _arrowSize.Width;
            int h = _arrowSize.Height;
            int left = centerX - w / 2;
            int top = centerY - h / 2;

            Point p1 = new Point(left, top);
            Point p2 = new Point(left + w, top);
            Point p3 = new Point(left + w / 2, top + h);

            using (var b = new SolidBrush(arrow))
                g.FillPolygon(b, new[] { p1, p2, p3 });
        }

        private void DrawTextArea(Graphics g, Rectangle rect)
        {
            Rectangle contentRect = Rectangle.Inflate(rect, -TextPadding.Horizontal / 2, -TextPadding.Vertical / 2);
            contentRect = new Rectangle(
                rect.Left + TextPadding.Left,
                rect.Top + TextPadding.Top,
                rect.Width - TextPadding.Horizontal,
                rect.Height - TextPadding.Vertical);

            string displayText = _text ?? string.Empty;
            Color textColor = Enabled ? _colors.Text : _colors.TextDisabled;

            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.Alignment = StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Center;

                if (_dropDownStyle == KComboBoxDropDownStyle.DropDown && Focused && _selectionLength > 0)
                {
                    int selStart = Math.Max(0, Math.Min(displayText.Length, _selectionStart));
                    int selLen = Math.Max(0, Math.Min(displayText.Length - selStart, _selectionLength));

                    string leftText = selStart > 0 ? displayText.Substring(0, selStart) : string.Empty;
                    string selectedText = selLen > 0 ? displayText.Substring(selStart, selLen) : string.Empty;
                    string rightText = (selStart + selLen) < displayText.Length ? displayText.Substring(selStart + selLen) : string.Empty;

                    int leftWidth = MeasureTextWidth(g, leftText, Font);
                    int selectedWidth = MeasureTextWidth(g, selectedText, Font);

                    Rectangle selectedRect = new Rectangle(contentRect.Left + leftWidth, contentRect.Top, Math.Max(1, selectedWidth), contentRect.Height);
                    using (var b = new SolidBrush(_colors.SelectionBackground))
                        g.FillRectangle(b, selectedRect);

                    Rectangle leftRect = new Rectangle(contentRect.Left, contentRect.Top, leftWidth, contentRect.Height);
                    using (var b = new SolidBrush(textColor))
                        g.DrawString(leftText, Font, b, leftRect, sf);

                    using (var b = new SolidBrush(_colors.SelectionText))
                        g.DrawString(selectedText, Font, b, selectedRect, sf);

                    Rectangle rightRect = new Rectangle(selectedRect.Right, contentRect.Top, Math.Max(0, contentRect.Right - selectedRect.Right), contentRect.Height);
                    using (var b = new SolidBrush(textColor))
                        g.DrawString(rightText, Font, b, rightRect, sf);
                }
                else
                {
                    using (var b = new SolidBrush(textColor))
                        g.DrawString(displayText, Font, b, contentRect, sf);
                }
            }

            if (_dropDownStyle == KComboBoxDropDownStyle.DropDown)
                DrawCaret(g, contentRect, displayText);
        }

        private void DrawCaret(Graphics g, Rectangle contentRect, string displayText)
        {
            if (!Focused || !_caretVisible)
                return;

            int caret = Math.Max(0, Math.Min(displayText.Length, _caretIndex));
            string span = caret <= 0 ? string.Empty : displayText.Substring(0, caret);
            int width = MeasureTextWidth(g, span, Font);
            int x = contentRect.Left + width;

            int top = contentRect.Top + 2;
            int bottom = contentRect.Bottom - 2;

            using (var p = new Pen(_colors.Caret))
                g.DrawLine(p, x, top, x, bottom);
        }

        private static int MeasureTextWidth(Graphics g, string text, Font font)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
                return (int)Math.Round(g.MeasureString(text, font, int.MaxValue, sf).Width);
            }
        }

        private Rectangle ButtonRect
        {
            get
            {
                Rectangle r = ClientRectangle;
                int bw = Math.Min(_buttonWidth, Math.Max(18, r.Width - 10));
                return new Rectangle(r.Right - bw, r.Top + 1, bw - 1, r.Height - 2);
            }
        }

        private Rectangle TextAreaRect
        {
            get
            {
                Rectangle r = ClientRectangle;
                Rectangle button = ButtonRect;
                return new Rectangle(r.Left + 1, r.Top + 1, Math.Max(0, button.Left - r.Left - 1), r.Height - 2);
            }
        }

        public void BeginUpdate() => _items.BeginUpdate();

        public void EndUpdate()
        {
            _items.EndUpdate();
            Invalidate();
        }

        public int FindStringExact(string s)
        {
            if (s == null) s = string.Empty;
            for (int i = 0; i < _items.Count; i++)
            {
                string t = _items[i]?.ToString() ?? string.Empty;
                if (string.Equals(t, s, StringComparison.CurrentCulture))
                    return i;
            }
            return -1;
        }

        public int FindStringStartsWith(string prefix)
        {
            if (string.IsNullOrEmpty(prefix))
                return -1;
            for (int i = 0; i < _items.Count; i++)
            {
                string t = _items[i]?.ToString() ?? string.Empty;
                if (t.StartsWith(prefix, StringComparison.CurrentCultureIgnoreCase))
                    return i;
            }
            return -1;
        }

        public void SelectAll()
        {
            if (_dropDownStyle == KComboBoxDropDownStyle.DropDownList)
                return;
            _selectionStart = 0;
            _selectionLength = _text.Length;
            _caretIndex = _text.Length;
            _caretVisible = true;
            Invalidate(TextAreaRect);
        }

        public void ClearSelection()
        {
            _selectionStart = 0;
            _selectionLength = 0;
        }

        public void SetCaretAndClearSelection(int caretIndex)
        {
            _caretIndex = Math.Max(0, Math.Min(_text.Length, caretIndex));
            ClearSelection();
        }

        private void EnsureCaretInRange() => _caretIndex = Math.Max(0, Math.Min(_text.Length, _caretIndex));

        private int GetCaretIndexFromX(int x)
        {
            Rectangle rect = TextAreaRect;
            Rectangle contentRect = new Rectangle(
                rect.Left + TextPadding.Left,
                rect.Top + TextPadding.Top,
                rect.Width - TextPadding.Horizontal,
                rect.Height - TextPadding.Vertical);

            string s = _text ?? string.Empty;
            int best = 0;
            int bestDist = int.MaxValue;
            using (Graphics g = CreateGraphics())
            {
                for (int i = 0; i <= s.Length; i++)
                {
                    string span = s.Substring(0, i);
                    int cx = contentRect.Left + MeasureTextWidth(g, span, Font);
                    int dist = Math.Abs(cx - x);
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        best = i;
                    }
                }
            }
            return best;
        }

        private void ExtendSelectionTo(int caretIndex)
        {
            caretIndex = Math.Max(0, Math.Min(_text.Length, caretIndex));
            int anchor = _selectionLength > 0 ? _selectionStart : _caretIndex;

            if (caretIndex >= anchor)
            {
                _selectionStart = anchor;
                _selectionLength = caretIndex - anchor;
            }
            else
            {
                _selectionStart = caretIndex;
                _selectionLength = anchor - caretIndex;
            }
            _caretIndex = caretIndex;
        }

        private void SetCaretWithSelection(int caretIndex, bool extendSelection)
        {
            if (!extendSelection)
            {
                SetCaretAndClearSelection(caretIndex);
                _caretVisible = true;
                Invalidate(TextAreaRect);
                return;
            }
            ExtendSelectionTo(caretIndex);
            _caretVisible = true;
            Invalidate(TextAreaRect);
        }

        private void MoveCaretLeft(bool extendSelection, bool byWord)
        {
            int caret = _caretIndex;
            if (_selectionLength > 0 && !extendSelection)
                caret = _selectionStart;
            else
            {
                caret = byWord ? FindPrevWordBoundary(_text, caret) : caret - 1;
            }
            caret = Math.Max(0, caret);
            SetCaretWithSelection(caret, extendSelection);
        }

        private void MoveCaretRight(bool extendSelection, bool byWord)
        {
            int caret = _caretIndex;
            if (_selectionLength > 0 && !extendSelection)
                caret = _selectionStart + _selectionLength;
            else
            {
                caret = byWord ? FindNextWordBoundary(_text, caret) : caret + 1;
            }
            caret = Math.Min(_text.Length, caret);
            SetCaretWithSelection(caret, extendSelection);
        }

        private static int FindPrevWordBoundary(string s, int index)
        {
            index = Math.Max(0, Math.Min(s.Length, index));
            if (index == 0)
                return 0;
            int i = index - 1;
            while (i > 0 && char.IsWhiteSpace(s[i])) i--;
            while (i > 0 && !char.IsWhiteSpace(s[i - 1])) i--;
            return i;
        }

        private static int FindNextWordBoundary(string s, int index)
        {
            index = Math.Max(0, Math.Min(s.Length, index));
            int i = index;
            while (i < s.Length && !char.IsWhiteSpace(s[i])) i++;
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
            return i;
        }

        private void InsertText(string textToInsert)
        {
            if (string.IsNullOrEmpty(textToInsert))
                return;

            if (_selectionLength > 0)
                DeleteSelection();

            int caret = _caretIndex;
            _text = _text.Insert(caret, textToInsert);
            _caretIndex = caret + textToInsert.Length;
            ClearSelection();
            _caretVisible = true;
            Invalidate(TextAreaRect);
            OnTextChanged(EventArgs.Empty);
        }

        private void Backspace()
        {
            if (_selectionLength > 0)
            {
                DeleteSelection();
                return;
            }
            if (_caretIndex <= 0)
                return;
            _text = _text.Remove(_caretIndex - 1, 1);
            _caretIndex--;
            _caretVisible = true;
            Invalidate(TextAreaRect);
            OnTextChanged(EventArgs.Empty);
        }

        private void Delete()
        {
            if (_selectionLength > 0)
            {
                DeleteSelection();
                return;
            }
            if (_caretIndex >= _text.Length)
                return;
            _text = _text.Remove(_caretIndex, 1);
            _caretVisible = true;
            Invalidate(TextAreaRect);
            OnTextChanged(EventArgs.Empty);
        }

        private void DeleteSelection()
        {
            if (_selectionLength <= 0)
                return;
            _text = _text.Remove(_selectionStart, _selectionLength);
            _caretIndex = _selectionStart;
            ClearSelection();
            _caretVisible = true;
            Invalidate(TextAreaRect);
            OnTextChanged(EventArgs.Empty);
        }

        private void CopySelectionToClipboard()
        {
            if (_selectionLength <= 0)
                return;
            try
            {
                Clipboard.SetText(_text.Substring(_selectionStart, _selectionLength));
            }
            catch
            {
            }
        }

        private void CutSelectionToClipboard()
        {
            if (_selectionLength <= 0)
                return;
            CopySelectionToClipboard();
            DeleteSelection();
        }

        private void PasteFromClipboard()
        {
            try
            {
                string t = Clipboard.GetText();
                if (!string.IsNullOrEmpty(t))
                    InsertText(t);
            }
            catch
            {
            }
        }

        private void ToggleDropDown()
        {
            if (DroppedDown)
                CloseDropDown();
            else
                OpenDropDown();
        }

        public void OpenDropDown()
        {
            if (!Enabled)
                return;
            if (_items.Count == 0)
                return;
            if (_suppressNextOpen)
            {
                _suppressNextOpen = false;
                return;
            }

            if (_dropDown == null || _dropDown.IsDisposed)
            {
                _dropDownListView = new DropDownListView();
                _dropDownListView.DrawItem += (_, args) => OnDrawItem(args);
                _dropDownListView.ItemClicked += (_, idx) =>
                {
                    if (idx >= 0 && idx < _items.Count)
                        SelectedIndex = idx;
                    CloseDropDown();
                };
                _dropDown = new DropDownPopup(_dropDownListView);
                _dropDown.Closing += DropDownOnClosing;
                _dropDown.Closed += (_, __) =>
                {
                    Invalidate();
                    OnDropDownClosed(EventArgs.Empty);
                };
            }

            _dropDown.BackColor = _colors.DropDownBorder;
            _dropDownListView.Colors = _colors;
            _dropDownListView.Font = Font;
            _dropDownListView.ItemHeight = _itemHeight;
            _dropDownListView.ScrollBarWidth = _colors.ScrollBarWidth;
            _dropDownListView.SetItems(_items.InternalList);
            _dropDownListView.SelectedIndex = _selectedIndex;

            UpdateDropDownBounds();
            _dropDownListView.EnsureIndexVisible(_selectedIndex);
            _dropDown.Show(_dropDown.Location);
            OnDropDown(EventArgs.Empty);
        }

        public void CloseDropDown()
        {
            if (!DroppedDown)
                return;
            _dropDown.Close();
        }

        private void DropDownOnClosing(object sender, ToolStripDropDownClosingEventArgs e)
        {
            if (e.CloseReason != ToolStripDropDownCloseReason.AppClicked)
                return;
            Rectangle ownerRect = RectangleToScreen(ClientRectangle);
            if (ownerRect.Contains(Control.MousePosition))
                _suppressNextOpen = true;
        }

        private void UpdateDropDownBounds()
        {
            if (_dropDown == null || _dropDown.IsDisposed || _dropDownListView == null || _dropDownListView.IsDisposed)
                return;

            Rectangle bounds = CalculateDropDownBounds();
            _dropDown.SetContentSize(bounds.Size);
            _dropDown.Location = bounds.Location;
        }

        private Rectangle CalculateDropDownBounds()
        {
            Rectangle screen = Screen.FromControl(this).WorkingArea;
            Rectangle ownerScreenRect = RectangleToScreen(ClientRectangle);

            int width = _dropDownWidth > 0 ? _dropDownWidth : Width;
            int desiredItems = Math.Min(_items.Count, _maxDropDownItems);
            int desiredHeight = _dropDownHeight > 0 ? _dropDownHeight : (desiredItems * _itemHeight) + 2;
            int height = desiredHeight;

            if (_integralHeight && _dropDownHeight == 0)
                height = (desiredItems * _itemHeight) + 2;

            int x = ownerScreenRect.Left;
            int yBelow = ownerScreenRect.Bottom;
            int yAbove = ownerScreenRect.Top - height;

            int y = yBelow;
            if (yBelow + height > screen.Bottom && yAbove >= screen.Top)
                y = yAbove;

            if (x + width > screen.Right)
                x = Math.Max(screen.Left, screen.Right - width);
            if (x < screen.Left)
                x = screen.Left;

            if (y + height > screen.Bottom)
                height = Math.Max(_itemHeight + 2, screen.Bottom - y);
            if (y < screen.Top)
                y = screen.Top;

            return new Rectangle(x, y, width, height);
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_LBUTTONDOWN = 0x0201;
            const int WM_KILLFOCUS = 0x0008;
            const int WM_SETFOCUS = 0x0007;
            const int WM_MOUSEACTIVATE = 0x0021;
            const int WM_ACTIVATEAPP = 0x001C;

            base.WndProc(ref m);

            if (m.Msg == WM_SETFOCUS)
            {
                _caretVisible = true;
                if (_dropDownStyle == KComboBoxDropDownStyle.DropDown)
                    _caretTimer.Start();
                return;
            }

            if (m.Msg == WM_KILLFOCUS)
            {
                _caretVisible = false;
                _caretTimer.Stop();
                Invalidate(TextAreaRect);
                return;
            }

            if (m.Msg == WM_LBUTTONDOWN)
                return;

            if (m.Msg == WM_MOUSEACTIVATE)
                return;

            if (m.Msg == WM_ACTIVATEAPP)
                return;
        }

        internal void NotifyItemsChanged()
        {
            if (_selectedIndex >= _items.Count)
                _selectedIndex = -1;

            if (_sorted)
                _items.SortInPlace();

            if (_dropDownListView != null && !_dropDownListView.IsDisposed)
                _dropDownListView.SetItems(_items.InternalList);

            Invalidate();
        }

        protected virtual void OnSelectedIndexChanged(EventArgs e) => SelectedIndexChanged?.Invoke(this, e);
        protected virtual void OnDropDown(EventArgs e) => DropDown?.Invoke(this, e);
        protected virtual void OnDropDownClosed(EventArgs e) => DropDownClosed?.Invoke(this, e);

        protected virtual void OnDrawItem(KComboBoxDrawItemEventArgs e)
        {
            var handler = DrawItem;
            if (handler != null)
            {
                handler(this, e);
                return;
            }

            e.DrawDefault();
        }

        private sealed class DropDownPopup : ToolStripDropDown
        {
            private readonly ToolStripControlHost _host;
            private readonly DropDownListView _listView;

            public DropDownPopup(DropDownListView listView)
            {
                _listView = listView;
                AutoSize = false;
                Padding = Padding.Empty;
                Margin = Padding.Empty;
                DropShadowEnabled = false;

                _host = new ToolStripControlHost(listView)
                {
                    AutoSize = false,
                    Margin = Padding.Empty,
                    Padding = Padding.Empty
                };
                Items.Add(_host);
            }

            public void SetContentSize(Size size)
            {
                _host.Size = size;
                _listView.Size = size;
                Size = size;
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    const int WS_EX_TOOLWINDOW = 0x00000080;
                    const int WS_EX_NOACTIVATE = 0x08000000;

                    var cp = base.CreateParams;
                    cp.ExStyle |= WS_EX_TOOLWINDOW;
                    cp.ExStyle |= WS_EX_NOACTIVATE;
                    return cp;
                }
            }
        }

        public sealed class KComboBoxObjectCollection : IList
        {
            private readonly KComboBox _owner;
            private readonly List<object> _list = new List<object>();
            private int _updateDepth;

            internal KComboBoxObjectCollection(KComboBox owner) => _owner = owner;

            internal IReadOnlyList<object> InternalList => _list;

            public int Count => _list.Count;
            public bool IsReadOnly => false;
            public bool IsFixedSize => false;
            public bool IsSynchronized => false;
            public object SyncRoot => this;

            public object this[int index]
            {
                get => _list[index];
                set
                {
                    _list[index] = value;
                    if (_owner._sorted)
                        SortInPlace();
                    NotifyChanged();
                }
            }

            public int Add(object value)
            {
                int idx;
                if (_owner._sorted)
                {
                    idx = GetSortedInsertIndex(value);
                    _list.Insert(idx, value);
                }
                else
                {
                    _list.Add(value);
                    idx = _list.Count - 1;
                }
                NotifyChanged();
                return idx;
            }

            public void AddRange(object[] items)
            {
                if (items == null)
                    throw new ArgumentNullException(nameof(items));
                BeginUpdate();
                foreach (object o in items)
                    Add(o);
                EndUpdate();
            }

            public void Clear()
            {
                _list.Clear();
                NotifyChanged();
            }

            public bool Contains(object value) => _list.Contains(value);
            public int IndexOf(object value) => _list.IndexOf(value);

            public void Insert(int index, object value)
            {
                if (_owner._sorted)
                {
                    Add(value);
                    return;
                }
                _list.Insert(index, value);
                NotifyChanged();
            }

            public void Remove(object value)
            {
                int idx = _list.IndexOf(value);
                if (idx < 0)
                    return;
                RemoveAt(idx);
            }

            public void RemoveAt(int index)
            {
                _list.RemoveAt(index);
                if (_owner._selectedIndex == index)
                    _owner.SelectedIndex = -1;
                else if (_owner._selectedIndex > index)
                    _owner._selectedIndex--;
                NotifyChanged();
            }

            public void CopyTo(Array array, int index) => ((ICollection)_list).CopyTo(array, index);
            public IEnumerator GetEnumerator() => _list.GetEnumerator();

            public void BeginUpdate() => _updateDepth++;

            public void EndUpdate()
            {
                if (_updateDepth <= 0)
                    return;
                _updateDepth--;
                if (_updateDepth == 0)
                    NotifyChanged();
            }

            internal void SortInPlace()
            {
                _list.Sort((a, b) => string.Compare(a?.ToString(), b?.ToString(), StringComparison.CurrentCultureIgnoreCase));
            }

            private int GetSortedInsertIndex(object value)
            {
                string s = value?.ToString() ?? string.Empty;
                int lo = 0;
                int hi = _list.Count;
                while (lo < hi)
                {
                    int mid = lo + ((hi - lo) / 2);
                    string m = _list[mid]?.ToString() ?? string.Empty;
                    int cmp = string.Compare(m, s, StringComparison.CurrentCultureIgnoreCase);
                    if (cmp < 0) lo = mid + 1;
                    else hi = mid;
                }
                return lo;
            }

            private void NotifyChanged()
            {
                if (_updateDepth > 0)
                    return;
                _owner.NotifyItemsChanged();
            }
        }

        private sealed class DropDownListView : Control
        {
            private IReadOnlyList<object> _items = Array.Empty<object>();
            private int _topIndex;
            private int _hotIndex = -1;
            private int _selectedIndex = -1;
            private int _itemHeight = 18;
            private int _scrollBarWidth = 14;
            private bool _suppressSelectionSyncFromScroll;

            private readonly KScrollBar _scrollBar;

            public DropDownListView()
            {
                SetStyle(
                    ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw,
                    true);

                _scrollBar = new KScrollBar();
                _scrollBar.Dock = DockStyle.Right;
                _scrollBar.LineStepRequested += delta =>
                {
                    if (_items.Count == 0)
                        return;

                    int current = _selectedIndex >= 0 ? _selectedIndex : Math.Min(_items.Count - 1, Math.Max(0, _topIndex));
                    int next = Math.Max(0, Math.Min(_items.Count - 1, current + delta));
                    if (next == _selectedIndex)
                        return;

                    _selectedIndex = next;
                    _hotIndex = next;
                    EnsureIndexVisible(next);
                    Invalidate();
                };
                _scrollBar.ValueChanged += (_, __) =>
                {
                    OnScrollBarValueChanged();
                };
                Controls.Add(_scrollBar);
            }

            public KComboBoxColorScheme Colors
            {
                get => _scrollBar.Colors;
                set
                {
                    _scrollBar.Colors = value;
                    BackColor = value.DropDownBackground;
                    Invalidate();
                }
            }

            public int ItemHeight
            {
                get => _itemHeight;
                set
                {
                    _itemHeight = Math.Max(12, value);
                    UpdateScrollBar();
                    Invalidate();
                }
            }

            public int ScrollBarWidth
            {
                get => _scrollBarWidth;
                set
                {
                    _scrollBarWidth = Math.Max(10, value);
                    _scrollBar.Width = _scrollBarWidth;
                    Invalidate();
                }
            }

            public int SelectedIndex
            {
                get => _selectedIndex;
                set
                {
                    _selectedIndex = value;
                    _hotIndex = value;
                    EnsureIndexVisible(value);
                    Invalidate();
                }
            }

            public event EventHandler<KComboBoxDrawItemEventArgs> DrawItem;
            public event EventHandler<int> ItemClicked;

            public void SetItems(IReadOnlyList<object> items)
            {
                _items = items ?? Array.Empty<object>();
                if (_selectedIndex >= _items.Count)
                    _selectedIndex = -1;
                if (_topIndex > GetMaxTopIndex())
                    _topIndex = GetMaxTopIndex();
                UpdateScrollBar();
                Invalidate();
            }

            public void EnsureIndexVisible(int index)
            {
                if (index < 0 || index >= _items.Count)
                    return;
                int visible = Math.Max(1, GetVisibleItemCount());
                int targetTop = _topIndex;
                if (index < targetTop)
                    targetTop = index;
                else if (index >= targetTop + visible)
                    targetTop = index - visible + 1;

                targetTop = Math.Max(0, Math.Min(GetMaxTopIndex(), targetTop));
                SetTopIndexInternal(targetTop, true);
            }

            public void ScrollByWheelDelta(int delta)
            {
                if (_items.Count == 0)
                    return;
                int lines = Math.Max(1, SystemInformation.MouseWheelScrollLines);
                int direction = Math.Sign(delta);
                int next = _topIndex - (direction * lines);
                SetTopIndex(next);
            }

            protected override void OnResize(EventArgs e)
            {
                base.OnResize(e);
                UpdateScrollBar();
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                if (e.X >= ListRect.Right)
                    return;
                int idx = HitTest(e.Location);
                if (idx != _hotIndex)
                {
                    _hotIndex = idx;
                    Invalidate();
                }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                if (_hotIndex != -1)
                {
                    _hotIndex = -1;
                    Invalidate();
                }
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Button != MouseButtons.Left)
                    return;
                if (e.X >= ListRect.Right)
                    return;
                int idx = HitTest(e.Location);
                if (idx >= 0 && idx < _items.Count)
                    ItemClicked?.Invoke(this, idx);
            }

            protected override void OnMouseWheel(MouseEventArgs e)
            {
                base.OnMouseWheel(e);
                ScrollByWheelDelta(e.Delta);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);

                Graphics g = e.Graphics;
                Rectangle listRect = ListRect;

                using (var b = new SolidBrush(Colors.DropDownBackground))
                    g.FillRectangle(b, listRect);

                using (var p = new Pen(Colors.DropDownBorder))
                    g.DrawRectangle(p, new Rectangle(0, 0, Width - 1, Height - 1));

                int visible = GetVisibleItemCount();
                int start = _topIndex;
                int end = Math.Min(_items.Count, start + visible);

                for (int i = start; i < end; i++)
                {
                    Rectangle itemRect = GetItemRect(i);
                    bool selected = i == _selectedIndex;
                    bool hot = i == _hotIndex;

                    var args = new KComboBoxDrawItemEventArgs(
                        g,
                        itemRect,
                        i,
                        _items[i],
                        selected,
                        hot,
                        Font,
                        Colors);

                    DrawItem?.Invoke(this, args);
                    if (!args.Handled)
                        args.DrawDefault();
                }
            }

            public bool HandleKeyDown(KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape)
                    return true;

                if (_items.Count == 0)
                    return false;

                if (e.KeyCode == Keys.Up)
                {
                    _selectedIndex = Math.Max(0, _selectedIndex - 1);
                    EnsureIndexVisible(_selectedIndex);
                    Invalidate();
                    return true;
                }

                if (e.KeyCode == Keys.Down)
                {
                    _selectedIndex = Math.Min(_items.Count - 1, _selectedIndex + 1);
                    EnsureIndexVisible(_selectedIndex);
                    Invalidate();
                    return true;
                }

                if (e.KeyCode == Keys.PageUp)
                {
                    _selectedIndex = Math.Max(0, _selectedIndex - GetVisibleItemCount());
                    EnsureIndexVisible(_selectedIndex);
                    Invalidate();
                    return true;
                }

                if (e.KeyCode == Keys.PageDown)
                {
                    _selectedIndex = Math.Min(_items.Count - 1, _selectedIndex + GetVisibleItemCount());
                    EnsureIndexVisible(_selectedIndex);
                    Invalidate();
                    return true;
                }

                if (e.KeyCode == Keys.Home)
                {
                    _selectedIndex = 0;
                    EnsureIndexVisible(_selectedIndex);
                    Invalidate();
                    return true;
                }

                if (e.KeyCode == Keys.End)
                {
                    _selectedIndex = _items.Count - 1;
                    EnsureIndexVisible(_selectedIndex);
                    Invalidate();
                    return true;
                }

                if (e.KeyCode == Keys.Enter)
                {
                    if (_selectedIndex >= 0 && _selectedIndex < _items.Count)
                        ItemClicked?.Invoke(this, _selectedIndex);
                    return true;
                }

                return false;
            }

            private Rectangle ListRect => new Rectangle(0, 0, Math.Max(0, Width - (_scrollBar.Visible ? _scrollBarWidth : 0)), Height);

            private int GetVisibleItemCount()
            {
                Rectangle listRect = ListRect;
                if (listRect.Height <= 0)
                    return 1;
                return Math.Max(1, (listRect.Height - 2) / _itemHeight);
            }

            private int GetMaxTopIndex()
            {
                int visible = GetVisibleItemCount();
                return Math.Max(0, _items.Count - visible);
            }

            private void UpdateScrollBar()
            {
                int visible = GetVisibleItemCount();
                int maxTop = GetMaxTopIndex();
                _scrollBar.Minimum = 0;
                _scrollBar.Maximum = maxTop;
                _scrollBar.SmallChange = 1;
                _scrollBar.LargeChange = visible;
                _scrollBar.Visible = maxTop > 0;
                _scrollBar.Width = _scrollBarWidth;
                UpdateScrollBarValue();
            }

            private void UpdateScrollBarValue()
            {
                int maxTop = GetMaxTopIndex();
                _topIndex = Math.Max(0, Math.Min(maxTop, _topIndex));
                SetTopIndexInternal(_topIndex, true);
            }

            private void SetTopIndex(int value)
            {
                int maxTop = GetMaxTopIndex();
                int v = Math.Max(0, Math.Min(maxTop, value));
                SetTopIndexInternal(v, false);
            }

            private void SetTopIndexInternal(int topIndex, bool suppressSelectionSync)
            {
                if (_scrollBar.Value == topIndex)
                    return;
                bool prev = _suppressSelectionSyncFromScroll;
                _suppressSelectionSyncFromScroll = suppressSelectionSync;
                _scrollBar.Value = topIndex;
                _suppressSelectionSyncFromScroll = prev;
            }

            private void OnScrollBarValueChanged()
            {
                int oldTop = _topIndex;
                int newTop = _scrollBar.Value;
                if (newTop == oldTop)
                    return;

                _topIndex = newTop;

                if (!_suppressSelectionSyncFromScroll)
                    SyncSelectionWithScrollDelta(newTop - oldTop);

                Invalidate();
            }

            private void SyncSelectionWithScrollDelta(int deltaTop)
            {
                if (_items.Count == 0)
                    return;

                int sel;
                if (_selectedIndex < 0)
                    sel = Math.Max(0, Math.Min(_items.Count - 1, _topIndex));
                else
                    sel = Math.Max(0, Math.Min(_items.Count - 1, _selectedIndex + deltaTop));

                _selectedIndex = sel;
                _hotIndex = sel;
            }

            private Rectangle GetItemRect(int index)
            {
                Rectangle listRect = ListRect;
                int y = 1 + ((index - _topIndex) * _itemHeight);
                return new Rectangle(listRect.Left + 1, y, listRect.Width - 2, _itemHeight);
            }

            private int HitTest(Point p)
            {
                Rectangle listRect = ListRect;
                if (!listRect.Contains(p))
                    return -1;
                int y = p.Y - 1;
                if (y < 0)
                    return -1;
                int idx = _topIndex + (y / _itemHeight);
                if (idx < 0 || idx >= _items.Count)
                    return -1;
                return idx;
            }
        }

        private sealed class KScrollBar : Control
        {
            private int _minimum;
            private int _maximum;
            private int _value;
            private int _largeChange = 10;
            private int _smallChange = 1;

            private ScrollPart _hotPart;
            private ScrollPart _pressedPart;
            private readonly Timer _repeatTimer;
            private bool _draggingThumb;
            private int _thumbDragOffsetY;

            public event Action<int> LineStepRequested;

            public KScrollBar()
            {
                SetStyle(
                    ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw,
                    true);

                Width = 14;
                Colors = KComboBoxColorScheme.CreateLight();

                _repeatTimer = new Timer { Interval = 50 };
                _repeatTimer.Tick += (_, __) =>
                {
                    if (_pressedPart == ScrollPart.UpButton)
                        Value -= SmallChange;
                    else if (_pressedPart == ScrollPart.DownButton)
                        Value += SmallChange;
                    else if (_pressedPart == ScrollPart.TrackUp)
                        Value -= LargeChange;
                    else if (_pressedPart == ScrollPart.TrackDown)
                        Value += LargeChange;
                };
            }

            public KComboBoxColorScheme Colors { get; set; }

            [DefaultValue(0)]
            public int Minimum
            {
                get => _minimum;
                set
                {
                    _minimum = value;
                    if (_value < _minimum) _value = _minimum;
                    Invalidate();
                }
            }

            [DefaultValue(0)]
            public int Maximum
            {
                get => _maximum;
                set
                {
                    _maximum = value;
                    if (_value > _maximum) _value = _maximum;
                    Invalidate();
                }
            }

            [DefaultValue(0)]
            public int Value
            {
                get => _value;
                set
                {
                    int v = Math.Max(_minimum, Math.Min(_maximum, value));
                    if (_value == v)
                        return;
                    _value = v;
                    Invalidate();
                    ValueChanged?.Invoke(this, EventArgs.Empty);
                }
            }

            [DefaultValue(10)]
            public int LargeChange
            {
                get => _largeChange;
                set => _largeChange = Math.Max(1, value);
            }

            [DefaultValue(1)]
            public int SmallChange
            {
                get => _smallChange;
                set => _smallChange = Math.Max(1, value);
            }

            public event EventHandler ValueChanged;

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                if (_hotPart != ScrollPart.None)
                {
                    _hotPart = ScrollPart.None;
                    Invalidate();
                }
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                if (_draggingThumb)
                {
                    Rectangle track = TrackRect;
                    Rectangle thumb = ThumbRect;
                    if (track.Height <= 0 || thumb.Height <= 0)
                        return;

                    int thumbHeight = thumb.Height;
                    int maxThumbTop = track.Bottom - thumbHeight;
                    int newThumbTop = e.Y - _thumbDragOffsetY;
                    newThumbTop = Math.Max(track.Top, Math.Min(maxThumbTop, newThumbTop));

                    int denom = Math.Max(1, maxThumbTop - track.Top);
                    double t = (newThumbTop - track.Top) / (double)denom;
                    int range = Math.Max(0, _maximum - _minimum);
                    int newValue = _minimum + (int)Math.Round(range * t);
                    Value = newValue;
                    return;
                }

                ScrollPart hit = HitTest(e.Location);
                if (hit != _hotPart)
                {
                    _hotPart = hit;
                    Invalidate();
                }
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Button != MouseButtons.Left)
                    return;
                _pressedPart = HitTest(e.Location);

                if (_pressedPart == ScrollPart.Thumb)
                {
                    Rectangle thumb = ThumbRect;
                    _draggingThumb = true;
                    _thumbDragOffsetY = e.Y - thumb.Top;
                    Capture = true;
                    Invalidate();
                    return;
                }

                ApplyPress(_pressedPart);
                if (_pressedPart == ScrollPart.TrackUp || _pressedPart == ScrollPart.TrackDown)
                    _repeatTimer.Start();
                Invalidate();
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e);
                _repeatTimer.Stop();
                if (_draggingThumb)
                {
                    _draggingThumb = false;
                    Capture = false;
                }
                _pressedPart = ScrollPart.None;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                Graphics g = e.Graphics;
                Rectangle bounds = ClientRectangle;

                using (var b = new SolidBrush(Colors.ScrollBarBackground))
                    g.FillRectangle(b, bounds);

                Rectangle up = UpButtonRect;
                Rectangle down = DownButtonRect;
                Rectangle track = TrackRect;
                Rectangle thumb = ThumbRect;

                DrawPart(g, up, ScrollPart.UpButton);
                DrawPart(g, down, ScrollPart.DownButton);

                using (var b = new SolidBrush(Colors.ScrollBarTrack))
                    g.FillRectangle(b, track);

                DrawThumb(g, thumb);
            }

            private void DrawPart(Graphics g, Rectangle rect, ScrollPart part)
            {
                bool hot = _hotPart == part;
                bool pressed = _pressedPart == part;

                Color bg = Colors.ScrollBarButtonBackground;
                if (pressed) bg = Colors.ScrollBarButtonPressed;
                else if (hot) bg = Colors.ScrollBarButtonHot;

                using (var b = new SolidBrush(bg))
                    g.FillRectangle(b, rect);

                using (var p = new Pen(Colors.DropDownBorder))
                    g.DrawRectangle(p, new Rectangle(rect.X, rect.Y, rect.Width - 1, rect.Height - 1));

                DrawScrollArrow(g, rect, part == ScrollPart.UpButton);
            }

            private void DrawThumb(Graphics g, Rectangle rect)
            {
                if (rect.Height <= 0)
                    return;
                bool hot = _hotPart == ScrollPart.Thumb;
                bool pressed = _pressedPart == ScrollPart.Thumb;

                Color bg = Colors.ScrollBarThumb;
                if (pressed) bg = Colors.ScrollBarThumbPressed;
                else if (hot) bg = Colors.ScrollBarThumbHot;

                using (var b = new SolidBrush(bg))
                    g.FillRectangle(b, rect);

                using (var p = new Pen(Colors.DropDownBorder))
                    g.DrawRectangle(p, new Rectangle(rect.X, rect.Y, rect.Width - 1, rect.Height - 1));
            }

            private void DrawScrollArrow(Graphics g, Rectangle rect, bool up)
            {
                int w = Math.Max(6, rect.Width - 6);
                int h = Math.Max(4, (rect.Height - 6) / 2);

                int cx = rect.Left + rect.Width / 2;
                int cy = rect.Top + rect.Height / 2;

                int left = cx - w / 2;
                int top = cy - h / 2;

                Point p1, p2, p3;
                if (up)
                {
                    p1 = new Point(left, top + h);
                    p2 = new Point(left + w, top + h);
                    p3 = new Point(left + w / 2, top);
                }
                else
                {
                    p1 = new Point(left, top);
                    p2 = new Point(left + w, top);
                    p3 = new Point(left + w / 2, top + h);
                }

                using (var b = new SolidBrush(Colors.ScrollBarArrow))
                    g.FillPolygon(b, new[] { p1, p2, p3 });
            }

            private void ApplyPress(ScrollPart part)
            {
                if (part == ScrollPart.UpButton)
                {
                    LineStepRequested?.Invoke(-1);
                    return;
                }
                if (part == ScrollPart.DownButton)
                {
                    LineStepRequested?.Invoke(1);
                    return;
                }
                if (part == ScrollPart.TrackUp)
                    Value -= LargeChange;
                else if (part == ScrollPart.TrackDown)
                    Value += LargeChange;
            }

            private int ButtonExtent => Math.Min(Width, Math.Max(10, Width));

            private Rectangle UpButtonRect => new Rectangle(0, 0, Width, ButtonExtent);
            private Rectangle DownButtonRect => new Rectangle(0, Height - ButtonExtent, Width, ButtonExtent);
            private Rectangle TrackRect => new Rectangle(0, ButtonExtent, Width, Height - (ButtonExtent * 2));

            private Rectangle ThumbRect
            {
                get
                {
                    Rectangle track = TrackRect;
                    if (track.Height <= 0)
                        return Rectangle.Empty;

                    int range = Math.Max(1, _maximum - _minimum + 1);
                    int view = Math.Max(1, _largeChange);
                    int thumbHeight = (int)Math.Round(track.Height * Math.Min(1.0, view / (double)(range + view)));
                    thumbHeight = Math.Max(18, Math.Min(track.Height, thumbHeight));

                    int maxThumbTop = track.Bottom - thumbHeight;
                    if (_maximum <= _minimum)
                        return new Rectangle(0, track.Top, Width, thumbHeight);

                    double t = (_value - _minimum) / (double)Math.Max(1, _maximum - _minimum);
                    int top = track.Top + (int)Math.Round((maxThumbTop - track.Top) * t);
                    top = Math.Max(track.Top, Math.Min(maxThumbTop, top));
                    return new Rectangle(0, top, Width, thumbHeight);
                }
            }

            private ScrollPart HitTest(Point p)
            {
                if (UpButtonRect.Contains(p))
                    return ScrollPart.UpButton;
                if (DownButtonRect.Contains(p))
                    return ScrollPart.DownButton;

                Rectangle thumb = ThumbRect;
                if (thumb.Contains(p))
                    return ScrollPart.Thumb;

                Rectangle track = TrackRect;
                if (!track.Contains(p))
                    return ScrollPart.None;

                if (p.Y < thumb.Top)
                    return ScrollPart.TrackUp;
                if (p.Y > thumb.Bottom)
                    return ScrollPart.TrackDown;
                return ScrollPart.None;
            }

            private enum ScrollPart
            {
                None = 0,
                UpButton,
                DownButton,
                TrackUp,
                TrackDown,
                Thumb
            }
        }
    }

    public enum KComboBoxDropDownStyle
    {
        DropDown = 1,
        DropDownList = 2
    }

    public sealed class KComboBoxColorScheme
    {
        public Color Background { get; set; }
        public Color BackgroundDisabled { get; set; }
        public Color Border { get; set; }
        public Color BorderHot { get; set; }
        public Color BorderDisabled { get; set; }
        public Color FocusRect { get; set; }

        public Color Text { get; set; }
        public Color TextDisabled { get; set; }
        public Color Caret { get; set; }

        public Color ButtonBackground { get; set; }
        public Color ButtonBackgroundHot { get; set; }
        public Color ButtonBackgroundPressed { get; set; }
        public Color ButtonBackgroundDisabled { get; set; }
        public Color ButtonSeparator { get; set; }
        public Color Arrow { get; set; }
        public Color ArrowDisabled { get; set; }

        public Color SelectionBackground { get; set; }
        public Color SelectionText { get; set; }

        public Color DropDownBackground { get; set; }
        public Color DropDownBorder { get; set; }
        public Color DropDownItemHover { get; set; }
        public Color DropDownItemSelected { get; set; }
        public Color DropDownItemText { get; set; }
        public Color DropDownItemTextSelected { get; set; }

        public int ScrollBarWidth { get; set; } = 14;
        public Color ScrollBarBackground { get; set; }
        public Color ScrollBarTrack { get; set; }
        public Color ScrollBarThumb { get; set; }
        public Color ScrollBarThumbHot { get; set; }
        public Color ScrollBarThumbPressed { get; set; }
        public Color ScrollBarButtonBackground { get; set; }
        public Color ScrollBarButtonHot { get; set; }
        public Color ScrollBarButtonPressed { get; set; }
        public Color ScrollBarArrow { get; set; }

        public static KComboBoxColorScheme CreateLight()
        {
            return new KComboBoxColorScheme
            {
                Background = Color.White,
                BackgroundDisabled = Color.FromArgb(245, 245, 245),
                Border = Color.FromArgb(180, 180, 180),
                BorderHot = Color.FromArgb(86, 157, 229),
                BorderDisabled = Color.FromArgb(200, 200, 200),
                FocusRect = Color.FromArgb(86, 157, 229),

                Text = Color.FromArgb(32, 32, 32),
                TextDisabled = Color.FromArgb(140, 140, 140),
                Caret = Color.FromArgb(32, 32, 32),

                ButtonBackground = Color.FromArgb(245, 245, 245),
                ButtonBackgroundHot = Color.FromArgb(235, 235, 235),
                ButtonBackgroundPressed = Color.FromArgb(225, 225, 225),
                ButtonBackgroundDisabled = Color.FromArgb(240, 240, 240),
                ButtonSeparator = Color.FromArgb(200, 200, 200),
                Arrow = Color.FromArgb(80, 80, 80),
                ArrowDisabled = Color.FromArgb(150, 150, 150),

                SelectionBackground = Color.FromArgb(51, 153, 255),
                SelectionText = Color.White,

                DropDownBackground = Color.White,
                DropDownBorder = Color.FromArgb(180, 180, 180),
                DropDownItemHover = Color.FromArgb(240, 248, 255),
                DropDownItemSelected = Color.FromArgb(51, 153, 255),
                DropDownItemText = Color.FromArgb(32, 32, 32),
                DropDownItemTextSelected = Color.White,

                ScrollBarBackground = Color.FromArgb(250, 250, 250),
                ScrollBarTrack = Color.FromArgb(245, 245, 245),
                ScrollBarThumb = Color.FromArgb(210, 210, 210),
                ScrollBarThumbHot = Color.FromArgb(190, 190, 190),
                ScrollBarThumbPressed = Color.FromArgb(170, 170, 170),
                ScrollBarButtonBackground = Color.FromArgb(245, 245, 245),
                ScrollBarButtonHot = Color.FromArgb(235, 235, 235),
                ScrollBarButtonPressed = Color.FromArgb(225, 225, 225),
                ScrollBarArrow = Color.FromArgb(80, 80, 80)
            };
        }
    }

    public sealed class KComboBoxDrawItemEventArgs : EventArgs
    {
        public KComboBoxDrawItemEventArgs(Graphics graphics, Rectangle bounds, int index, object item, bool selected, bool hot, Font font, KComboBoxColorScheme colors)
        {
            Graphics = graphics ?? throw new ArgumentNullException(nameof(graphics));
            Bounds = bounds;
            Index = index;
            Item = item;
            Selected = selected;
            Hot = hot;
            Font = font ?? Control.DefaultFont;
            Colors = colors ?? throw new ArgumentNullException(nameof(colors));
        }

        public Graphics Graphics { get; }
        public Rectangle Bounds { get; }
        public int Index { get; }
        public object Item { get; }
        public bool Selected { get; }
        public bool Hot { get; }
        public Font Font { get; }
        public KComboBoxColorScheme Colors { get; }

        public bool Handled { get; set; }

        public void DrawDefault()
        {
            Color back = Colors.DropDownBackground;
            Color fore = Colors.DropDownItemText;

            if (Selected)
            {
                back = Colors.DropDownItemSelected;
                fore = Colors.DropDownItemTextSelected;
            }
            else if (Hot)
            {
                back = Colors.DropDownItemHover;
            }

            using (var b = new SolidBrush(back))
                Graphics.FillRectangle(b, Bounds);

            string text = Item?.ToString() ?? string.Empty;
            Rectangle textRect = new Rectangle(Bounds.Left + 6, Bounds.Top, Bounds.Width - 12, Bounds.Height);
            TextRenderer.DrawText(Graphics, text, Font, textRect, fore,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            Handled = true;
        }
    }
}

