using System;
using System.Collections.Generic;
using System.Globalization;

namespace atividade485
{
    internal class Program
    {
        // Pseudocódigo detalhado:
        // 1. Ler a expressão do usuário como string.
        // 2. Normalizar entrada: remover espaços, substituir vírgula por ponto.
        // 3. Tokenizar a expressão em números, operadores e parênteses.
        //    - Reconhecer números (inteiros e decimais).
        //    - Reconhecer operadores: +, -, *, /, ^.
        //    - Tratar o sinal negativo como unário quando apropriado:
        //      * Se '-' estiver no início ou após '(' ou outro operador, é unário.
        //      * Se unário seguido de número: incorporar o sinal ao número.
        //      * Se unário seguido de '(': inserir '0' antes do '-' para manter binaridade.
        // 4. Converter tokens em RPN (notação polonesa reversa) usando o algoritmo shunting-yard:
        //    - Pilha de operadores e fila de saída.
        //    - Precedência: ^ (mais alta, associatividade direita), * e /, + e -.
        //    - Parênteses controlam empilhamento/desempilhamento.
        // 5. Avaliar a RPN:
        //    - Usar pilha de valores, para cada token:
        //      * Se número: push.
        //      * Se operador binário: pop dois valores, aplicar operação e push resultado.
        //    - Tratar divisão por zero.
        // 6. Exibir o resultado formatado (usar cultura invariant para consistência).
        // 7. Loopar até usuário desejar sair (opcional): aqui repete até entrada vazia ou "sair".
        //
        // Implementação segue este fluxo e imprime mensagens de erro amigáveis em casos inválidos.

        static void Main(string[] args)
        {
            Console.WriteLine("Calculadora: escreva uma expressão e pressione Enter. Digite 'sair' para encerrar.");
            while (true)
            {
                Console.Write("> ");
                var input = Console.ReadLine();
                if (input == null) break;
                input = input.Trim();
                if (string.Equals(input, "sair", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(input))
                {
                    break;
                }

                try
                {
                    var normalized = Normalize(input);
                    var tokens = Tokenize(normalized);
                    var rpn = ToRpn(tokens);
                    var result = EvaluateRpn(rpn);
                    Console.WriteLine(result.ToString(CultureInfo.InvariantCulture));
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Erro: {ex.Message}");
                }
            }
        }

        private static string Normalize(string s)
        {
            // remover espaços e aceitar vírgula como separador decimal
            return s.Replace(" ", string.Empty).Replace(',', '.');
        }

        private static List<string> Tokenize(string expr)
        {
            var tokens = new List<string>();
            int i = 0;
            string prev = null;
            while (i < expr.Length)
            {
                char c = expr[i];

                if (char.IsDigit(c) || c == '.')
                {
                    int start = i;
                    bool hasDot = c == '.';
                    i++;
                    while (i < expr.Length && (char.IsDigit(expr[i]) || (expr[i] == '.' && !hasDot)))
                    {
                        if (expr[i] == '.') hasDot = true;
                        i++;
                    }
                    tokens.Add(expr.Substring(start, i - start));
                    prev = "num";
                    continue;
                }

                if (c == '+' || c == '*' || c == '/' || c == '^')
                {
                    tokens.Add(c.ToString());
                    prev = "op";
                    i++;
                    continue;
                }

                if (c == '-')
                {
                    // verificar se unário
                    bool isUnary = prev == null || prev == "op" || prev == "(";
                    if (isUnary)
                    {
                        // se seguido por número, incorporar o sinal ao número
                        if (i + 1 < expr.Length && (char.IsDigit(expr[i + 1]) || expr[i + 1] == '.'))
                        {
                            int start = i;
                            i++; // consumir '-'
                            bool hasDot = false;
                            while (i < expr.Length && (char.IsDigit(expr[i]) || (expr[i] == '.' && !hasDot)))
                            {
                                if (expr[i] == '.') hasDot = true;
                                i++;
                            }
                            tokens.Add(expr.Substring(start, i - start));
                            prev = "num";
                            continue;
                        }
                        // se seguido de '(' inserir 0 e '-' para tornar binário
                        if (i + 1 < expr.Length && expr[i + 1] == '(')
                        {
                            tokens.Add("0");
                            tokens.Add("-");
                            prev = "op";
                            i++;
                            continue;
                        }
                        // caso inesperado, tratar como operador
                        tokens.Add("-");
                        prev = "op";
                        i++;
                        continue;
                    }
                    else
                    {
                        tokens.Add("-");
                        prev = "op";
                        i++;
                        continue;
                    }
                }

                if (c == '(' || c == ')')
                {
                    tokens.Add(c.ToString());
                    prev = c == '(' ? "(" : ")";
                    i++;
                    continue;
                }

                throw new Exception($"Caractere inválido: '{c}'");
            }

            return tokens;
        }

        private static int Precedence(string op)
        {
            return op switch
            {
                "^" => 4,
                "*" or "/" => 3,
                "+" or "-" => 2,
                _ => 0,
            };
        }

        private static bool IsRightAssociative(string op)
        {
            return op == "^";
        }

        private static List<string> ToRpn(List<string> tokens)
        {
            var output = new List<string>();
            var ops = new Stack<string>();

            foreach (var token in tokens)
            {
                if (double.TryParse(token, NumberStyles.Number, CultureInfo.InvariantCulture, out _))
                {
                    output.Add(token);
                    continue;
                }

                if (token == "+" || token == "-" || token == "*" || token == "/" || token == "^")
                {
                    while (ops.Count > 0)
                    {
                        var top = ops.Peek();
                        if (top == "(") break;
                        int pTop = Precedence(top);
                        int pTok = Precedence(token);
                        if (pTop > pTok || (pTop == pTok && !IsRightAssociative(token)))
                        {
                            output.Add(ops.Pop());
                            continue;
                        }
                        break;
                    }
                    ops.Push(token);
                    continue;
                }

                if (token == "(")
                {
                    ops.Push(token);
                    continue;
                }

                if (token == ")")
                {
                    bool found = false;
                    while (ops.Count > 0)
                    {
                        var t = ops.Pop();
                        if (t == "(")
                        {
                            found = true;
                            break;
                        }
                        output.Add(t);
                    }
                    if (!found) throw new Exception("Parênteses desbalanceados.");
                    continue;
                }

                throw new Exception($"Token inválido durante conversão para RPN: {token}");
            }

            while (ops.Count > 0)
            {
                var t = ops.Pop();
                if (t == "(" || t == ")") throw new Exception("Parênteses desbalanceados.");
                output.Add(t);
            }

            return output;
        }

        private static double EvaluateRpn(List<string> rpn)
        {
            var stack = new Stack<double>();
            foreach (var token in rpn)
            {
                if (double.TryParse(token, NumberStyles.Number, CultureInfo.InvariantCulture, out double value))
                {
                    stack.Push(value);
                    continue;
                }

                if (token == "+" || token == "-" || token == "*" || token == "/" || token == "^")
                {
                    if (stack.Count < 2) throw new Exception("Expressão inválida.");
                    double b = stack.Pop();
                    double a = stack.Pop();
                    double res = token switch
                    {
                        "+" => a + b,
                        "-" => a - b,
                        "*" => a * b,
                        "/" => b == 0 ? throw new DivideByZeroException("Divisão por zero.") : a / b,
                        "^" => Math.Pow(a, b),
                        _ => throw new Exception("Operador desconhecido."),
                    };
                    stack.Push(res);
                    continue;
                }

                throw new Exception($"Token inválido durante avaliação: {token}");
            }

            if (stack.Count != 1) throw new Exception("Expressão inválida.");
            return stack.Pop();
        }
    }
}
