grammar SimpleCalc;

@header {
namespace CalculadoraLenguaje;
}

// =======================
// Reglas de PARSER (alto nivel)
// =======================

program
    : statement* EOF
    ;
statement
    : vardecl
    | assign
    | printStmt
    | exprStmt
    ;

vardecl
    : DECLARE type? IDENT (EQUAL expr)? SEMI
    ;
// p.ej. "declare i x = 0;"   o   "declare x = 3 + 4;"

assign
    : SET IDENT EQUAL expr SEMI
    ;
// p.ej. "set x = x + 1;"

printStmt
    : (SHOW | GIVE) expr SEMI
    ;
// p.ej. "show x;"  o  "give x + 1;"

exprStmt
    : expr SEMI
    ;

type
    : BASETYPE QUESTION?
    ;
// BASETYPE: 'i'|'f'|'s'|'b'     QUESTION: '?'

// ---------- Expresiones con precedencia ----------
expr        : addExpr ;
addExpr     : mulExpr ( (PLUS | MINUS) mulExpr )* ;
mulExpr     : powExpr ( (STAR | SLASH | PERCENT) powExpr )* ;
// ^ asociativo a la derecha: a ^ (b ^ c)
powExpr     : unaryExpr ( '^' powExpr )? ;
unaryExpr   : (PLUS | MINUS) unaryExpr
            | primary
            ;

primary
    : literal
    | IDENT
    | LPAREN expr RPAREN
    | askExpr
    ;

askExpr
    : ASK LPAREN RPAREN
    ;
// Permite luego mapear a lectura desde consola si quieres

literal
    : INT_LIT
    | FLOAT_LIT
    | STRING_LIT
    | TRUE
    | FALSE
    | NULL
    ;

// =======================
// Reglas de LEXER (tokens)
// =======================

// Palabras reservadas (orden: antes que IDENT)
DECLARE     : 'declare' ;
SET         : 'set' ;
CHECK       : 'check' ;
OTHERWISE   : 'otherwise' ;
REPEAT      : 'repeat' ;
LOOP        : 'loop' ;
FUNC        : 'func' ;
GIVE        : 'give' ;
SHOW        : 'show' ;
ASK         : 'ask' ;
TRUE        : 'true' ;
FALSE       : 'false' ;
NULL        : 'null' ;
AND         : 'and' ;
OR          : 'or' ;
NOT         : 'not' ;

// Operadores y puntuación
COLON       : ':' ;
EQUAL       : '=' ;
SEMI        : ';' ;
QUESTION    : '?' ;
PLUS        : '+' ;
MINUS       : '-' ;
STAR        : '*' ;
SLASH       : '/' ;
PERCENT     : '%' ;
GT          : '>' ;
LT          : '<' ;
GTEQ        : '>=' ;
LTEQ        : '<=' ;
EQEQ        : '==' ;
NOTEQ       : '!=' ;
LPAREN      : '(' ;
RPAREN      : ')' ;
LBRACE      : '{' ;
RBRACE      : '}' ;
COMMA       : ',' ;

// Tipos base
BASETYPE    : 'i' | 'f' | 's' | 'b' ;

// Identificadores y literales
IDENT       : LETTER (LETTER | DIGIT | '_')* ;
INT_LIT     : DIGIT+ ;
FLOAT_LIT   : DIGIT+ '.' DIGIT+ ;
STRING_LIT
    : '"' (~["\\\r\n] | ESC)* '"'
    | '\'' (~['\\\r\n] | ESC)* '\''
    ;

fragment ESC    : '\\' [nrtbf"'\\] ;
fragment DIGIT  : [0-9] ;
fragment LETTER : [A-Za-z] ;

// Espacios y comentarios
WS              : [ \t\r\n]+ -> skip ;
COMMENT         : '/*' .*? '*/' -> skip ;
LINE_COMMENT    : '//' ~[\r\n]* -> skip ;
