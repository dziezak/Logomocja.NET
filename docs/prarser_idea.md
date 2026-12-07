
```
Logomocja.Language/
 ├── Lexing/          (już gotowe)
 ├── Ast/             (węzły drzewa obiektów + interfejs wizytatora)
 │    ├── AstNode.cs
 │    ├── Stmt.cs
 │    ├── Expr.cs
 │    └── IAstVisitor.cs
 ├── Parsing/         (analizator składniowy i jego narzędzia)
 │    ├── Parser.cs
 │    ├── ParserOptions.cs
 │    ├── ParseException.cs
 │    └── IProcedureSignatures.cs
 └── Diagnostics/     (opcjonalnie AstPrinter)
      └── AstPrinter.cs
```


# Podstawowe założenia

- będziemy tworzyć węzły dla każdego obiektu reprezentującego instrukcje i wyrażenia wykonywane przez interpreter

## Przewidywane obiekty

### Instrukcje
- ProgramNode
- ProcedureDecl
- BlockStmt
- AssignStmt
- IfStmt
- RepeatStmt
- ReturnStmt
- TryCatchStmt
- ThrowStmt
- ExprStmt

### Wyrażenia
- LiteralExpr
- VariableExpr
- UnaryExpr
- BinaryExpr
- CallExpr
- MemberCallExpr
- TurtleRunExpr
- InterpolatedStringExpr


## Przewidywane obiekty
### Klasa bazowa i elementy pomocnicze
- AstNode(SourcePosition Position) — wspólny typ bazowy wszystkich węzłów (przechowuje pozycję dla komunikatów błędów w interpreterze i udostępnia metodę Accept(IAstVisitor visitor)).
- ProcedureParam(string Name, SourcePosition Position) — pojedynczy parametr na liście w nagłówku procedury oto.
- InterpolatedSegment (TextSegment(string Text) / ExprSegment(Expr Expression)) — składowe elementy wewnątrz napisu interpolowanego $"...".

### Instrukcje i struktura programu (Stmt)
- ProgramNode — korzeń programu: lista definicji procedur (IReadOnlyList Procedures) oraz obowiązkowy blok startowy (BlockStmt MainBlock).
- ProcedureDecl — definicja procedury (oto nazwa(p1, p2) { ... }): nazwa, lista parametrów (IReadOnlyList) oraz ciało (BlockStmt Body).
- BlockStmt — blok instrukcji w klamrach { ... }: lista podrzędnych instrukcji (IReadOnlyList Statements).
- AssignStmt — przypisanie wartości do zmiennej (x <- wyrażenie): nazwa zmiennej (string TargetName) oraz przypisywane wyrażenie (Expr Value).
- IfStmt — instrukcja warunkowa (jeżeli (warunek) { ... } inaczej ...): warunek (Expr Condition), gałąź prawdy (BlockStmt ThenBranch) oraz opcjonalna gałąź fałszu (Stmt? ElseBranch — może być kolejnym IfStmt dla inaczej jeżeli albo BlockStmt dla samego inaczej).
- RepeatStmt — pętla powtórzeń (powtórz (ile) { ... }): wyrażenie określające liczbę iteracji (Expr Count) oraz ciało pętli (BlockStmt Body).
- ReturnStmt — zwrot wartości z procedury (wynik wyrażenie): zwracane wyrażenie (Expr Value).
- TryCatchStmt — obsługa wyjątków (spróbuj { ... } złap (e) { ... }): blok chroniony (BlockStmt TryBlock), nazwa zmiennej przechwytującej błąd (string ErrorVariable) oraz blok obsługi (BlockStmt CatchBlock).
- ThrowStmt — rzucenie błędu (rzuć wyrażenie): wyrażenie z wartością/komunikatem błędu (Expr Value).
- ExprStmt — wyrażenie użyte jako samodzielna instrukcja (np. wywołanie procedury np(100), metody na obiekcie t.ustaw(0, 1) albo bloku kontekstowego żółwia bartek.Run() { ... }).

### Wyrażenia (Expr)
- LiteralExpr — stała wartość: liczba (double), napis (string), wartość logiczna (bool) albo brak (null).
- VariableExpr — odczyt wartości zmiennej po identyfikatorze (string Name).
- UnaryExpr — operator jednoargumentowy (-x lub nie x): typ operatora (TokenType Operator) oraz operand (Expr Operand).
- BinaryExpr — operator dwuargumentowy (+, -, *, /, %, =, <>, <, >, <=, >=, oraz, lub, ??): lewy operand (Expr Left), operator (TokenType Operator) oraz prawy operand (Expr Right).
- CallExpr — wywołanie procedury lub funkcji wbudowanej (nazwa(arg1, arg2)): nazwa (string Callee) oraz lista argumentów (IReadOnlyList Arguments).
- MemberCallExpr — wywołanie metody na obiekcie/tablicy/żółwiu (obiekt.metoda(args) oraz warunkowe obiekt?.metoda(args)): obiekt docelowy (Expr Target), nazwa metody (string MemberName), lista argumentów (IReadOnlyList Arguments) i flaga bool IsNullConditional.
- TurtleRunExpr — wywołanie bloku w kontekście wskazanego żółwia (wyrażenie.Run() { ... }): wyrażenie wskazujące żółwia (Expr Target) oraz blok instrukcji do wykonania (BlockStmt Body).
InterpolatedStringExpr — napis interpolowany ($"..."): lista segmentów tekstowych i wyrażeniowych (IReadOnlyList Segments).
