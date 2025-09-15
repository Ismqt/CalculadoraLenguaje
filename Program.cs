using System;
using System.IO;

using Antlr4.Runtime;

using CalculadoraLenguaje;  // <- por <Package>

class Program
{
    static int Main(string[] args)
    {
        try
        {
            string source = args.Length == 0
                ? @"
                    declare i x = 2 + 3 * 4;
                    declare f y = 3.5;
                    set x = x + 1;
                    show x;          // 15
                    give y + x;      // 18.5
                    set x = (x ^ 2) % 7;
                    show x;
                    show ""Hola, Ismael"";
                  "
                : File.ReadAllText(args[0]);

            var input = new AntlrInputStream(source);
            var lexer = new SimpleCalcLexer(input);
            var tokens = new CommonTokenStream(lexer);
            var parser = new SimpleCalcParser(tokens);

            var tree = parser.program();
            var eval = new EvalVisitor();
            eval.Visit(tree);

            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }
}
