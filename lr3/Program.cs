using System;
using System.Collections.Generic;
using System.Linq;

// Класс для представления узла в дереве выражения
class ExpressionNode
{
    public string Operator { get; set; }
    public string VariableName { get; set; }
    public ExpressionNode Left { get; set; }
    public ExpressionNode Right { get; set; }

    // Метод вычисления значения узла
    public bool Evaluate(Dictionary<string, bool> variables)
    {
        switch (Operator)
        {
            case "VAR":
                return variables[VariableName];
            case "!":
                return !Left.Evaluate(variables);
            case "&":
                return Left.Evaluate(variables) && Right.Evaluate(variables);
            case "|":
                return Left.Evaluate(variables) || Right.Evaluate(variables);
            case "->": // Implication
                return !Left.Evaluate(variables) || Right.Evaluate(variables);
            default:
                throw new InvalidOperationException($"Неизвестный оператор: {Operator}");
        }
    }
}

// Класс, содержащий логику парсинга и проверки
class LogicalExpressionChecker
{
    private string _expression;
    private int _position;
    private List<string> _variables;

    // Главный метод, запускающий проверку
    public void Check()
    {
        Console.Write("Введите логическое выражение (A, B, C; !, &, |, ->): ");
        _expression = Console.ReadLine().Replace(" ", "").ToUpper();
        _position = 0;
        _variables = new List<string>();

        try
        {
            // 1. Парсинг выражения в дерево
            ExpressionNode rootNode = ParseExpression();

            // 2. Определение переменных, которые нашел парсер
            FindVariablesInTree(rootNode);

            if (_variables.Count == 0)
            {
                Console.WriteLine("Переменные не найдены.");
                return;
            }

            // 3. Генерация таблицы истинности и проверка
            CheckTruthTable(rootNode);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка при обработке выражения: {ex.Message}");
        }
    }

    private void FindVariablesInTree(ExpressionNode node)
    {
        if (node == null) return;
        if (node.Operator == "VAR" && !_variables.Contains(node.VariableName))
        {
            _variables.Add(node.VariableName);
        }
        FindVariablesInTree(node.Left);
        FindVariablesInTree(node.Right);
    }

    private void CheckTruthTable(ExpressionNode rootNode)
    {
        bool allTrue = true;
        bool allFalse = true;
        int varCount = _variables.Count;
        var variables = new Dictionary<string, bool>();

        // Перебор всех 2^N комбинаций
        for (int i = 0; i < Math.Pow(2, varCount); i++)
        {
            // Установка значений переменных для текущей итерации
            for (int j = 0; j < varCount; j++)
            {
                variables[_variables[j]] = ((i >> j) & 1) == 1;
            }

            bool result = rootNode.Evaluate(variables);

            if (result)
            {
                allFalse = false;
            }
            else
            {
                allTrue = false;
            }

            // Ранний выход, если результат уже очевиден
            if (!allTrue && !allFalse) break;
        }

        Console.WriteLine("\n--- Результат проверки ---");
        if (allTrue)
        {
            Console.WriteLine("Выражение является **тавтологией** (всегда истинно).");
        }
        else if (allFalse)
        {
            Console.WriteLine("Выражение является **противоречием** (всегда ложно).");
        }
        else
        {
            Console.WriteLine("Выражение **выполнимо** (может быть как истинным, так и ложным).");
        }
    }

    // --- Методы парсера (упрощенный рекурсивный спуск) ---

    private ExpressionNode ParseExpression()
    {
        // Уровень приоритета 1: Импликация A -> B
        ExpressionNode left = ParseTerm();
        while (_position < _expression.Length && Peek() == '-' && Peek(1) == '>')
        {
            Move(2); // Пропускаем "->"
            left = new ExpressionNode { Operator = "->", Left = left, Right = ParseTerm() };
        }
        return left;
    }

    private ExpressionNode ParseTerm()
    {
        // Уровень приоритета 2: Дизъюнкция (OR) |
        ExpressionNode left = ParseFactor();
        while (_position < _expression.Length && Peek() == '|')
        {
            Move(1);
            left = new ExpressionNode { Operator = "|", Left = left, Right = ParseFactor() };
        }
        return left;
    }

    private ExpressionNode ParseFactor()
    {
        // Уровень приоритета 3: Конъюнкция (AND) &
        ExpressionNode left = ParseUnary();
        while (_position < _expression.Length && Peek() == '&')
        {
            Move(1);
            left = new ExpressionNode { Operator = "&", Left = left, Right = ParseUnary() };
        }
        return left;
    }

    private ExpressionNode ParseUnary()
    {
        // Уровень приоритета 4: Отрицание (NOT) ! и скобки
        if (Peek() == '!')
        {
            Move(1);
            return new ExpressionNode { Operator = "!", Left = ParseUnary() };
        }
        else if (Peek() == '(')
        {
            Move(1); // Пропускаем (
            ExpressionNode node = ParseExpression(); // Рекурсивный вызов для содержимого скобок
            if (Peek() == ')')
            {
                Move(1); // Пропускаем )
            }
            else
            {
                throw new Exception("Отсутствует закрывающая скобка ')'");
            }
            return node;
        }
        else if (char.IsLetter(Peek()))
        {
            // Переменная (A, B, C)
            char varName = Peek();
            Move(1);
            return new ExpressionNode { Operator = "VAR", VariableName = varName.ToString() };
        }
        throw new Exception($"Неожиданный символ: {Peek()}");
    }

    // Вспомогательные методы для управления позицией в строке
    private char Peek(int offset = 0)
    {
        if (_position + offset < _expression.Length)
            return _expression[_position + offset];
        return '\0';
    }

    private void Move(int count)
    {
        _position += count;
    }
}

class Program
{
    static void Main()
    {
        var checker = new LogicalExpressionChecker();
        checker.Check();
    }
}
