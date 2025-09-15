using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CalculadoraLenguaje
{

    public class EvalVisitor : SimpleCalcBaseVisitor<EvalVisitor.Value>
    {
        public enum Kind { Number, String, Bool, Null }

        public readonly struct Value
        {
            public Kind Type { get; }
            public double N { get; }
            public string? S { get; }   // string es nullable para evitar warnings con <Nullable>enable
            public bool B { get; }

            private Value(Kind t, double n, string? s, bool b)
            { Type = t; N = n; S = s; B = b; }

            public static Value Num(double x) => new(Kind.Number, x, null, false);
            public static Value Str(string s) => new(Kind.String, 0, s, false);
            public static Value Bool(bool b) => new(Kind.Bool, 0, null, b);
            public static Value Null() => new(Kind.Null, 0, null, false);

            public override string ToString() => Type switch
            {
                Kind.Number => N.ToString(CultureInfo.InvariantCulture),
                Kind.String => S ?? string.Empty,
                Kind.Bool => B ? "true" : "false",
                _ => "null"
            };
        }

        private readonly Dictionary<string, Value> _vars =
            new(StringComparer.Ordinal);

        // program: statement* EOF
        public override Value VisitProgram(SimpleCalcParser.ProgramContext ctx)
        {
            var last = Value.Null();
            foreach (var st in ctx.statement())
                last = Visit(st);
            return last;
        }

        // vardecl: DECLARE type? IDENT (EQUAL expr)? SEMI
        public override Value VisitVardecl(SimpleCalcParser.VardeclContext ctx)
        {
            string name = ctx.IDENT().GetText();
            bool hasInit = ctx.expr() != null;
            var initVal = hasInit ? Visit(ctx.expr()) : DefaultForType(ctx.type());
            _vars[name] = initVal;
            return initVal;
        }

        // assign: SET IDENT EQUAL expr SEMI
        public override Value VisitAssign(SimpleCalcParser.AssignContext ctx)
        {
            string name = ctx.IDENT().GetText();
            var val = Visit(ctx.expr());
            _vars[name] = val;
            return val;
        }

        // printStmt: (SHOW | GIVE) expr SEMI
        public override Value VisitPrintStmt(SimpleCalcParser.PrintStmtContext ctx)
        {
            var v = Visit(ctx.expr());
            Console.WriteLine(v.ToString());
            return v;
        }

        // exprStmt: expr SEMI
        public override Value VisitExprStmt(SimpleCalcParser.ExprStmtContext ctx)
            => Visit(ctx.expr());

        // expr -> addExpr
        public override Value VisitExpr(SimpleCalcParser.ExprContext ctx)
            => Visit(ctx.addExpr());

        // addExpr: mulExpr (('+'|'-') mulExpr)*
        public override Value VisitAddExpr(SimpleCalcParser.AddExprContext ctx)
        {
            var val = Visit(ctx.mulExpr(0));
            for (int i = 1; i < ctx.mulExpr().Length; i++)
            {
                var op = ctx.GetChild(2 * i - 1).GetText();
                var rhs = Visit(ctx.mulExpr(i));
                val = op switch
                {
                    "+" => Add(val, rhs),
                    "-" => Sub(val, rhs),
                    _ => val
                };
            }
            return val;
        }

        // mulExpr: powExpr (('*'|'/'|'%') powExpr)*
        public override Value VisitMulExpr(SimpleCalcParser.MulExprContext ctx)
        {
            var val = Visit(ctx.powExpr(0));
            for (int i = 1; i < ctx.powExpr().Length; i++)
            {
                var op = ctx.GetChild(2 * i - 1).GetText();
                var rhs = Visit(ctx.powExpr(i));
                val = op switch
                {
                    "*" => Mul(val, rhs),
                    "/" => Div(val, rhs),
                    "%" => Mod(val, rhs),
                    _ => val
                };
            }
            return val;
        }

        // powExpr: unaryExpr ('^' powExpr)?
        public override Value VisitPowExpr(SimpleCalcParser.PowExprContext ctx)
        {
            var left = Visit(ctx.unaryExpr());
            if (ctx.powExpr() == null) return left;
            var right = Visit(ctx.powExpr());
            return Pow(left, right);
        }

        // unaryExpr: ('+'|'-') unaryExpr | primary
        public override Value VisitUnaryExpr(SimpleCalcParser.UnaryExprContext ctx)
        {
            if (ctx.primary() != null) return Visit(ctx.primary());
            var sign = ctx.GetChild(0).GetText();
            var v = Visit(ctx.unaryExpr());
            return sign == "-" ? Neg(v) : v;
        }

        // primary: literal | IDENT | '(' expr ')' | askExpr
        public override Value VisitPrimary(SimpleCalcParser.PrimaryContext ctx)
        {
            if (ctx.literal() != null) return Visit(ctx.literal());
            if (ctx.IDENT() != null)
            {
                var name = ctx.IDENT().GetText();
                if (_vars.TryGetValue(name, out var v)) return v;
                throw new Exception($"Variable no definida: {name}");
            }
            if (ctx.askExpr() != null) return Visit(ctx.askExpr());
            return Visit(ctx.expr());
        }

        // askExpr: ASK '(' ')'
        public override Value VisitAskExpr(SimpleCalcParser.AskExprContext ctx)
        {
            var line = Console.ReadLine() ?? string.Empty;
            if (double.TryParse(line, NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
                return Value.Num(d);
            return Value.Str(line);
        }

        // literal: INT_LIT | FLOAT_LIT | STRING_LIT | TRUE | FALSE | NULL
        public override Value VisitLiteral(SimpleCalcParser.LiteralContext ctx)
        {
            if (ctx.INT_LIT() != null)
                return Value.Num(double.Parse(ctx.INT_LIT().GetText(), CultureInfo.InvariantCulture));
            if (ctx.FLOAT_LIT() != null)
                return Value.Num(double.Parse(ctx.FLOAT_LIT().GetText(), CultureInfo.InvariantCulture));
            if (ctx.STRING_LIT() != null)
                return Value.Str(Unescape(ctx.STRING_LIT().GetText()));
            if (ctx.TRUE() != null) return Value.Bool(true);
            if (ctx.FALSE() != null) return Value.Bool(false);
            return Value.Null();
        }

        // ================= Helpers =================

        private Value DefaultForType(SimpleCalcParser.TypeContext? t)
        {
            if (t == null) return Value.Null();
            var text = t.BASETYPE()?.GetText(); // ITerminalNode? -> string?
            return text switch
            {
                "i" => Value.Num(0),
                "f" => Value.Num(0.0),
                "s" => Value.Str(string.Empty),
                "b" => Value.Bool(false),
                _ => Value.Null()
            };
        }

        private static Value Neg(Value v) =>
            v.Type == Kind.Number ? Value.Num(-v.N)
                                  : throw new Exception("Operador '-' unario requiere número");

        private static Value Add(Value a, Value b)
            => (a.Type == Kind.String || b.Type == Kind.String)
               ? Value.Str(a.ToString() + b.ToString())
               : Value.Num(ToNumber(a) + ToNumber(b));

        private static Value Sub(Value a, Value b) => Value.Num(ToNumber(a) - ToNumber(b));
        private static Value Mul(Value a, Value b) => Value.Num(ToNumber(a) * ToNumber(b));

        private static Value Div(Value a, Value b)
        {
            var denom = ToNumber(b);
            if (Math.Abs(denom) < 1e-15) throw new DivideByZeroException();
            return Value.Num(ToNumber(a) / denom);
        }

        private static Value Mod(Value a, Value b) => Value.Num(ToNumber(a) % ToNumber(b));
        private static Value Pow(Value a, Value b) => Value.Num(Math.Pow(ToNumber(a), ToNumber(b)));

        private static double ToNumber(Value v) => v.Type switch
        {
            Kind.Number => v.N,
            Kind.Bool => v.B ? 1.0 : 0.0,
            Kind.Null => 0.0,
            Kind.String => double.TryParse(v.S, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)
                           ? d
                           : throw new Exception($"No es número: \"{v.S}\""),
            _ => 0.0
        };

        private static string Unescape(string quoted)
        {
            if (string.IsNullOrEmpty(quoted) || quoted.Length < 2) return quoted ?? "";
            var s = quoted.Substring(1, quoted.Length - 2); // quita comillas
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                var c = s[i];
                if (c == '\\' && i + 1 < s.Length)
                {
                    var n = s[++i];
                    sb.Append(n switch
                    {
                        'n' => '\n',
                        'r' => '\r',
                        't' => '\t',
                        'b' => '\b',
                        'f' => '\f',
                        '\\' => '\\',
                        '"' => '"',
                        '\'' => '\'',
                        _ => n
                    });
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
