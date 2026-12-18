using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace LaNieve.Avalonia.Controls;

public partial class CalculatorControl : UserControl
{
    private string _current = "0";
    private string? _operator;
    private double? _stored;

    public CalculatorControl()
    {
        InitializeComponent();
        KeyDown += Calculator_KeyDown;
    }

    public string CurrentValue => DisplayBox.Text;

    private void Calculator_KeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.D0: case Key.NumPad0: DigitPressed("0"); e.Handled = true; break;
            case Key.D1: case Key.NumPad1: DigitPressed("1"); e.Handled = true; break;
            case Key.D2: case Key.NumPad2: DigitPressed("2"); e.Handled = true; break;
            case Key.D3: case Key.NumPad3: DigitPressed("3"); e.Handled = true; break;
            case Key.D4: case Key.NumPad4: DigitPressed("4"); e.Handled = true; break;
            case Key.D5: case Key.NumPad5: DigitPressed("5"); e.Handled = true; break;
            case Key.D6: case Key.NumPad6: DigitPressed("6"); e.Handled = true; break;
            case Key.D7: case Key.NumPad7: DigitPressed("7"); e.Handled = true; break;
            case Key.D8: case Key.NumPad8: DigitPressed("8"); e.Handled = true; break;
            case Key.D9: case Key.NumPad9: DigitPressed("9"); e.Handled = true; break;
            case Key.Add: case Key.OemPlus: OperatorPressed("+"); e.Handled = true; break;
            case Key.Subtract: case Key.OemMinus: OperatorPressed("-"); e.Handled = true; break;
            case Key.Multiply: OperatorPressed("×"); e.Handled = true; break;
            case Key.Divide: OperatorPressed("÷"); e.Handled = true; break;
            case Key.Enter: EqualsPressed(); e.Handled = true; break;
            case Key.Escape: ClearPressed(); e.Handled = true; break;
            case Key.Back: BackspacePressed(); e.Handled = true; break;
            case Key.Decimal: case Key.OemPeriod: DigitPressed("."); e.Handled = true; break;
        }
    }

    private void Digit_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button btn)
        {
            var digit = btn.Content?.ToString() ?? "0";
            DigitPressed(digit);
        }
    }

    private void Operator_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button btn)
        {
            var op = btn.Content?.ToString() ?? "+";
            OperatorPressed(op);
        }
    }

    private void Equals_Click(object? sender, RoutedEventArgs e) => EqualsPressed();
    private void Clear_Click(object? sender, RoutedEventArgs e) => ClearPressed();

    private void DigitPressed(string digit)
    {
        _current = _current == "0" ? digit : _current + digit;
        DisplayBox.Text = _current;
    }

    private void OperatorPressed(string op)
    {
        if (double.TryParse(_current, out var value))
        {
            if (_stored is not null && _operator is not null)
                ApplyPending(value);
            else
                _stored = value;
        }
        _operator = op;
        _current = "0";
    }

    private void EqualsPressed()
    {
        if (_stored is null || _operator is null) return;
        if (!double.TryParse(_current, out var value)) return;
        ApplyPending(value);
        _operator = null;
        _stored = null;
    }

    private void ClearPressed()
    {
        _current = "0";
        _operator = null;
        _stored = null;
        DisplayBox.Text = "0";
    }

    private void BackspacePressed()
    {
        if (_current.Length > 1)
        {
            _current = _current[..^1];
            if (_current is "-" or "") _current = "0";
        }
        else
        {
            _current = "0";
        }
        DisplayBox.Text = _current;
    }

    private void ApplyPending(double value)
    {
        if (_stored is null || _operator is null) return;
        var result = _operator switch
        {
            "+" => _stored.Value + value,
            "-" => _stored.Value - value,
            "×" => _stored.Value * value,
            "÷" => value == 0 ? 0 : _stored.Value / value,
            _ => value
        };
        _current = result.ToString("G");
        DisplayBox.Text = _current;
        _stored = result;
    }
}
