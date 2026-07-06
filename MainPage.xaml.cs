using System.Globalization;

namespace Calculadora;

public partial class MainPage : ContentPage
{
    // Cultura fija para que el separador decimal sea siempre la coma en pantalla
    private static readonly CultureInfo Culture = new("es-ES");

    private string _currentEntry = "0";   // Numero que se esta escribiendo
    private double _accumulator = 0;       // Valor acumulado
    private string? _pendingOperator;      // Operador pendiente (+, −, ×, ÷)
    private bool _startNewEntry = true;    // Si el proximo digito reinicia la entrada
    private bool _hasResult = false;       // Si el visor muestra un resultado ya calculado

    public MainPage()
    {
        InitializeComponent();
        UpdateDisplay();
    }

    // --- Digitos 0-9 ---
    private void OnDigitClicked(object? sender, EventArgs e)
    {
        var digit = ((Button)sender!).CommandParameter?.ToString() ?? "0";

        if (_startNewEntry || _currentEntry == "0" || _hasResult)
        {
            _currentEntry = digit;
            _startNewEntry = false;
            _hasResult = false;
        }
        else
        {
            _currentEntry += digit;
        }

        UpdateDisplay();
    }

    // --- Separador decimal ---
    private void OnDecimalClicked(object? sender, EventArgs e)
    {
        if (_startNewEntry || _hasResult)
        {
            _currentEntry = "0.";
            _startNewEntry = false;
            _hasResult = false;
        }
        else if (!_currentEntry.Contains('.'))
        {
            _currentEntry += ".";
        }

        UpdateDisplay();
    }

    // --- Operadores + − × ÷ ---
    private void OnOperatorClicked(object? sender, EventArgs e)
    {
        var op = ((Button)sender!).CommandParameter?.ToString();
        if (op is null) return;

        // Si ya hay una operacion pendiente, la resolvemos en cadena
        if (_pendingOperator is not null && !_startNewEntry)
        {
            if (!TryApplyPending()) return; // Error controlado (ej. division por cero)
        }
        else
        {
            _accumulator = ParseCurrent();
        }

        _pendingOperator = op;
        _startNewEntry = true;
        _hasResult = false;
        ExpressionLabel.Text = $"{FormatNumber(_accumulator)} {op}";
    }

    // --- Igual ---
    private void OnEqualsClicked(object? sender, EventArgs e)
    {
        if (_pendingOperator is null) return;

        var right = ParseCurrent();
        ExpressionLabel.Text = $"{FormatNumber(_accumulator)} {_pendingOperator} {FormatNumber(right)} =";

        if (!TryApplyPending())
            return; // Se mostro el mensaje de error

        _pendingOperator = null;
        _hasResult = true;
        _startNewEntry = true;
        UpdateDisplay();
    }

    // --- C: limpiar todo ---
    private void OnClearClicked(object? sender, EventArgs e)
    {
        _currentEntry = "0";
        _accumulator = 0;
        _pendingOperator = null;
        _startNewEntry = true;
        _hasResult = false;
        ExpressionLabel.Text = string.Empty;
        UpdateDisplay();
    }

    // --- Retroceso: borra el ultimo digito ---
    private void OnBackspaceClicked(object? sender, EventArgs e)
    {
        if (_hasResult || _startNewEntry) return;

        if (_currentEntry.Length <= 1 || (_currentEntry.Length == 2 && _currentEntry.StartsWith('-')))
            _currentEntry = "0";
        else
            _currentEntry = _currentEntry[..^1];

        UpdateDisplay();
    }

    // --- Cambio de signo ---
    private void OnSignClicked(object? sender, EventArgs e)
    {
        if (_currentEntry == "0") return;

        _currentEntry = _currentEntry.StartsWith('-')
            ? _currentEntry[1..]
            : "-" + _currentEntry;

        UpdateDisplay();
    }

    // --- Porcentaje ---
    private void OnPercentClicked(object? sender, EventArgs e)
    {
        var value = ParseCurrent();

        // Si hay operacion pendiente, el % es relativo al acumulado (comportamiento estandar)
        if (_pendingOperator is not null)
            value = _accumulator * value / 100;
        else
            value = value / 100;

        _currentEntry = value.ToString(CultureInfo.InvariantCulture);
        _hasResult = false;
        UpdateDisplay();
    }

    // --- Aplica la operacion pendiente; devuelve false si hubo error ---
    private bool TryApplyPending()
    {
        var right = ParseCurrent();
        double result;

        switch (_pendingOperator)
        {
            case "+": result = _accumulator + right; break;
            case "−": result = _accumulator - right; break;
            case "×": result = _accumulator * right; break;
            case "÷":
                if (right == 0)
                {
                    ShowError("No se puede dividir entre 0");
                    return false;
                }
                result = _accumulator / right;
                break;
            default:
                result = right;
                break;
        }

        _accumulator = result;
        _currentEntry = result.ToString(CultureInfo.InvariantCulture);
        return true;
    }

    // --- Convierte el texto del visor a numero de forma segura ---
    private double ParseCurrent()
    {
        return double.TryParse(_currentEntry, NumberStyles.Any,
            CultureInfo.InvariantCulture, out var value)
            ? value
            : 0;
    }

    // --- Formatea un numero para mostrarlo (coma decimal, sin ceros sobrantes) ---
    private static string FormatNumber(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            return "Error";

        // Hasta 10 decimales significativos, sin ceros a la derecha
        return value.ToString("0.##########", Culture);
    }

    private void UpdateDisplay()
    {
        var value = ParseCurrent();
        // Mientras se escribe (ej. "0." o "12.") mostramos el texto tal cual
        ResultLabel.Text = _currentEntry.EndsWith('.')
            ? _currentEntry.Replace(".", ",")
            : FormatNumber(value);
    }

    private void ShowError(string message)
    {
        ResultLabel.Text = "Error";
        ExpressionLabel.Text = message;
        _currentEntry = "0";
        _accumulator = 0;
        _pendingOperator = null;
        _startNewEntry = true;
        _hasResult = false;
    }
}
