# BAZA JĘZYKA

Logomocja to język grafiki żółwia z polskimi słowami kluczowymi. Program steruje jednym lub wieloma żółwiami, które poruszają się po wspólnym płótnie i zostawiają na nim rysunek. Język jest dla osób, które dopiero zaczynają programować, dlatego ma mało konstrukcji, krótkie polecenia (`np`, `pw`, `lw`) i polskie komunikaty błędów z numerem linii i kolumny.

Wyróżniają go:

- żółwie jako zwykłe wartości, które można trzymać w zmiennych i przekazywać do procedur,
- blok `Run`, w którym wszystkie polecenia wykonuje wybrany żółw,
- wartość `brak` z operatorami `??` i `?.` do obsługi żółwi, które mogą nie istnieć.

```
oto kwadrat(bok) {
    powtórz (4) {
        np(bok)
        pw(90)
    }
}

start {
    kwadrat(100)                                              # rysuje żółw domyślny #
    ala <- żółw("Ala", pos(150, 0), 45, Kolor(255, 0, 0))
    ala.kwadrat(50)                                           # rysuje Ala, na czerwono #
    pisz($"{ala.nazwa()} ma kolor {ala.kolor()}")             # Ala ma kolor (255, 0, 0) #
}
```

## Podstawa języka

Parę decyzji projektowych:

1. Jest 6 podstawowych typów: liczba, tekst, logiczna, żółw, pozycja i kolor. Dwa ostatnie są dedykowane pod działanie żółwia. Poza nimi istnieje osobna wartość `brak`.
2. Typowanie jest dynamiczne i silne.
3. Nie ma przeciążania, czyli kilku procedur o tej samej nazwie i różnej liczbie argumentów (to upraszcza język). Druga definicja procedury o tej samej nazwie to błąd. Ponowne przypisanie zmiennej zmienia tylko jej wartość (i ewentualnie typ). Jedynym wyjątkiem jest funkcja wbudowana `żółw`, która przyjmuje 1 albo 4 argumenty.

EBNF podstawa:

Część składniowa (parser):

```
program                 = { definicja_procedury } , główny_blok ;
główny_blok             = "start" , blok ;
definicja_procedury     = "oto" , identyfikator , "(" , lista_parametrów , ")" , blok ;
lista_parametrów        = [ identyfikator , { "," , identyfikator } ] ;

blok                    = "{" , { instrukcja } , "}" ;
instrukcja              = instrukcja_id
                        | instrukcja_warunkowa
                        | pętla_powtórz
                        | instrukcja_próby
                        | instrukcja_rzutu
                        | powrót
                        | przerwanie
                        | kontynuacja ;

instrukcja_id           = identyfikator , "<-" , wyrażenie
                        | odwołanie , ( "." | "?." ) , identyfikator , "<-" , wyrażenie
                        | odwołanie , ( "." | "?." ) , "Run" , "(" , ")" , blok
                        | [ odwołanie , ( "." | "?." ) ] , identyfikator , argumenty ;
odwołanie               = CallOrVar , { część_metody } ;

instrukcja_warunkowa    = "jeżeli" , "(" , wyrażenie , ")" , blok , [ "inaczej" , ( blok | instrukcja_warunkowa ) ] ;
pętla_powtórz           = "powtórz" , "(" , wyrażenie , ")" , blok ;
instrukcja_próby        = "spróbuj" , blok , "złap" , "(" , identyfikator , ")" , blok ;
instrukcja_rzutu        = "rzuć" , wyrażenie ;
powrót                  = "wynik" , wyrażenie ;
przerwanie              = "przerwij" ;
kontynuacja             = "kontynuuj" ;

argumenty               = "(" , [ lista_argumentów ] , ")" ;
lista_argumentów        = wyrażenie , { "," , wyrażenie } ;

wyrażenie               = alternatywa ;
alternatywa             = koniunkcja , { "lub" , koniunkcja } ;
koniunkcja              = negacja , { "oraz" , negacja } ;
negacja                 = [ "nie" ] , porównanie ;
porównanie              = suma , [ operator_porównania , suma ] ;
suma                    = iloczyn , { ( "+" | "-" ) , iloczyn } ;
iloczyn                 = jednoargumentowy , { ( "*" | "/" | "%" ) , jednoargumentowy } ;
jednoargumentowy        = [ "-" ] , domyślna ;
domyślna                = czynnik , { "??" , [ "-" ] , czynnik } ;

czynnik                 = podstawowy , { część_metody } ;
część_metody            = ( "." | "?." ) , CallOrVar ;
CallOrVar               = identyfikator , [ argumenty ] ;
podstawowy              = liczba
                        | tekst
                        | tekst_interpolowany
                        | "prawda" | "fałsz" | "brak"
                        | CallOrVar
                        | "(" , wyrażenie , ")" ;

operator_porównania     = "=" | "<>" | "<" | ">" | "<=" | ">=" ;
```

Część leksykalna (lekser):

```
litera                  = (* dowolna litera Unicode, np. a, Z, ą, ż *) ;
cyfra                   = "0" | cyfra_niezerowa ;
cyfra_niezerowa         = "1" | "2" | "3" | "4" | "5" | "6" | "7" | "8" | "9" ;
identyfikator           = litera , { litera | cyfra | "_" } ; (* poza słowami zastrzeżonymi *)
liczba                  = ( "0" | cyfra_niezerowa , { cyfra } ) , [ "." , cyfra , { cyfra } ] ;
znak_tekstu             = (* dowolny znak oprócz '"' i '\' *) ;
znak_interpolowany      = (* dowolny znak oprócz '"', '\', '{' i '}' *) ;
ucieczka                = "\" , ( '"' | "\" | "r" | "n" | "t" | "{" | "}" ) ;
tekst                   = '"' , { znak_tekstu | ucieczka } , '"' ;
tekst_interpolowany     = '$"' , { znak_interpolowany | ucieczka | "{" , wyrażenie , "}" } , '"' ;

komentarz               = "#" , { (* dowolny znak oprócz '#' *) } , "#" ;
biały_znak              = (* dowolny biały znak Unicode, np. spacja, tabulator, nowa linia *) ;

słowo_zastrzeżone       = "start" | "oto" | "jeżeli" | "inaczej" | "powtórz" | "wynik"
                        | "lub" | "oraz" | "nie" | "prawda" | "fałsz" | "brak" | "Run"
                        | "spróbuj" | "złap" | "rzuć" | "przerwij" | "kontynuuj" ;
```

Czego gramatyka celowo nie opisuje:

- `przerwij` i `kontynuuj` są dozwolone tylko w pętli, a `wynik` tylko w procedurze.
- Wywoływana procedura musi istnieć i dostać właściwą liczbę argumentów.
- Zagnieżdżenie jest ograniczone do 100 poziomów.

Alternatywy produkcji `instrukcja_id` mają wspólny początek. Parser czyta najpierw całe `odwołanie`, a o rodzaju instrukcji decyduje następny token, bez cofania.

Uwaga do powtórz:

```
powtórz ( <wyrażenie> ) { <instrukcje> }
```

- Wyrażenie jest obliczane raz, przed pierwszym obiegiem (zmiana n w ciele nie zmienia liczby obiegów).
- Wartość musi być liczbą całkowitą nieujemną. 0 oznacza brak obiegów.
- `wynik` w ciele pętli kończy całą procedurę.
- `przerwij` kończy najbliższą pętlę, a `kontynuuj` przechodzi do jej następnego obiegu. Działają też z wnętrza `jeżeli` i `spróbuj`.
- Poza pętlą `przerwij` i `kontynuuj` są błędem składni. Dotyczy to także bloku `Run` umieszczonego w pętli, bo jego wnętrze nie jest ciałem pętli.

```
start {
    i <- 0
    powtórz (10) {
        i <- i + 1
        jeżeli (i = 3) { kontynuuj }    # pomija 3 #
        jeżeli (i = 5) { przerwij }     # kończy pętlę #
        pisz(i)                         # 1, 2, 4 #
    }
}
```

przykładowe błędy:

|Program|Komunikat|
|---|---|
|`start { powtórz ("5") { } }`|`Błąd typu (linia 1, kol. 18): 'powtórz' oczekuje liczby, otrzymano tekst.`|
|`start { powtórz (2.5) { } }`|`Błąd wykonania (linia 1, kol. 18): Liczba powtórzeń musi być nieujemną liczbą całkowitą, otrzymano 2.5.`|
|`start { przerwij }`|`Błąd składni (linia 1, kol. 9): 'przerwij' jest dozwolone tylko wewnątrz pętli.`|

## Funkcje

### Funkcje typu void

Składnia:

```
oto <nazwa_procedury> (<parametry>) { ... <instrukcje> ... }
```

Przykład:

```
oto kwadrat() {powtórz(4) { np(40) pw(90) } }
```

Odwołanie do parametru:

```
oto gwiazda(n) {powtórz(5) {np(n) pw(144)} }
```

### Funkcje zwracające wartość

Przykład:

```
oto pole (x)
{
	wynik x * x
}
```

`wynik` -> mówi, że zwraca wartość jakąś (wynik)

przykład z funkcją:

```
oto silnia (n)
{
  jeżeli (n <= 1)
  {
    wynik 1 
  }
  wynik n * silnia(n - 1)
}
```

Procedura, która zakończy się bez `wynik`, zwraca `brak`.

Kolejność definicji nie ma znaczenia: procedura może wywołać inną, zapisaną niżej. Działa więc także wzajemna rekurencja:

```
oto parzysta(n) {
    jeżeli (n = 0) { wynik prawda }
    wynik nieparzysta(n - 1)
}

oto nieparzysta(n) {
    jeżeli (n = 0) { wynik fałsz }
    wynik parzysta(n - 1)
}

start {
    pisz(parzysta(10))      # prawda #
}
```

## Typy danych

Typowanie jest dynamiczne i silne. Jeden zapis `<-` do tworzenia i zmiany zmiennej.

### Przypisanie wartości

Składnia:

```
<identyfikator> <- <wyrażenie>
```

UWAGA: tutaj ważne, że między znakami `<` oraz `-` nie ma spacji przykłady:

```
jeżeli (x < -10) { ... }       # porównanie (spacja między < a -)#
jeżeli (x < (-10)) { ... }     # też porównanie #
jeżeli (x<-10) { ... }         # błąd, nie porównanie #
```

przykładowe błędy:

|Program|Komunikat|
|---|---|
|`start { x <- 1 jeżeli (x<-10) { } }`|`Błąd składni (linia 1, kol. 25): Oczekiwano ')', a znaleziono '<-'.`|
|`start { x < - 10 }`|`Błąd składni (linia 1, kol. 11): Oczekiwano '<-', '(', '.' lub '?.' po identyfikatorze, a znaleziono '<'.`|
|`start { x = 10 }`|`Błąd składni (linia 1, kol. 11): Oczekiwano '<-', '(', '.' lub '?.' po identyfikatorze, a znaleziono '='.`|

### Rodzaje typów

możliwe typy:

- liczba -> liczba dziesiętna (nie ma osobnego typu dla liczb całkowitych)
- tekst -> string
- logiczna -> bool (`prawda` albo `fałsz`)
- żółw -> obiekt, który rysuje po płótnie
- pozycja -> typ trzymający dwie liczby "(x, y)"
- kolor -> typ trzymający trzy składowe r, g, b (0-255)

`brak` oznacza nieobecność wartości i nie należy do żadnego z tych typów (patrz "Brak, `??` i `?.`").

Dlaczego pod powierzchnią liczby jest `decimal`, a nie `double`:

- `decimal` liczy w systemie dziesiętnym, więc `0.1 + 0.2 = 0.3` daje `prawda`. Przy `double` byłby to `fałsz`, co dla początkujących jest niezrozumiałe.
- Zakres to ±79 228 162 514 264 337 593 543 950 335 (ok. 7.9 × 10^28), a po przecinku mieści się do 28 cyfr.
- Nie ma nieskończoności ani NaN. Dzielenie przez zero (`/`, `%`) i wynik poza zakresem to błąd wykonania.
- `=` i `<>` porównują dokładnie, a `2.50 = 2.5` daje `prawda`.

Zapis liczb:

- Literał to cyfry z opcjonalną częścią ułamkową (`5`, `2.5`), bez znaku i bez zapisu wykładniczego. Minus jest operatorem.
- Zero wiodące (`007`) to błąd leksykalny, tak samo literał spoza zakresu, z ponad 28 cyframi po przecinku albo dłuższy niż 64 znaki.
- `pisz` i interpolacja wypisują liczbę z kropką dziesiętną i bez zbędnych zer: `100 * 0.5` to `50`, a `2.50` to `2.5`.

Żółwie liczą swoje położenie i kierunek w typie `float`, bo sinus i cosinus i tak dają wynik przybliżony. Po serii obrotów współrzędna może się więc minimalnie różnić od oczekiwanej, np. `-0.0000009536743` zamiast `0`.

przykładowe błędy:

|Program|Komunikat|
|---|---|
|`start { x <- 007 }`|`Błąd leksykalny (linia 1, kol. 14): Literał liczbowy nie może zaczynać się od wiodącego zera.`|
|`start { x <- 99999999999999999999999999999 }`|`Błąd leksykalny (linia 1, kol. 14): Przekroczono zakres literału liczbowego.`|
|`start { x <- 10 / 0 }`|`Błąd wykonania (linia 1, kol. 17): Dzielenie przez zero.`|
|`start { x <- 79228162514264337593543950335 + 1 }`|`Błąd wykonania (linia 1, kol. 44): Przepełnienie arytmetyczne (wynik poza zakresem liczby).`|

### Odwołanie do zmiennej

Składnia

```
x <- 100
np(x)
```

## Operatory

|Poz.|Operatory|Operandy|Łączność|
|---|---|---|---|
|1|`lub`|logiczne|lewostronna|
|2|`oraz`|logiczne|lewostronna|
|3|`nie` (jednoargumentowy)|logiczna|najwyżej jeden|
|4|`=` `<>` `<` `>` `<=` `>=`|dwa takie same typy (`<` `>` `<=` `>=` tylko liczby i teksty; `=` i `<>` także z `brak`)|niełączne|
|5|`+` `-`|liczby; `+` także tekst + tekst (konkatenacja)|lewostronna|
|6|`*` `/` `%`|liczby|lewostronna|
|7|`-` (jednoargumentowy)|liczba|najwyżej jeden|
|8|`??`|dowolne|lewostronna|
|9|`.metoda()` `?.metoda()` `.właściwość` `?.właściwość`|żółw (`?.` także `brak`)|lewostronna|
|10|nawiasy, literały, `x`, wywołania|||

- Nie ma operatora `==`. Uważam to za słuszne, ponieważ jest on mylący dla wielu programistów na samym początku ich kariery.
- Tabela jest uporządkowana od najniższego do najwyższego priorytetu: operator z wyższą pozycją wiąże mocniej.
- `nie` i jednoargumentowy `-` można napisać przed operandem tylko raz. `nie nie x` i `- -x` to błąd składni, a z nawiasami działa: `nie (nie x)`, `-(-x)`.

### Priorytety i nawiasy

`oraz` wiąże mocniej niż `lub` (jak mnożenie i dodawanie), a porównania mocniej niż `oraz`. Nawiasy `( )` zmieniają kolejność obliczania.

```
x > 1 oraz x < 0 lub y > 0 oraz y < -1
```

czyli

```
((x > 1) oraz (x < 0)) lub ((y > 0) oraz (y < -1))
```

```
a lub b oraz c      ->  a lub (b oraz c)
(a lub b) oraz c    ->  nawiasy zmieniają kolejność
nie a = b           ->  nie (a = b)
```

Operatory `oraz` oraz `lub` są obliczane leniwie: od lewej do prawej, obliczanie kończy się, gdy wynik jest już znany. Tak samo `??` oblicza prawą stronę tylko wtedy, gdy lewa to `brak`.

Przykłady:

|Wejście|Drzewo|
|---|---|
|`a lub b oraz c`|`a lub (b oraz c)`|
|`a oraz b lub c`|`(a oraz b) lub c`|
|`a oraz b oraz c`|`(a oraz b) oraz c`|
|`nie a oraz b`|`(nie a) oraz b`|
|`nie a = b`|`nie (a = b)`|
|`(a lub b) oraz c`|nawiasy zmieniają kolejność|
|`a ?? b + c`|`(a ?? b) + c`|
|`a + b ?? c`|`a + (b ?? c)`|
|`a ?? b = c`|`(a ?? b) = c`|
|`-a ?? b`|`-(a ?? b)`|
|`a ?? b ?? c`|`(a ?? b) ?? c`|
|`a?.f() ?? b`|`(a?.f()) ?? b`|

EBNF:

```
wyrażenie               = alternatywa ;
alternatywa             = koniunkcja , { "lub" , koniunkcja } ;
koniunkcja              = negacja , { "oraz" , negacja } ;
negacja                 = [ "nie" ] , porównanie ;
porównanie              = suma , [ operator_porównania , suma ] ;
suma                    = iloczyn , { ( "+" | "-" ) , iloczyn } ;
iloczyn                 = jednoargumentowy , { ( "*" | "/" | "%" ) , jednoargumentowy } ;
jednoargumentowy        = [ "-" ] , domyślna ;
domyślna                = czynnik , { "??" , [ "-" ] , czynnik } ;

czynnik                 = podstawowy , { część_metody } ;
część_metody            = ( "." | "?." ) , CallOrVar ;
CallOrVar               = identyfikator , [ argumenty ] ;
podstawowy              = liczba
                        | tekst
                        | tekst_interpolowany
                        | "prawda" | "fałsz" | "brak"
                        | CallOrVar
                        | "(" , wyrażenie , ")" ;

operator_porównania     = "=" | "<>" | "<" | ">" | "<=" | ">=" ;
```

- Arność procedury użytkownika to liczba parametrów w nagłówku `oto`, arność funkcji wbudowanych pochodzi z rejestru. Oba rodzaje wywołuje się tak samo.
- Procedura nie musi być zdefiniowana przed użyciem. Rekurencja bezpośrednia i wzajemna są dozwolone.
- Argument to dowolne wyrażenie, także logiczne: `f(a = b)`.
- Argumenty są obliczane od lewej do prawej. W `cel.metoda(argumenty)` najpierw obliczany jest cel, a potem argumenty.
- Liczby, teksty, wartości logiczne, pozycje i kolory są przekazywane przez wartość, a żółwie przez referencję.
- Jako instrukcja: zwrócona wartość jest odrzucana. W wyrażeniu: procedura bez `wynik` daje `brak`.
- Funkcje wbudowane (ruch żółwia, `pisz` itd.) są zwykłymi wywołaniami, gramatyka ich nie wyróżnia.
- Nazwy i arność wywołań `f(...)` są sprawdzane w całym programie jeszcze przed startem, nawet w gałęzi, która się nie wykona. Metody (`x.m(...)`) sprawdza dopiero interpreter, bo typ `x` jest znany w trakcie działania.

Przykładowe błędy:

|Program|Komunikat|
|---|---|
|`start { kwadrat2(10) }`|`Błąd składni (linia 1, kol. 9): Nieznana procedura 'kwadrat2'.`|
|`oto f(a, b) { } start { f(1) }`|`Błąd składni (linia 1, kol. 25): Procedura 'f' oczekuje 2 argumentów, podano 1.`|
|`oto f() { } start { x <- f() + 1 }`|`Błąd typu (linia 1, kol. 30): Niepoprawne typy operandów dla operatora '+': brak i liczba.`|

## Pozycja i kolor

`pozycja` i `kolor` to dwa niezmienne typy wartości. Nie mają własnej składni literałów. Tworzy się je wywołaniami `pos` i `Kolor`, a zapisane w zmiennej zachowują się jak liczba czy tekst: są przekazywane przez wartość, a ich zmiana polega na utworzeniu nowej wartości.

### Pozycja

Pozycja to punkt (x, y) na płótnie. Układ współrzędnych jest ten sam co dla żółwia: (0, 0) w środku, oś Y do góry.

```
pos(<x>, <y>)
```

- Argumenty to dwie liczby (dowolne rzeczywiste, także ujemne).
- Zwraca ją metoda żółwia `pozycja()` i właściwość `pos`. Przyjmuje ją `żółw(nazwa, pozycja, kierunek, kolor)` i zapis właściwości: `ala.pos <- pos(10, 20)`.
- Z samej pozycji nie da się odczytać x i y. Współrzędne żółwia zwracają `poz_x()` i `poz_y()`.
- Pozycje można porównywać przez `=` i `<>` (po wartości: `pos(1, 2) = pos(1, 2)` daje `prawda`). Operatory `<`, `>`, `<=`, `>=` oraz arytmetyka są błędem typu.
- Pozycja wypisuje się jako `(x, y)`, np. `$"{pos(50, 0)}"` daje `(50, 0)`. Liczby mają ten sam format co zwykła liczba, a porównywane są właśnie te zapisane wartości.

```
start {
    p <- pos(50, 0)
    pisz($"start: {p}")                 # start: (50, 0) #
    jeżeli (p = pos(50, 0)) { pisz("ta sama pozycja") }
}
```

### Kolor

Kolor to trzy składowe: czerwona, zielona i niebieska.

```
Kolor(<r>, <g>, <b>)
```

- Każda składowa to liczba całkowita od 0 do 255. Zły typ to błąd typu, wartość spoza zakresu lub niecałkowita to błąd wykonania.
- Zwraca go metoda żółwia `kolor()` i właściwość `color`. Przyjmuje go `żółw(...)` i zapis właściwości: `ala.color <- Kolor(0, 0, 255)`.
- Kolory można porównywać przez `=` i `<>` po wartości. Pozostałe operatory to błąd typu.
- Kolor wypisuje się jako `(r, g, b)`, np. `$"{Kolor(255, 0, 0)}"` daje `(255, 0, 0)`.
- `kolor_pisaka`, `kolor_wypełnienia` i `kolor_tła` biorą osobne liczby r, g, b, a nie wartość typu `kolor`.

```
start {
    czerwony <- Kolor(255, 0, 0)
    bartek <- żółw("Bartek", pos(50, 0), 90, czerwony)
    jeżeli (bartek.kolor() = czerwony) { pisz("czerwony") }
}
```

### Błędy

|Program|Komunikat|
|---|---|
|`start { p <- pos("a", 1) }`|`Błąd typu (linia 1, kol. 14): 'pos' oczekuje liczby, otrzymano tekst.`|
|`start { x <- pos(1, 2) = Kolor(1, 2, 3) }`|`Błąd typu (linia 1, kol. 24): Niepoprawne typy operandów dla operatora '=': pozycja i kolor.`|
|`start { x <- pos(1, 2) < pos(3, 4) }`|`Błąd typu (linia 1, kol. 24): Niepoprawne typy operandów dla operatora '<': pozycja i pozycja.`|
|`start { k <- Kolor(300, 0, 0) }`|`Błąd wykonania (linia 1, kol. 14): Składowa koloru w 'Kolor' musi być liczbą całkowitą z zakresu 0..255, otrzymano 300.`|

## Brak, `??` i `?.`

### Wartość `brak`

`brak` oznacza nieobecność wartości. Zwraca ją na przykład `GetŻółw`, gdy żółw nie istnieje, a procedura może ją zwrócić jawnie (`wynik brak`). To osobna wartość, a nie osobny typ.

- `=` i `<>` porównują `brak` z wartością dowolnego typu (to jedyny wyjątek od reguły "dwa takie same typy"): `ż = brak` daje `prawda` tylko dla `brak`.
- W pozostałych operacjach (`+`, `<`, `nie`, warunek `jeżeli` itd.) `brak` to błąd typu.
- `pisz` i interpolacja wypisują go jako tekst `brak`.
- Procedura, która zakończyła się bez `wynik`, daje w wyrażeniu to samo co `wynik brak`.

### Operator `??` (wartość domyślna)

Składnia: `a ?? b`. Jeśli `a` nie jest `brak`, wynikiem jest `a`. W przeciwnym razie wynikiem jest `b`.

- `??` ma wyższy priorytet niż operatory arytmetyczne, porównania i logiczne, a niższy niż `.` i `?.`. Łączy się lewostronnie.
- `a ?? b = c` to `(a ?? b) = c`, czyli porównuje wynik z wartością domyślną. Żeby wartością domyślną było całe wyrażenie, użyj nawiasów: `a ?? (b + c)`.
- Po prawej stronie można dać jeden minus (`podziel(10, 0) ?? -1`), ale `-a ?? b` to `-(a ?? b)`.
- `b` jest obliczane tylko wtedy, gdy `a` to `brak`.

```
oto bezpieczna_pozycja(imię) {
    ż <- GetŻółw(imię)
    wynik ż?.pozycja() ?? pos(0, 0)
}

start {
    nazwa_obcego <- GetŻółw("Bob")?.nazwa() ?? "nieznany"
    pisz(nazwa_obcego)                                     # nieznany #

    jeżeli (GetŻółw("Ala")?.pozycja() ?? pos(0, 0) = pos(0, 0)) {
        pisz("w punkcie startu")                           # wypisze się #
    }
}
```

### Operator `?.` (bezpieczne wywołanie metody i dostęp do właściwości)

Składnia: `a?.metoda(argumenty)`. Jeśli `a` jest `brak`, całe wywołanie daje `brak` i nic się nie wykonuje (argumenty nie są obliczane). W przeciwnym razie działa jak zwykłe `a.metoda(argumenty)`.

|Zapis|Gdy `a` to `brak`|
|---|---|
|`a?.np(10)`|nic się nie dzieje, a w wyrażeniu wynikiem jest `brak`|
|`a?.pos`|wynikiem jest `brak`|
|`a?.pos <- pos(1, 2)`|przypisanie jest pomijane, a prawa strona się nie oblicza|
|`a?.Run() { ... }`|blok się nie wykonuje|

- Zwykła kropka na `brak` to błąd, a `?.` ten błąd zamienia na wynik `brak`.
- Jeśli łańcuch ma więcej ogniw (`a?.f().g()`), to gdy `a` jest `brak`, pomijana jest cała reszta łańcucha. Wynikiem całości jest `brak`. Tak samo działa `a?.f().pos <- ...` i `a?.f().Run() { ... }`.
- `?.` chroni tylko przed `brak` po swojej lewej stronie. Gdy `a` istnieje, a `brak` zwróci dopiero `f()`, to `a?.f().g()` jest błędem. Trzeba wtedy napisać `a?.f()?.g()`.
- Nawiasy nie przerywają łańcucha: `(a?.f()).g()` też daje `brak`. Łańcuch kończy się na `??` i na przypisaniu do zmiennej.
- `?.` na wartości, która nie jest `brak`, ale nie jest też żółwiem (np. na liczbie), to nadal błąd typu.

```
start {
    felek <- GetŻółw("Felek")
    felek?.np(10)

    cel <- felek?.pozycja() ?? pos(0, 0)
    kolor <- felek?.kolor() ?? Kolor(0, 0, 0)
    pisz($"cel = {cel}, kolor = {kolor}")

    jeżeli (felek?.nazwa() = "Ala") { pisz("to Ala") }   # brak = "Ala" daje fałsz #
}
```

## If-ologia

Pisanie operacji warunkowych:

```
jeżeli (<warunek>) {<instrukcje>}

jeżeli (<warunek>) {<instrukcje>} inaczej {<instrukcje>}

jeżeli (<warunek>) {<instrukcje>} 
inaczej jeżeli (<warunek>) {<instrukcje>}
inaczej {<instrukcje>}

jeżeli (<warunek> oraz <warunek>) {<instrukcje>}
```

## Komentarze

- Komentarz zaczyna się od `#`, a kończy na następnym `#`. Może obejmować kilka linii.
- Nie można ich zagnieżdżać (pierwszy `#` po otwarciu zamyka komentarz).
- `#` wewnątrz tekstu w cudzysłowie nie jest komentarzem.
- Lekser pomija komentarz i nie zwraca tokenu.

Jeżeli komentarz nie zostanie zamknięty do końca pliku, to dostajemy błąd:

|Program|Komunikat|
|---|---|
|`start { # komentarz }`|`Błąd leksykalny (linia 1, kol. 9): Niezamknięty komentarz rozpoczęty tutaj.`|

Teraz posiadamy już wszystko aby napisać terminale do składni języka EBNF:

```
litera                  = (* dowolna litera Unicode, np. a, Z, ą, ż *) ;
cyfra                   = "0" | cyfra_niezerowa ;
cyfra_niezerowa         = "1" | "2" | "3" | "4" | "5" | "6" | "7" | "8" | "9" ;
identyfikator           = litera , { litera | cyfra | "_" } ; (* poza słowami zastrzeżonymi *)
liczba                  = ( "0" | cyfra_niezerowa , { cyfra } ) , [ "." , cyfra , { cyfra } ] ;
znak_tekstu             = (* dowolny znak oprócz '"' i '\' *) ;
znak_interpolowany      = (* dowolny znak oprócz '"', '\', '{' i '}' *) ;
ucieczka                = "\" , ( '"' | "\" | "r" | "n" | "t" | "{" | "}" ) ;
tekst                   = '"' , { znak_tekstu | ucieczka } , '"' ;
tekst_interpolowany     = '$"' , { znak_interpolowany | ucieczka | "{" , wyrażenie , "}" } , '"' ;

komentarz               = "#" , { (* dowolny znak oprócz '#' *) } , "#" ;
biały_znak              = (* dowolny biały znak Unicode, np. spacja, tabulator, nowa linia *) ;
```

## Żółwie

Żółw to wartość jednego z podstawowych typów. Każdy żółw ma nazwę (unikalną w całym programie), pozycję, kierunek, kolor i grubość pisaka, kolor wypełnienia, stan pisaka (opuszczony lub podniesiony) oraz widoczność. Wszystkie żółwie rysują na jednym wspólnym płótnie. Na starcie istnieje żółw domyślny `logi` (pozycja (0, 0), kierunek 0, czarny pisak opuszczony).

Żółwie są przekazywane przez referencję: po `b <- a` obie zmienne wskazują tego samego żółwia, a procedura, która dostaje żółwia w parametrze, porusza oryginał. Nie ma konwersji na typ żółw. `pisz` i interpolacja wypisują żółwia jako `żółw 'Ala'`. Dwóch żółwi nie można porównać przez `=` (to błąd typu), można za to sprawdzić `ż = brak` albo porównać nazwy.

### Tworzenie i pobieranie żółwi

|Wywołanie|Zwraca|Działanie|
|---|---|---|
|`żółw(nazwa)`|żółw|nowy żółw w (0, 0), kierunek 0, czarny pisak; powtórzona nazwa to błąd wykonania|
|`żółw(nazwa, pozycja, kierunek, kolor)`|żółw|pełna forma: `pozycja` to `pos(x, y)`, `kierunek` to liczba (jak w `ustaw_kierunek`), `kolor` to `Kolor(r, g, b)`|
|`GetŻółw(nazwa)`|żółw albo `brak`|szuka żółwia po nazwie; gdy nie istnieje, zwraca `brak` (nie zgłasza błędu)|
|`usuń_żółwia(nazwa)`|–|usuwa żółwia ze świata: znika z rysunku i nie znajdzie go `GetŻółw`, a to, co narysował, zostaje; brak żółwia to błąd wykonania|
|`pos(x, y)`|pozycja|punkt na płótnie|
|`Kolor(r, g, b)`|kolor|składowe 0-255, inaczej błąd wykonania|

```
start {
    ala <- żółw("Ala")
    bartek <- żółw("Bartek", pos(50, 0), 90, Kolor(255, 0, 0))
    felek <- GetŻółw("Felek")      # brak, jeśli nie ma takiego żółwia #
}
```

Zmienna, która wskazuje usuniętego żółwia, nadal działa i nadal nim rysuje. Można usunąć także `logi`. Polecenia bez wskazania żółwia dalej wykonuje wtedy `logi`, tylko jego samego nie widać na rysunku.

### Jak wydać polecenie żółwiowi

Są cztery sposoby:

1. **Bez wskazania żółwia.** Polecenie wykonuje żółw aktywny, a poza blokiem `Run` jest nim `logi`: `np(100)`.
2. **Jako metoda.** Polecenie wykonuje wskazany żółw: `ala.np(100)`. Wskazać można zmienną albo wynik wywołania, np. `GetŻółw("Ala").np(10)`. Wariant `?.` opisuje sekcja "Brak, `??` i `?.`".
3. **Przez własną procedurę.** Metodą może być także procedura użytkownika: `ala.kwadrat(50)` wykonuje procedurę `kwadrat`, w której żółwiem aktywnym jest `ala`. Tak samo zadziała każda funkcja wbudowana, więc `ala.pisz("x")` to po prostu `pisz("x")`.
4. **W bloku `Run`.** Wszystkie polecenia bez wskazania żółwia w bloku wykonuje ten żółw:

```
oto wielokąt(ż, boki, długość) {
    powtórz(boki) {
        ż.np(długość)
        ż.pw(360 / boki)
    }
}

start {
    ala <- żółw("Ala")
    bartek <- żółw("Bartek", pos(50, 0), 90, Kolor(255, 0, 0))

    wielokąt(ala, 5, 80)       # przez parametr i metody #
    wielokąt(bartek, 3, 60)

    bartek.Run() {             # przez blok Run #
        powtórz(8) {
            np(40)
            pw(45)
        }
    }
}
```

Zasady bloku `Run`:

- Składnia to `<żółw>.Run() { ... }`. Blok nie tworzy własnego zasięgu zmiennych (jak każdy blok).
- Po wyjściu z bloku aktywny jest znowu poprzedni żółw. Bloki można zagnieżdżać.
- Aktywny żółw obowiązuje też w procedurach wywołanych z bloku, jeśli polecenia w nich nie wskazują żółwia.
- Gdy żółw może nie istnieć, można napisać `ż?.Run() { ... }`. Dla `brak` blok jest pomijany.
- W bloku `Run` nie można użyć `przerwij` ani `kontynuuj` do sterowania pętlą, która jest na zewnątrz bloku.
- Zwykłe `.Run()` na wartości `brak` to błąd wykonania, a na wartości, która nie jest żółwiem, błąd typu.

### Polecenia żółwia

Każde polecenie z tabeli działa jako funkcja (na żółwiu aktywnym) i jako metoda (`ż.np(10)`).

|Polecenie|Arg.|Typy|Działanie (Core)|
|---|---|---|---|
|`naprzód` (`np`)|1|liczba|`Forward(d)`; ujemna wartość cofa żółwia bez zmiany kierunku|
|`prawo` (`pw`)|1|liczba|`Right(stopnie)`|
|`lewo` (`lw`)|1|liczba|`Left(stopnie)`|
|`idź_do`|2|liczba x, liczba y|`SetPosition`, rysuje linię, gdy pisak opuszczony|
|`ustaw_kierunek`|1|liczba|`SetHeading` (0 = góra, rośnie zgodnie z ruchem wskazówek zegara)|
|`środek`|0|–|`Home()`: do (0,0), kierunek 0, rysuje linię, gdy pisak opuszczony|
|`podnieś_pisak` / `opuść_pisak`|0|–|`IsPenDown = false` / `true`|
|`kolor_pisaka`|3|liczby r, g, b|`PenColor`|
|`kolor_wypełnienia`|3|liczby r, g, b|`FillColor`|
|`grubość`|1|liczba > 0|`PenSize`|
|`ukryj_żółwia` / `pokaż_żółwia`|0|–|`IsVisible`|
|`okrąg`|1|liczba > 0|`Circle(r)`, sama obwódka: środek w bieżącej pozycji, kolor i grubość pisaka|
|`koło`|1|liczba > 0|`FillCircle(r)`, koło wypełnione kolorem wypełnienia, bez obwódki; środek w bieżącej pozycji|
|`początek_wypełnienia`|0|–|`BeginFill()`|
|`koniec_wypełnienia`|0|–|`EndFill()`, wielokąt powstaje przy co najmniej 3 punktach|

Przy podniesionym pisaku `np`, `idź_do`, `środek`, `okrąg` i `koło` niczego nie rysują. Wielokąt z `koniec_wypełnienia` rysuje się zawsze.

Metody pytające (zwracają wartość):

|Metoda|Zwraca|Działanie|
|---|---|---|
|`nazwa()`|tekst|nazwa żółwia|
|`pozycja()`|pozycja|`Pos`|
|`kolor()`|kolor|kolor pisaka (`PenColor`)|
|`poz_x()`, `poz_y()`|liczba|`Pos.X`, `Pos.Y`|
|`kierunek()`|liczba|`Heading`|

Właściwości żółwia (zapis bez nawiasów, np. `ala.pos`):

|Właściwość|Typ|Odczyt|Zapis|
|---|---|---|---|
|`pos`|pozycja|to samo co `pozycja()`|przesuwa żółwia, rysuje linię, gdy pisak opuszczony (jak `idź_do`)|
|`heading`|liczba|to samo co `kierunek()`|ustawia kierunek (jak `ustaw_kierunek`)|
|`color`|kolor|to samo co `kolor()`|zmienia kolor pisaka; koloru wypełnienia nie zmienia|
|`name`|tekst|to samo co `nazwa()`|nie ma, nazwa jest stała|

```
start {
    ala <- żółw("Ala")
    ala.color <- Kolor(255, 0, 0)
    ala.pos <- pos(0, 50)
    ala.heading <- 90
    pisz($"{ala.pos} {ala.heading} {ala.color}")     # (0, 50) 90 (255, 0, 0) #

    bob <- żółw("Bob")
    bob.color <- ala.color                           # ten sam kolor co Ala #
}
```

### Błędy związane z żółwiami

|Program|Komunikat|
|---|---|
|`start { żółw("Ala") żółw("Ala") }`|`Błąd wykonania (linia 1, kol. 21): Żółw 'Ala' już istnieje.`|
|`start { ż <- GetŻółw("X") ż.np(10) }`|`Błąd wykonania (linia 1, kol. 29): Metoda 'np' wywołana na wartości 'brak'. Czy chodziło o '?.'?`|
|`start { usuń_żółwia("Ola") }`|`Błąd wykonania (linia 1, kol. 9): Nie ma żółwia 'Ola'.`|
|`start { x <- 5 x.np(10) }`|`Błąd typu (linia 1, kol. 18): Nie można wywołać metody 'np' na obiekcie typu liczba.`|
|`start { a <- żółw("A") a.name <- "B" }`|`Błąd wykonania (linia 1, kol. 24): Żółw nie ma właściwości do zapisu 'name'.`|

### Funkcje niezależne od żółwia

|Funkcja|Arg.|Typy|Działanie|
|---|---|---|---|
|`wyczyść`|0|–|`Canvas.Clear()`: usuwa rysunek, a żółwie i kolor tła zostają bez zmian|
|`kolor_tła`|3|liczby r, g, b|`Canvas.Background` ustawia kolor tła|
|`pisz`|1|dowolny|wypisuje wartość w osobnej linii na wyjście programu|
|`liczba`|1|tekst|zamienia na liczbę, błąd, gdy tekst nie jest liczbą|

### Wypisywanie zmiennych

Przykład:

```
start {
    x <- 5
    pisz($"x = {x}")                                # x = 5 #
    pisz($"suma: {x + 1}, parzyste: {x % 2 = 0}")   # suma: 6, parzyste: fałsz #
    pisz("koniec")                                  # koniec #
}
```

`pisz` przyjmuje wartość każdego typu, więc `pisz(x)` i `pisz($"{x}")` wypisują to samo:

|Typ|Przykład|Wynik|
|---|---|---|
|liczba|`pisz(2.50)`|`2.5`|
|tekst|`pisz("abc")`|`abc`|
|logiczna|`pisz(1 < 2)`|`prawda`|
|pozycja|`pisz(pos(50, 0))`|`(50, 0)`|
|kolor|`pisz(Kolor(255, 0, 0))`|`(255, 0, 0)`|
|żółw|`pisz(GetŻółw("logi"))`|`żółw 'logi'`|
|`brak`|`pisz(brak)`|`brak`|

## Zasięg zmiennych

- Program główny ma zmienne globalne, a każde wywołanie procedury ma własne zmienne lokalne.
- Procedura widzi tylko swoje parametry i zmienne lokalne. Nie widzi zmiennych globalnych ani zmiennych wywołującego, więc dane przekazujemy przez parametry.
- `x <- wartość` zmienia zmienną o tej nazwie w bieżącym zasięgu, a jeśli jej nie ma, tworzy ją.
- Parametry są zmiennymi lokalnymi i można je zmieniać. Nie wpływa to na wywołującego. Współdzielone są tylko żółwie: polecenie wydane żółwiowi z parametru porusza oryginał.
- Blok `{ }` nie tworzy własnego zasięgu: zmienna utworzona w `jeżeli` lub `powtórz` żyje do końca procedury (albo programu).
- Przykrywanie zmiennych nie występuje: zmienna lokalna i globalna o tej samej nazwie są niezależne, bo procedura nie widzi globalnych.
- Odczyt zmiennej, która nie została wcześniej przypisana, to błąd wykonania.
- Zmienna i procedura mogą mieć tę samą nazwę, bo zmienną zawsze zapisujemy jako `x` albo `x <-`, a procedurę wywołujemy samą nazwą.
- `spróbuj` i `złap` też nie tworzą zasięgu (patrz "Obsługa błędów w programie").

```
oto f() {
    wynik limit
}

start {
    limit <- 10
    pisz(f())
}
```

tutaj jest inny zasięg więc dostajemy błąd:

```
Błąd wykonania (linia 2, kol. 11): Nieznana zmienna 'limit'.
```

## Białe znaki

Spacje, tabulatory i nowe linie rozdzielają tokeny i poza tym nie mają znaczenia: poza tekstem w cudzysłowie i komentarzem są ignorowane. Instrukcje nie mają separatorów (ani średnika, ani końca linii jako końca instrukcji), więc `np(10) pw(90)` i zapis w dwóch liniach znaczą to samo.

Jedyny wyjątek: `$"`, `<-`, `<=`, `>=`, `<>`, `??` i `?.` są pojedynczymi tokenami i nie mogą mieć spacji w środku. Dlatego `x<-10`, `x <-10` i `x<- 10` są przypisaniami, a `x < -10` porównaniem.

## Konwertowanie typów

| z \ na   | liczba                 | tekst                            | logiczna | pozycja | kolor  |
| -------- | ---------------------- | -------------------------------- | -------- | ------- | ------ |
| liczba   | –                      | interpolacja `$"{x}"`            | nie ma   | nie ma  | nie ma |
| tekst    | funkcja `liczba("12")` | –                                | nie ma   | nie ma  | nie ma |
| logiczna | nie ma                 | interpolacja (`prawda`, `fałsz`) | –        | nie ma  | nie ma |
| pozycja  | nie ma                 | interpolacja (`(50, 0)`)         | nie ma   | –       | nie ma |
| kolor    | nie ma                 | interpolacja (`(255, 0, 0)`)     | nie ma   | nie ma  | –      |
| żółw     | nie ma                 | interpolacja (`żółw 'Ala'`)      | nie ma   | nie ma  | nie ma |
| `brak`   | nie ma                 | interpolacja (`brak`)            | nie ma   | nie ma  | nie ma |

- Interpolacja jest jedyną konwersją na tekst. Liczba nie ma zbędnych zer (`5`, `2.5`), a tekst zostaje bez zmian.
- `liczba("<tekst>")` przyjmuje opcjonalny minus, cyfry i opcjonalną część ułamkową (`"12"`, `"-3.5"`, także z zerami wiodącymi: `"007"`). Wszystko inne (`""`, `" 5"`, `"1e3"`, `"abc"`) to błąd wykonania.
- Nie ma "prawdziwych" i "fałszywych" wartości: warunek musi być typu logiczna, `"5" + 1` to błąd typu, a `1 = "1"` to błąd typu (a nie `fałsz`).
- Parametry procedur nie mają typów. Błąd typu pojawia się dopiero przy użyciu wartości.
- Typy są sprawdzane w trakcie działania, więc błąd typu w nieobliczonym wyrażeniu (prawy operand `oraz` / `lub`, nieużyta gałąź `jeżeli`) nie jest zgłaszany.
- Na typ żółw nie da się zamienić żadnej wartości. Żółwia po nazwie szuka `GetŻółw`.

Dozwolone typy operandów:

| Konstrukcja                                  | Dozwolone typy                                                                                                                      | Wynik                                            | Inne kombinacje                                     |
| -------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------ | --------------------------------------------------- |
| `+`                                          | liczba + liczba, tekst + tekst                                                                                                      | liczba, tekst                                    | błąd typu                                           |
| `-` `*` `/` `%`                              | liczba, liczba                                                                                                                      | liczba                                           | błąd typu                                           |
| `-` (jednoargumentowy)                       | liczba                                                                                                                              | liczba                                           | błąd typu                                           |
| `<` `>` `<=` `>=`                            | liczba, liczba albo tekst, tekst (teksty porównywane kodami znaków, bez wpływu ustawień regionalnych)                               | logiczna                                         | błąd typu (także dla pozycji i kolorów)             |
| `=` `<>`                                     | dwie wartości tego samego typu: liczba, tekst, logiczna, pozycja albo kolor (porównanie po wartości), albo dowolna wartość z `brak` | logiczna                                         | różne typy (poza `brak`) albo dwa żółwie: błąd typu |
| `nie`                                        | logiczna                                                                                                                            | logiczna                                         | błąd typu                                           |
| `oraz` `lub`                                 | logiczna, logiczna (prawy operand tylko, gdy jest obliczany)                                                                        | logiczna                                         | błąd typu                                           |
| `??`                                         | dowolne, dowolne (prawy operand tylko, gdy lewy jest `brak`)                                                                        | lewy operand, a gdy jest `brak`, prawy           | brak błędów typu                                    |
| `.metoda()`                                  | żółw                                                                                                                                | wynik metody                                     | `brak`: błąd wykonania; inny typ: błąd typu         |
| `?.metoda()`                                 | żółw albo `brak` (argumenty obliczane tylko, gdy lewy operand nie jest `brak`)                                                      | wynik metody, a dla `brak` wartość `brak`        | inny typ niż żółw i `brak`: błąd typu               |
| `.pos` `.heading` `.color` `.name`           | żółw                                                                                                                                | pozycja, liczba, kolor, tekst                    | `brak`: błąd wykonania; inny typ: błąd typu         |
| `?.pos` itd.                                 | żółw albo `brak`                                                                                                                    | wartość właściwości, a dla `brak` wartość `brak` | inny typ niż żółw i `brak`: błąd typu               |
| `ż.pos <- p` `ż.heading <- k` `ż.color <- c` | `ż`: żółw, `p`: pozycja, `k`: liczba, `c`: kolor                                                                                    | –                                                | błąd typu (także, gdy `ż` to `brak`)                |
| `ż?.pos <- p` itd.                           | `ż`: żółw albo `brak` (prawa strona obliczana tylko, gdy `ż` nie jest `brak`)                                                       | –                                                | inny typ: błąd typu                                 |
| `<żółw>.Run() { ... }`                       | żółw                                                                                                                                | –                                                | `brak`: błąd wykonania; inny typ: błąd typu         |
| `<żółw>?.Run() { ... }`                      | żółw albo `brak` (wtedy blok jest pomijany)                                                                                         | –                                                | inny typ: błąd typu                                 |
| warunek w `jeżeli`                           | logiczna                                                                                                                            | –                                                | błąd typu                                           |
| liczba powtórzeń w `powtórz`                 | liczba całkowita nieujemna                                                                                                          | –                                                | zły typ: błąd typu, zła wartość: błąd wykonania     |
| nazwa w `żółw`, `GetŻółw`, `usuń_żółwia`     | tekst                                                                                                                               | –                                                | błąd typu                                           |
| `pos(x, y)`                                  | liczba, liczba                                                                                                                      | pozycja                                          | błąd typu                                           |
| `Kolor(r, g, b)`                             | liczba 0-255, liczba 0-255, liczba 0-255                                                                                            | kolor                                            | zły typ: błąd typu, zła wartość: błąd wykonania     |
| pozycja, kierunek i kolor w `żółw(...)`      | `pozycja`, liczba, `kolor`                                                                                                          | żółw                                             | błąd typu                                           |
| `{ ... }` w interpolacji, `pisz(w)`          | dowolna wartość, także żółw i `brak`                                                                                                | tekst                                            | brak błędów typu                                    |
| argumenty funkcji wbudowanych                | według tabel funkcji                                                                                                                | według tabel                                     | błąd typu                                           |

## Rodzaje błędów

Format komunikatu: `Błąd <rodzaj> (linia L, kol. K): Opis.`, gdzie rodzaj to `leksykalny`, `składni`, `typu` albo `wykonania`. Opis mówi, czego oczekiwano i co znaleziono, a czasem zawiera podpowiedź, np. `Czy chodziło o '?.'?`. Błędy wejścia i wewnętrzne nie mają pozycji. Linie i kolumny są liczone od 1. Komunikaty trafiają na standardowe wyjście błędów, a `pisz` na standardowe wyjście.

|Rodzaj|Zgłasza|Co wykrywa|Co się dzieje|
|---|---|---|---|
|leksykalny|lekser|niezamknięty tekst lub komentarz, nieznany znak, zła sekwencja ucieczki, zły zapis liczby (`007`, `5.`), liczba poza zakresem, przekroczony limit długości liczby, identyfikatora lub tekstu|zatrzymanie na pierwszym błędzie, bez uruchomienia|
|składniowy|parser|zła struktura: brak `{`, `}`, `(` lub `)`, `inaczej` bez `jeżeli`, `oto` w bloku, `przerwij` lub `kontynuuj` poza pętlą, przekroczone zagnieżdżenie|zatrzymanie na pierwszym błędzie, bez uruchomienia|
|składniowy|`SemanticAnalyzer`|nieznana procedura, zła liczba argumentów, powtórzona definicja, powtórzony parametr, nazwa wbudowana jako nazwa procedury, `wynik` poza procedurą|zatrzymanie na pierwszym błędzie, bez uruchomienia|
|typu|interpreter|operacja na wartości niewłaściwego typu|przerwanie programu w tym miejscu, chyba że w `spróbuj`|
|wykonania|interpreter|dzielenie przez zero, przepełnienie, nieznana zmienna, nieznana metoda lub właściwość, metoda na `brak`, zła liczba powtórzeń, nieistniejący lub powtórzony żółw, kolor poza zakresem, tekst nie jest liczbą, przekroczony limit (np. głębokości wywołań), niezłapane `rzuć`|przerwanie programu w tym miejscu, chyba że w `spróbuj`|
|wejścia|uruchamiacz|brak pliku, brak uprawnień do odczytu lub zapisu, zła opcja|komunikat; program się nie uruchamia, chyba że nie udał się dopiero zapis rysunku|
|wewnętrzny|najwyższy poziom|nieoczekiwany wyjątek w interpreterze (błąd w naszym kodzie)|komunikat, to się nie powinno zdarzać|

- Lekser, parser i `SemanticAnalyzer` zatrzymują się na pierwszym błędzie. Kolejne błędy po pierwszym często są jego skutkiem, a dzięki temu implementacja jest prosta. Program jest najpierw w całości parsowany i sprawdzany, więc przy błędzie leksykalnym lub składniowym nic się nie wykonuje.
- Kontrola przed startem obejmuje cały program, także gałęzie, które się nie wykonają. Nie obejmuje metod i właściwości (`x.f()`, `x.pos`), bo typ `x` jest znany dopiero w trakcie działania.
- Przy błędzie typu lub wykonania wyjście `pisz` z wcześniejszej części programu zostaje, a rysunek wykonany do tej chwili pozostaje. Reszta programu się nie wykonuje, interpreter wypisuje komunikat i kończy się normalnie. Wyjątek: błąd złapany przez `spróbuj` / `złap`.
- Interpreter nigdy nie kończy się nieobsłużonym wyjątkiem. Każdy wyjątek jest łapany na najwyższym poziomie i zgłaszany jako błąd odpowiedniego rodzaju (nieoczekiwane jako `Błąd wewnętrzny`).
- Kod wyjścia: 0 oznacza powodzenie, 1 błąd w programie (leksykalny, składniowy, typu, wykonania), 2 błąd wejścia, 3 błąd wewnętrzny.

Przykłady:

|Program|Komunikat|
|---|---|
|`start { x <- "abc }`|`Błąd leksykalny (linia 1, kol. 14): Niezamknięty tekst rozpoczęty tutaj.`|
|`start { jeżeli (prawda) np(1) }`|`Błąd składni (linia 1, kol. 25): Oczekiwano '{' po warunku 'jeżeli', a znaleziono identyfikator 'np'.`|
|`start { wynik 5 }`|`Błąd składni (linia 1, kol. 9): 'wynik' jest dozwolone tylko wewnątrz procedury.`|
|`oto np(x) { } start { }`|`Błąd składni (linia 1, kol. 1): Nazwa 'np' jest zajęta przez funkcję wbudowaną.`|
|`start { jeżeli (1) { } }`|`Błąd typu (linia 1, kol. 17): Warunek w 'jeżeli' musi być typu logiczna, otrzymano liczba.`|
|`start { x <- 10 / 0 }`|`Błąd wykonania (linia 1, kol. 17): Dzielenie przez zero.`|

Błąd wejścia dla nieistniejącego pliku:

```
Błąd wejścia: nie można otworzyć pliku 'program.logo' (plik nie istnieje).
```

## Obsługa błędów w programie: `spróbuj`, `złap` i `rzuć`

Błędy typu i wykonania normalnie przerywają program. Instrukcja `spróbuj` pozwala je złapać i kontynuować, a `rzuć` pozwala zgłosić własny błąd.

Składnia:

```
spróbuj {
    <instrukcje>
} złap (<identyfikator>) {
    <instrukcje>
}
```

Zasady:

- Wykonywany jest blok po `spróbuj`. Jeśli nie wystąpi błąd, blok `złap` jest pomijany.
- Gdy w bloku `spróbuj` (także w wywołanej z niego procedurze) wystąpi błąd typu lub wykonania, jego wykonanie kończy się natychmiast, a program przechodzi do bloku `złap`. Instrukcje po miejscu błędu nie wykonują się.
- Identyfikator w nawiasie to zmienna z opisem błędu. Dla błędu typu lub wykonania jest to tekst z pełnym komunikatem (w formacie z sekcji "Rodzaje błędów", np. `Błąd wykonania (linia 3, kol. 9): Dzielenie przez zero.`), a dla `rzuć` dokładnie ta wartość, która została rzucona. Można ją wypisać (`pisz(e)`) albo wstawić w interpolacji (`$"Nie udało się: {e}"`).
- Częścią składni są oba bloki: `złap` jest obowiązkowe, a bloki mogą być puste. Nie ma `finally`.
- Bloki nie tworzą zasięgu: zmienne przypisane w `spróbuj` (także przed błędem) i zmienna z `złap` żyją do końca procedury lub programu.
- Wcześniejsze wyjście `pisz` i rysunek zostają, a po złapanym błędzie program kończy się normalnie (kod wyjścia 0, jeśli nic innego go nie przerwie).
- `wynik` w bloku `spróbuj` lub `złap` kończy całą procedurę, tak jak w `powtórz`. `przerwij` i `kontynuuj` też nie są łapane i działają na najbliższą pętlę.
- Wyrażenia nieobliczone (prawa strona `oraz` / `lub`, nieużyta gałąź `jeżeli`) nie zgłaszają błędów, więc nie ma czego łapać.
- Błąd zgłoszony w bloku `złap` nie jest łapany przez ten sam `spróbuj`. Trafia do zewnętrznego `spróbuj` albo przerywa program.

Co jest łapane, a co nie:

|Rodzaj błędu|Łapany?|
|---|---|
|leksykalny|nie, program w ogóle się nie uruchamia|
|składniowy|nie, program w ogóle się nie uruchamia|
|typu|tak|
|wykonania|tak (także przekroczenie głębokości wywołań i innych limitów); wyjątkiem jest brak pamięci|
|zgłoszony przez `rzuć`|tak|
|wejścia|nie|
|wewnętrzny|nie|

Przykłady:

```
start {
    spróbuj {
        pisz(10 / 0)
    } złap (e) {
        pisz("coś poszło nie tak")
    }
}
```

```
start {
    spróbuj {
        ż <- GetŻółw("Nieistniejący")    # zwraca brak #
        ż.np(10)                         # błąd wykonania: metoda na 'brak' #
    } złap (błąd) {
        pisz(błąd)
    }
}
```

`spróbuj` można zagnieżdżać. Błąd łapie najbliższy `spróbuj`, a błąd w `złap` idzie do zewnętrznego:

```
start {
    spróbuj {
        spróbuj {
            x <- 10 / 0                  # dzielenie przez zero #
        } złap (wewnętrzny) {
            pisz($"wewnętrzny błąd: {wewnętrzny}")
            ż <- GetŻółw("Nieistniejący")
            ż.np(10)                     # błąd w złap, łapie go zewnętrzny #
        }
    } złap (zewnętrzny) {
        pisz($"zewnętrzny błąd: {zewnętrzny}")
    }
}
```

Często lepiej nie wywoływać błędu, tylko go uniknąć przez `brak`, `?.` i `??` (patrz "Brak, `??` i `?.`"). `spróbuj` zostawia się na błędy, których nie da się przewidzieć sprawdzeniem.

### Własne błędy: `rzuć`

Składnia: `rzuć <wyrażenie>`. Instrukcja przerywa program w tym miejscu tak samo jak błąd wykonania, a najbliższy `złap` dostaje wartość wyrażenia.

- Rzucić można wartość dowolnego typu. Po `rzuć 5` zmienna w `złap (e)` jest liczbą, więc `e + 1` daje `6`.
- `rzuć` w bloku `złap` przekazuje błąd dalej, do zewnętrznego `spróbuj`.
- Niezłapane `rzuć` kończy program błędem wykonania.

```
oto pierwiastek_kwadratu(pole) {
    jeżeli (pole < 0) {
        rzuć $"Pole nie może być ujemne: {pole}"
    }
    bok <- 0
    powtórz (100) {
        jeżeli (bok * bok = pole) { wynik bok }
        bok <- bok + 1
    }
    rzuć "Nie znam takiego kwadratu"
}

start {
    pisz(pierwiastek_kwadratu(49))        # 7 #
    spróbuj {
        pisz(pierwiastek_kwadratu(-4))
    } złap (e) {
        pisz(e)                           # Pole nie może być ujemne: -4 #
    }
}
```

|Program|Komunikat|
|---|---|
|`start { rzuć "za mało boków" }`|`Błąd wykonania (linia 1, kol. 9): Nieobsłużony błąd: za mało boków`|

## Słowa zastrzeżone i tokeny

### Słowa kluczowe (18)

Wielkość liter ma znaczenie (`Jeżeli` to zwykły identyfikator). Słów kluczowych nie można użyć jako nazwy zmiennej, parametru ani procedury.

```
słowo_zastrzeżone       = "start" | "oto" | "jeżeli" | "inaczej" | "powtórz" | "wynik"
                        | "lub" | "oraz" | "nie" | "prawda" | "fałsz" | "brak" | "Run"
                        | "spróbuj" | "złap" | "rzuć" | "przerwij" | "kontynuuj" ;
```

### Nazwy funkcji wbudowanych 

Nie można ich zdefiniować jako procedury (`oto np ...` to błąd składniowy). Mogą natomiast być nazwami zmiennych, bo zmienną zawsze zapisujemy jako `x` albo `x <-` (np. `liczba <- liczba("12")`).

```
naprzód np prawo pw lewo lw idź_do ustaw_kierunek środek
podnieś_pisak opuść_pisak kolor_pisaka kolor_wypełnienia grubość
ukryj_żółwia pokaż_żółwia okrąg koło początek_wypełnienia koniec_wypełnienia
poz_x poz_y kierunek nazwa pozycja kolor
żółw GetŻółw usuń_żółwia pos Kolor
wyczyść kolor_tła pisz liczba
```

### Tokeny rozróżniane przez lekser

|Token|Przykłady|Wartość tokenu|
|---|---|---|
|IDENTYFIKATOR|`kwadrat`, `idź_do`|nazwa|
|LICZBA|`5`, `2.5`|liczba (`decimal`)|
|TEKST|`"abc"`|tekst po rozwinięciu ucieczek|
|tekst interpolowany|`$"x = {x}"`|ciąg tokenów (patrz niżej)|
|LOGICZNA|`prawda`, `fałsz`|`true` albo `false`|
|pozostałe słowa kluczowe|`oto`, `jeżeli`, ...|– (16 osobnych rodzajów tokenów)|
|operatory|`+ - * / % = <> < > <= >= <- ?? ?. .`|–|
|separatory|`( ) { } ,`|–|
|KONIEC|koniec wejścia|–|

Komentarze lekser pomija i nie zwraca dla nich tokenu. Każdy token ma pozycję (linia, kolumna).

Tekst interpolowany lekser zwraca jako ciąg tokenów: początek (`$"`), części tekstu, `{`, tokeny wyrażenia, `}`, dalsze części tekstu i koniec (`"`). Wewnątrz tekstu `{` zaczyna wyrażenie, a poza tekstem `{` i `}` to nawiasy bloku. Lekser trzyma stos otwartych tekstów interpolowanych z licznikiem nawiasów `{`, żeby wiedzieć, czy `}` kończy wyrażenie w tekście czy blok.

### Ograniczenia języka

W języku nie ma:

- tablic ani innych kolekcji,
- pętli z warunkiem; jest tylko `powtórz`, które można skończyć wcześniej przez `przerwij`,
- wczytywania danych od użytkownika, dostępu do plików i losowości,
- funkcji matematycznych poza operatorami,
- dołączania innych plików: program to jeden plik źródłowy.

## Limity i zabezpieczenia

Interpreter wykonuje drzewo rekurencyjnie na stosie wywołań, więc nieograniczona rekurencja (np. `oto f() {f()}`) zabiłaby cały proces. Dlatego głębokość jest ograniczona, a program działa w osobnym wątku ze stosem 256 MB. Wszystkie limity są parametrami (`LexerOptions`, `ParserOptions`, `InterpreterOptions`):

|Parametr|Domyślnie|Zgłasza|Rodzaj błędu|
|---|---|---|---|
|długość literału liczbowego|64 znaki|lekser|leksykalny|
|długość identyfikatora|64 znaki|lekser|leksykalny|
|długość tekstu w kodzie|10 000 znaków|lekser|leksykalny|
|zagnieżdżenie (nawiasy, bloki, interpolacje)|100|parser|składniowy|
|głębokość wywołań procedur|1000|interpreter|wykonania|
|długość tekstu budowanego w programie|10 000 000 znaków|interpreter|wykonania|
|elementy rysunku|1 000 000 (w edytorze 100 000)|interpreter|wykonania|
|punkty wypełnianej figury|1 000 000|interpreter|wykonania|
|liczba żółwi|10 000|interpreter|wykonania|
|tekst wypisany przez `pisz`|bez limitu (w edytorze 1 000 000 znaków)|interpreter|wykonania|

Edytor ma niższe limity, bo każdy element rysunku jest w nim osobną kontrolką.

Oprócz tego cały proces może zająć najwyżej 2 GB pamięci (ustawienie `System.GC.HeapHardLimit`). Gdy jej zabraknie, program kończy się błędem wykonania, którego `spróbuj` nie łapie, a rysunek jest czyszczony.

```
Błąd leksykalny (linia 1, kol. 9): Przekroczono maksymalną długość identyfikatora (64 znaków).
Błąd składni (linia 1, kol. 113): Przekroczono maksymalne zagnieżdżenie (100).
Błąd wykonania (linia 1, kol. 11): Przekroczono maksymalną głębokość wywołań (1000).
Błąd wykonania (linia 1, kol. 29): Rysunek ma zbyt wiele elementów (najwyżej 1000000).
Błąd wykonania (linia 1, kol. 9): Programowi zabrakło pamięci.
```

# URUCHOMIENIE I WYMAGANIA

## Sposób uruchomienia

Potrzebny jest .NET SDK 10. Budowanie całego rozwiązania i testy:

```
dotnet build Logomocja.slnx
dotnet test Logomocja.slnx
```

Interpreter to program konsolowy (projekt `Logomocja.Cli`). Składa potok: źródło, lekser, parser, kontrola nazw, interpreter, a wyniki zapisuje na wyjściu. Poniżej `logomocja` oznacza `dotnet run --project Logomocja.Cli --`, np. `dotnet run --project Logomocja.Cli -- program.logo`.

```
logomocja <plik.logo>                  uruchom program z pliku
logomocja -e "<kod>"                   uruchom program podany jako tekst
logomocja -                            uruchom program wczytany ze standardowego wejścia
logomocja <plik.logo> -o wynik.svg     dodatkowo zapisz rysunek do pliku SVG
logomocja <plik.logo> --rysunek        dodatkowo wypisz elementy rysunku jako tekst
logomocja <plik.logo> --drzewo         wypisz drzewo składniowe zamiast uruchamiać program
logomocja --help                       pomoc
```

Bez żadnych argumentów uruchamia się krótki wbudowany program demonstracyjny.

|Opcja|Znaczenie|
|---|---|
|`-e`, `--eval <kod>`|źródłem programu jest podany tekst (drugie, obok pliku, źródło programu)|
|`-` (zamiast pliku)|źródłem programu jest standardowe wejście, wygodne w skryptach|
|`-o`, `--output <plik.svg>`|zapis rysunku do pliku SVG|
|`--rysunek`|po wyniku programu wypisuje elementy rysunku jako tekst (do testów akceptacyjnych)|
|`--drzewo`|wypisuje drzewo składniowe i kończy, nie wykonując programu i nie sprawdzając nazw procedur (do testów parsera)|
|`-h`, `--help`|pomoc|

Drzewo wypisuje osobny wizytor po węzłach (`AstPrinter`), a nie metody samych węzłów, więc węzły nie wiedzą o wypisywaniu.

### Wynik uruchomienia

|Sytuacja|Standardowe wyjście|Wyjście błędów|Kod wyjścia|
|---|---|---|---|
|program poprawny|wynik `pisz`|puste|0|
|błąd leksykalny lub składniowy|puste|komunikat|1|
|błąd typu lub wykonania|wynik `pisz` do błędu|komunikat|1|
|brak pliku albo zła opcja (błąd wejścia)|puste|`Błąd wejścia: ...`|2|
|nieudany zapis rysunku (błąd wejścia)|wynik `pisz`|`Błąd wejścia: ...`|2|
|błąd wewnętrzny|wynik `pisz` do błędu|`Błąd wewnętrzny: ...`|3|

### Edytor graficzny

```
dotnet run --project Logomocja.Editor
```

Okno edytora ma po lewej stronie pole z kodem, a pod nim pole z wyjściem `pisz` i komunikatem błędu. Po prawej stronie jest rysunek, ze środkiem układu współrzędnych na środku pola. Na starcie wczytany jest przykładowy program.

- `Run` uruchamia program z pola z kodem i rysuje wynik od nowa. Po błędzie wykonania widać rysunek zrobiony do tego miejsca.
- `Clear` czyści rysunek i wyjście. Kod zostaje.

Edytor nie wczytuje ani nie zapisuje plików, a kod trzeba do niego wkleić lub wpisać. Zapis do SVG jest tylko w wersji konsolowej.

## Wejście

- Źródło programu to plik tekstowy UTF-8 (BOM dopuszczalny), ciąg znaków (`-e`) albo standardowe wejście. Wszystkie trzy trafiają do leksera przez ten sam interfejs czytający znaki (`TextReader`), więc lekser jest leniwy: czyta tylko tyle, ile potrzeba do zwrócenia jednego tokenu.
- Końce linii `\n`, `\r\n` i `\r` liczą się jako jedna nowa linia. Pozycje (linia, kolumna) są liczone od 1. Kolumna to numer znaku w linii (nie bajtu), a tabulator jest jednym znakiem. Emoji liczy się jako dwa znaki, tak jak w C#.
- W trakcie działania program nie czyta żadnych danych od użytkownika (nie ma funkcji wejścia), więc jedynym wejściem jest jego kod.
- Program użytkownika nie ma dostępu do plików, sieci ani innych procesów. Jego jedyne skutki to tekst na wyjściu i rysunek.

## Wyjście

|Strumień|Zawartość|
|---|---|
|standardowe wyjście|wynik `pisz`: tekst i nowa linia systemu, UTF-8 bez BOM|
|standardowe wyjście błędów|komunikaty błędów w formacie z sekcji "Rodzaje błędów"|
|plik SVG (opcja `-o`)|rysunek|
|standardowe wyjście (opcja `--rysunek`)|lista elementów rysunku po wyniku programu|

- Przed wypisaniem komunikatu błędu wyjście standardowe jest opróżniane, więc kolejność wyniku i komunikatu jest zawsze poprawna.
- `pisz` zapisuje do wstrzykiwanego `TextWriter`: w programie jest to konsola, a w testach bufor w pamięci.
- Liczby w tekście są zapisywane niezależnie od ustawień regionalnych (kropka dziesiętna).

### Rysunek w pliku SVG

- Obraz ma zawsze rozmiar 800 × 600, a (0, 0) jest w jego środku. Widać więc x od -400 do 400 i y od -300 do 300. To, co wychodzi poza ten obszar, jest zapisane w pliku, ale go nie widać.
- Oś Y jest skierowana do góry (renderer odwraca ją w SVG).
- Tło ma kolor płótna (domyślnie biały).
- Elementy są rysowane w kolejności dodania (odcinki, okręgi, koła i wielokąty wypełnione). Na końcu rysowani są widoczni żółwie jako trójkąty obrócone o swój kierunek, w kolorze pisaka.
- Rysunek jest zapisywany także po błędzie typu lub wykonania (to, co zostało narysowane do momentu błędu). Po błędzie leksykalnym lub składniowym program się nie uruchamia, więc pliku nie ma.
- `SvgRenderer` to jedna z implementacji `IRenderer`. Tę samą abstrakcję wykorzystują zrzut tekstowy (`TextDumpRenderer`), edytor graficzny (`AvaloniaCanvasRenderer`) i testy (`TestRenderer`).

### Lista elementów (`--rysunek`)

Jedna linia na element, w kolejności dodania, a na końcu widoczni żółwie. Współrzędne mają do 6 miejsc po przecinku, bez zbędnych zer. Przez zaokrąglenia typu `float` zamiast `0` może pojawić się np. `-0.000008` albo `-0`, a zamiast `100` wartość `99.99999`.

```
LINE (0, 0) -> (0, 100) color=(0,0,0) width=1
CIRCLE (0, 100) r=20 color=(0,0,0) width=1
DISC (0, 100) r=5 fill=(0,0,0)
LINE (0, 100) -> (0, 101) color=(0,0,0) width=1
LINE (0, 101) -> (1, 101) color=(0,0,0) width=1
POLYGON [(0, 100), (0, 101), (1, 101)] fill=(0,0,0)
TURTLE (1, 101) heading=90 color=(0,0,0)
```

|Element|Skąd się bierze|
|---|---|
|`LINE`|ruch żółwia z opuszczonym pisakiem|
|`CIRCLE`|`okrąg`|
|`DISC`|`koło`|
|`POLYGON`|`koniec_wypełnienia`|
|`TURTLE`|widoczny żółw|

## Analiza wymagań

### Wymagania funkcjonalne

|ID|Wymaganie|
|---|---|
|WF1|Wczytanie programu z pliku, z ciągu znaków i ze standardowego wejścia.|
|WF2|Analiza leksykalna: leniwa, tokeny z wartością (liczba, tekst po rozwinięciu ucieczek) i pozycją, limity długości i zakresu.|
|WF3|Analiza składniowa budująca od razu hierarchię obiektów do interpretacji, a po niej kontrola nazw i arności wywołań przed startem programu.|
|WF4|Typy liczba, tekst, logiczna, żółw, pozycja i kolor, typowanie dynamiczne i silne, bez niejawnych konwersji.|
|WF5|Zmienne tworzone i zmieniane przez `<-`, z zasadami zasięgu (procedura widzi tylko parametry i własne zmienne).|
|WF6|Operatory arytmetyczne, porównań i logiczne z priorytetami i łącznością, nawiasy, konkatenacja tekstów.|
|WF7|Teksty z ucieczkami, nowymi liniami i interpolacją `$"..."`, komentarze `# ... #`.|
|WF8|Instrukcja warunkowa z łańcuchem `inaczej jeżeli` i pętla `powtórz` z `przerwij` i `kontynuuj`.|
|WF9|Definiowanie procedur z parametrami, zwracanie wartości przez `wynik`, rekurencja bezpośrednia i wzajemna, przekazywanie argumentów przez wartość (żółwi przez referencję).|
|WF10|Funkcje wbudowane obsługiwane tak samo jak procedury użytkownika (wspólny rejestr).|
|WF11|Wiele żółwi na wspólnym płótnie: tworzenie, wyszukiwanie i usuwanie (`żółw`, `GetŻółw`, `usuń_żółwia`), metody i właściwości żółwia, blok `Run` i domyślny żółw `logi`.|
|WF12|Rysowanie: odcinki, okręgi, koła, wypełnione wielokąty, kolor i grubość pisaka, pisak w górę i w dół, widoczność żółwia, kolor tła.|
|WF13|Wyjście tekstowe `pisz`.|
|WF14|Obsługa błędów sześciu rodzajów. Błędy w programie mają pozycję i opis: czego oczekiwano i co znaleziono.|
|WF15|Eksport rysunku do SVG oraz tekstowy zrzut rysunku i drzewa składniowego (do testów).|
|WF16|Obsługa błędów w programie: `spróbuj`, `złap` i `rzuć`.|
|WF17|Wartość `brak` oraz operatory `??` i `?.`.|
|WF18|Edytor graficzny: wpisanie programu, uruchomienie, podgląd rysunku i wyjścia.|

### Wymagania niefunkcjonalne

|ID|Wymaganie|Jak jest spełnione i weryfikowane|
|---|---|---|
|WN1|Niezawodność|Interpreter nigdy nie kończy się nieobsłużonym wyjątkiem. Limity głębokości wywołań, zagnieżdżenia, rozmiarów i pamięci chronią przed awarią. Testy limitów.|
|WN2|Jakość komunikatów błędów|Każdy błąd ma rodzaj, pozycję (linia, kolumna), opis i, gdzie się da, podpowiedź. Testy sprawdzają dokładne komunikaty.|
|WN3|Testowalność|Wejściem testów są ciągi znaków i ciągi tokenów, nie pliki. `Core` nie zależy od UI dzięki `IRenderer`, a `TestRenderer` zapisuje rysunek.|
|WN4|Modularność|Zależności są jednokierunkowe: `Language` i `Core` nie zależą od niczego, `Runtime` zależy od obu. Funkcje wbudowane to wpisy w rejestrze.|
|WN5|Wydajność|Lekser jest leniwy. Pętla z milionem obiegów wykonuje się w ok. 0,2 s razem ze startem programu (wersja Release).|
|WN6|Przenośność|C# na .NET, wieloplatformowo. UTF-8, kropka dziesiętna i porównania tekstów kodami znaków, bez zależności od ustawień regionalnych.|
|WN7|Deterministyczność|Ten sam program daje to samo wyjście i ten sam rysunek (brak losowości, stały format liczb i zrzutu rysunku).|
|WN8|Rozszerzalność|Nowa funkcja wbudowana to wpis w rejestrze bez zmian w gramatyce (tak powstało `koło`). Nowy kształt to nowa klasa `Drawable` i metoda w `IRenderer`.|
|WN9|Użyteczność języka|Polskie słowa kluczowe, skróty `np`, `pw`, `lw`, brak separatorów instrukcji, jedna konstrukcja na jedno zadanie.|
|WN10|Czytelność i utrzymanie kodu|Każda produkcja gramatyki ma swoją funkcję w parserze i komentarz EBNF nad nią (tabela w dodatkach). Wizytor do wypisywania drzewa jest osobną klasą.|
|WN11|Bezpieczeństwo|Program użytkownika nie ma dostępu do plików, sieci ani procesów, a zużycie zasobów ograniczają limity.|

### Zgodność z wymaganiami prowadzących

|Wymaganie|Realizacja|
|---|---|
|typy liczbowe, operacje o różnym priorytecie, nawiasy|`liczba` (`decimal`), tabela operatorów, EBNF wyrażeń|
|tekst, konkatenacja, dowolne znaki w tekście|`tekst`, `+`, ucieczki `\"`, `\n`, `\r`, `\t`, `\\`, `\{`, `\}`, nowa linia w tekście|
|komentarze|`# ... #`|
|niestandardowy typ danych|`żółw`, `pozycja` i `kolor`|
|zmienne, typowanie, zakresy|`<-`, typowanie dynamiczne i silne, sekcja "Zasięg zmiennych"|
|przynajmniej jedna instrukcja warunkowa i pętla|`jeżeli` / `inaczej`, `powtórz`|
|własne funkcje ze zmiennymi lokalnymi, przekazywanie argumentów|`oto ...`, parametry lokalne, przekazywanie przez wartość (żółwie przez referencję)|
|rekurencja|rekurencja bezpośrednia i wzajemna, limit głębokości 1000|
|funkcje wbudowane jak funkcje użytkownika|wspólny rejestr i to samo wywołanie|
|obsługa błędów, interpreter się nie wywala|sześć rodzajów błędów, limity, łapanie wyjątków na najwyższym poziomie|
|błędy semantyczne wykrywane przed startem|`SemanticAnalyzer`: nazwy i arność procedur, powtórzone definicje, `wynik` poza procedurą|
|leniwy lekser, dwa źródła, token z wartością i pozycją|`TextReader`, plik i ciąg znaków, `Token` z wartością i pozycją|
|parser buduje od razu strukturę do interpretacji|drzewo instrukcji budowane w parserze, `--drzewo` do podglądu|
|testy jednostkowe (ciągi znaków i tokenów), negatywne, akceptacyjne|`Logomocja.Tests`, w tym 37 programów z oczekiwanym wynikiem|

---

# ARCHITEKTURA I MODUŁY PROJEKTU

Projekt został podzielony na niezależne moduły o jednokierunkowych zależnościach. Główne komponenty potoku przetwarzania nie wiedzą o swoim istnieniu nawzajem – komunikują się wyłącznie poprzez przekazywanie ustrukturyzowanych danych, co zapewnia wysoką modularność i ułatwia testowanie.

## Struktura projektów i zależności

Całe rozwiązanie składa się z następujących projektów fizycznych, izolujących od siebie poszczególne warstwy logiki:

|**Projekt**|**Zawartość**|**Zależy od**|
|---|---|---|
|Logomocja.Core|`Position`, `Color`, `Turtle`, `World`, `Canvas`, `Drawable` (`LineSegment`, `Circle`, `FilledCircle`, `FilledPolygon`), `IRenderer`|nic|
|Logomocja.Language|`SourceReader`, `SourcePosition`, `Token`, `Lexer`, węzły drzewa, `Parser`, `SemanticAnalyzer`, `AstPrinter`, `IAstVisitor<T>`|nic|
|Logomocja.Runtime|`ProgramRunner`, `Interpreter`, `Environment`, `BuiltinRegistry`, `ICallable`, `InterpreterOptions`, `RuntimeError`|`Core`, `Language`|
|Logomocja.Cli|`Program` (opcje, kody wyjścia), `SvgRenderer`, `TextDumpRenderer` (zrzut `--rysunek`)|`Runtime`, `Core`, `Language`|
|Logomocja.Editor|okno edytora i `AvaloniaCanvasRenderer`, technologia: Avalonia|`Runtime`, `Core`, `Language`|
|Logomocja.Tests|testy każdej warstwy z osobna, `TestRenderer` zapisuje wywołania rysowania zamiast rysować|wszystkie poza edytorem|

Architektura opiera się na jednokierunkowym potoku przetwarzania (pipeline).

Nazwa `Position` w `Core` oznacza punkt (x, y), a pozycja w tekście programu (linia, kolumna) nazywa się `SourcePosition`, żeby `Runtime` mógł używać obu bez kolizji.

## Interfejsy między modułami

|**Interfejs**|**Zdefiniowany w**|**Implementuje**|**Używa**|**Po co**|
|---|---|---|---|---|
|`TextReader` (.NET)|.NET|plik, ciąg znaków, standardowe wejście|`Lexer`|wspólne źródło znaków czytane leniwie|
|`ITokenSource` (`NextToken()` zwraca `Token`)|`Language`|`Lexer`|`Parser`|parser pobiera tokeny leniwie, a w testach dostaje gotową listę tokenów|
|`IAstVisitor<T>`|`Language`|`SemanticAnalyzer`, `AstPrinter`, `Interpreter`|węzły drzewa (`Accept`)|kontrola, wypisywanie i wykonywanie drzewa bez dopisywania kodu do węzłów|
|`ICallable` (nazwa, dozwolone arności, wywołanie)|`Runtime`|funkcje wbudowane i procedury użytkownika|`Interpreter`|jeden sposób wywołania dla obu rodzajów funkcji|
|`IRenderer`|`Core`|`SvgRenderer`, `TextDumpRenderer`, `AvaloniaCanvasRenderer`, `TestRenderer`|`World.Render`|rysowanie niezależne od technologii|
|`TextWriter` (.NET)|.NET|konsola, bufor w pamięci|interpreter (`pisz`)|wyjście tekstowe|

Całość składa `ProgramRunner` z `Runtime`, wspólny dla wersji konsolowej i edytora. Tworzy lekser i parser, przekazuje drzewo i arności funkcji wbudowanych do `SemanticAnalyzer`, a potem uruchamia interpreter na `World` i `TextWriter`. Wynikiem jest `RunResult`: status, komunikat błędu i informacja, czy program w ogóle wystartował. Dopiero wtedy `Cli` albo edytor woła `World.Render` z wybranym rendererem.

## Graf przepływu danych i zależności

```mermaid
flowchart TD
    Source["Źródło (plik / ciąg znaków / stdin / edytor)"] -->|TextReader| Lexer["Lekser"]
    Lexer -->|"tokeny (leniwie)"| Parser["Parser"]
    Parser -->|"drzewo obiektów programu"| Semantic["SemanticAnalyzer"]
    Registry["Rejestr funkcji wbudowanych (Runtime)"] -.->|"nazwy i arności"| Semantic
    Semantic -->|"sprawdzone drzewo"| Interpreter["Interpreter"]
    Registry -.->|"wykonanie funkcji wbudowanych"| Interpreter
    Interpreter -->|"tekst (pisz)"| Console["TextWriter (konsola, pole edytora)"]
    Interpreter -->|"komendy żółwi"| World["World (Turtle, Canvas)"]
    World -->|"Render po wykonaniu"| Renderer["IRenderer (SVG, zrzut tekstowy, edytor, testy)"]

    Lexer -.->|błąd| ErrLex["Błąd leksykalny (zatrzymuje potok)"]
    Parser -.->|błąd| ErrParse["Błąd składni (zatrzymuje potok)"]
    Semantic -.->|błąd| ErrParse
    Interpreter -.->|błąd| ErrRun["Błąd typu lub wykonania (przerywa program)"]
```

## Podział ról

|**Moduł**|**Wejście**|**Wyjście**|**Kluczowe mechanizmy**|
|---|---|---|---|
|**Lekser**|strumień znaków (`TextReader`)|`Token` (rodzaj, wartość, linia, kolumna)|• leniwa tokenizacja (czyta tylko tyle, ile potrzeba do jednego tokenu) <br>• natychmiastowa konwersja (`"2.5"` od razu staje się `decimal`, tekst bez ucieczek) <br>• limity długości literałów, identyfikatorów i tekstów <br>• tryb interpolacji (stos otwartych tekstów z licznikiem nawiasów) <br>• zatrzymanie na pierwszym błędzie|
|**Parser**|`ITokenSource`|drzewo obiektów programu (węzły instrukcji i wyrażeń)|• zejścia rekurencyjne: każda produkcja ma swoją funkcję, a nad nią komentarz z linią EBNF <br>• węzły budowane od razu <br>• jeden token podglądu, bez cofania: przy instrukcji zaczynającej się od nazwy parser czyta całe odwołanie (np. `ala.pos`), a o jej rodzaju decyduje następny token <br>• kontrola, czy `przerwij` i `kontynuuj` są w pętli <br>• limit zagnieżdżenia, zatrzymanie na pierwszym błędzie|
|**SemanticAnalyzer**|drzewo, nazwy i arności funkcji wbudowanych|nic albo błąd składni|• najpierw zbiera wszystkie definicje `oto`, dlatego ich kolejność nie ma znaczenia <br>• nieznane procedury, zła liczba argumentów, powtórzone nazwy i parametry, `wynik` poza procedurą <br>• sprawdza cały program przed startem|
|**Interpreter**|drzewo obiektów programu|zmiany stanu `World` (rysunek) i tekst do `TextWriter`|• wykonuje drzewo jako wizytor `IAstVisitor<object?>` <br>• zasięg globalny i lokalny (procedura widzi tylko swoje zmienne) <br>• jeden rejestr wywołań dla funkcji wbudowanych i procedur `oto` <br>• stos aktywnych żółwi (blok `Run`, metody, domyślny `logi`) <br>• licznik głębokości wywołań i pozostałe limity <br>• `wynik`, `przerwij` i `kontynuuj` jako wyjątki C# <br>• błędy typu i wykonania z pozycją z węzła drzewa|
|**ProgramRunner**|`TextReader`, `World`, `TextWriter`|`RunResult`|• składanie potoku <br>• osobny wątek ze stosem 256 MB <br>• łapanie wszystkich wyjątków (nieoczekiwane jako błąd wewnętrzny), obsługa braku pamięci|
|**Cli**|argumenty wywołania i źródło programu|standardowe wyjście, wyjście błędów, plik SVG, kod wyjścia|• opcje, wybór źródła, kody wyjścia <br>• `SvgRenderer` i zrzut tekstowy rysunku (`--rysunek`)|
|**Editor**|kod z pola tekstowego|rysunek i tekst w oknie|• ten sam `ProgramRunner`, niższe limity <br>• `AvaloniaCanvasRenderer`|

## Struktury danych

|**Struktura**|**Moduł**|**Zawartość i użycie**|
|---|---|---|
|`Token`|`Language`|rodzaj, wartość (`decimal`, `bool`, tekst albo nazwa) i `SourcePosition`; strumień tokenów jest czytany leniwie|
|węzły drzewa|`Language`|niezmienne rekordy C#: instrukcje (`Statement`) i wyrażenia (`Expression`), każdy z pozycją; razem tworzą hierarchię (drzewo), pełna lista jest w dodatkach|
|arności procedur|`Language`|słownik nazwa → dozwolone liczby argumentów w `SemanticAnalyzer`, na początku z funkcjami wbudowanymi, potem uzupełniony o procedury `oto`|
|wartość|`Runtime`|`object?`: liczba (`decimal`), tekst (`string`), logiczna (`bool`), pozycja (`Position`), kolor (`Color`), żółw (`Turtle`, przez referencję), `brak` (`null`)|
|wywoływalne|`Runtime`|wspólny interfejs `ICallable` (nazwa, arności, wywołanie) dla funkcji wbudowanych i procedur użytkownika; słownik nazwa → wywoływalne|
|środowisko|`Runtime`|`Environment`: słownik nazwa → wartość dla zasięgu globalnego i osobny dla każdego wywołania procedury; liczbę otwartych wywołań liczy licznik głębokości|
|stos aktywnych żółwi|`Runtime`|stos obiektów `Turtle`; wierzchołek wykonuje komendy żółwia; na starcie zawiera `logi`|
|`World`|`Core`|słownik nazwa → `Turtle` i jeden `Canvas` (lista `Drawable` w kolejności dodania)|
|`Drawable`|`Core`|`LineSegment`, `Circle`, `FilledCircle`, `FilledPolygon` (niemutowalne), renderowane przez `IRenderer`|

### Od kodu do wyniku

Ten sam krótki program na każdym etapie potoku:

```
start {
    x <- 2 + 3 * 4
    pisz($"x = {x}")
}
```

Tokeny z leksera (w nawiasach kwadratowych wartość tokenu):

```
Start (linia 1, kol. 1)
LBrace (linia 1, kol. 7)
Identifier [x] (linia 2, kol. 5)
Assign (linia 2, kol. 7)
Number [2] (linia 2, kol. 10)
Plus (linia 2, kol. 12)
Number [3] (linia 2, kol. 14)
Star (linia 2, kol. 16)
Number [4] (linia 2, kol. 18)
Identifier [pisz] (linia 3, kol. 5)
LParen (linia 3, kol. 9)
InterpolatedStringStart (linia 3, kol. 10)
InterpolatedStringText [x = ] (linia 3, kol. 12)
LBrace (linia 3, kol. 16)
Identifier [x] (linia 3, kol. 17)
RBrace (linia 3, kol. 18)
InterpolatedStringEnd (linia 3, kol. 19)
RParen (linia 3, kol. 20)
RBrace (linia 4, kol. 1)
Eof (linia 4, kol. 2)
```

Drzewo z parsera (opcja `--drzewo`). Mnożenie jest głębiej niż dodawanie, bo wiąże mocniej:

```
(program
  (start
    (block
      (assign x (+ 2 (* 3 4)))
      (call pisz ($ "x = " x)))))
```

Wynik z interpretera:

```
x = 14
```

### Decyzje implementacyjne

- **Wizytor zamiast metod w węzłach.** Węzły drzewa przechowują tylko dane. `SemanticAnalyzer`, `AstPrinter` i `Interpreter` to trzy niezależne wizytory, więc węzły nie zależą od `Runtime`, a nową operację na drzewie można dodać bez ich zmiany.
- **`wynik`, `przerwij` i `kontynuuj` jako wyjątki.** Muszą wyjść naraz z wielu zagnieżdżonych bloków. Interpreter rzuca wewnętrzny wyjątek (`ReturnSignal`, `BreakSignal`, `ContinueSignal`), a łapie go wywołanie procedury albo pętla. `spróbuj` łapie tylko błędy programu, więc ich nie zatrzymuje.
- **Pominięty łańcuch `?.`.** Interpreter oznacza go osobnym znacznikiem, innym niż `brak`. Dzięki temu odróżnia łańcuch pominięty od metody, która naprawdę zwróciła `brak`. Znacznik zamienia się na `brak` na końcu łańcucha i nigdy nie trafia do zmiennej.
- **Osobna kontrola przed startem.** Parser nie musi znać funkcji wbudowanych, a kolejność definicji procedur jest dowolna.

# STRATEGIA TESTOWANIA

Podstawą weryfikacji są automatyczne testy (xUnit, `dotnet test`). Testy jednostkowe i integracyjne działają w pamięci: wejściem są ciągi znaków lub ciągi tokenów, nie pliki. Testy akceptacyjne uruchamiają cały interpreter na plikach z programami i porównują wynik z oczekiwanym. Testy negatywne (błędny program daje oczekiwany komunikat zamiast awarii) są równie ważne jak pozytywne.

## Tabela przypadków testowych

|**Poziom**|**Moduł**|**Wejście i sposób weryfikacji**|**Kluczowe przypadki (pozytywne [+] i negatywne [-])**|
|---|---|---|---|
|Jednostkowe|Core|metody `Turtle`, `World`, `Canvas` bez interpretera, `TestRenderer` zapisuje wywołania|**[+]** ruch i skręty (kwadrat wraca do (0,0)), normalizacja kąta, wypełnienie (5 punktów), kolejność rysowania, okrąg i koło <br>**[-]** duplikat i brak żółwia, `EndFill` bez `BeginFill`, wielokąt z dwóch punktów, podniesiony pisak|
|Jednostkowe|Lekser|tekst na wejściu, porównanie ciągu tokenów (rodzaj, wartość, pozycja); test leniwości (źródło nie jest czytane dalej, niż trzeba)|**[+]** każdy rodzaj tokenu, ucieczki, interpolacja, komentarze wielolinijkowe, `<-` kontra `<`, `x<-10` w czterech zapisach, wszystkie rodzaje końca linii <br>**[-]** niezamknięty tekst (L1), niezamknięty komentarz (L2), nieznany znak `@` (L3), zła ucieczka (L4), zła interpolacja (L5), limity długości (L6), zero wiodące, liczba poza zakresem|
|Jednostkowe|Parser|gotowa lista tokenów z atrapy `ListTokenSource`, bez leksera|**[+]** priorytety, przypisanie do właściwości, `Run`, interpolacja <br>**[-]** brakujący i niepasujący token, przekroczone zagnieżdżenie|
|Integracyjne|Lekser + parser|wejście: tekst; wynik: drzewo wypisane przez `AstPrinter`|**[+]** każda instrukcja i każdy operator, priorytety i łączność, łańcuchy wywołań <br>**[-]** brakujące nawiasy, pomylone `=` i `<-`, `przerwij` poza pętlą; błąd leksykalny zatrzymuje potok przed parserem|
|Integracyjne|SemanticAnalyzer|tekst; sprawdzany jest komunikat i pozycja|**[+]** poprawne programy, definicje w dowolnej kolejności <br>**[-]** nieznana procedura w każdym miejscu programu, zła liczba argumentów, powtórzone nazwy, `wynik` poza procedurą|
|Integracyjne|Interpreter|tekst; wyjście `pisz` w buforze i rysunek w `TestRenderer`|**[+]** wyrażenia i priorytety, przekazywanie przez wartość i referencję, zasięg zmiennych, `wynik` z podwójnej pętli, `?.` i `??`, wzajemna rekurencja, właściwości żółwia <br>**[-]** błędy typu i wykonania z dokładnym komunikatem i pozycją|
|Odpornościowe|Interpreter|„złośliwy” kod, częściowo z obniżonymi limitami, żeby test był szybki|**[+]** program z rekurencją na granicy limitu działa, długi łańcuch działań się oblicza <br>**[-]** nieskończona rekurencja, bardzo głębokie zagnieżdżenie, przepełnienie, tekst rosnący bez końca, za duży rysunek, brak pamięci|
|Jednostkowe|SvgRenderer|sprawdzenie wygenerowanego SVG|**[+]** pusty rysunek (800 × 600), linia, okrąg, koło, wielokąt, żółw, odwrócona oś Y, tło, niezależność od ustawień regionalnych|
|Jednostkowe|Cli|opcje `-e`, `-`, `-o`, `--rysunek`, `--drzewo`; kody wyjścia|**[+]** kod 0 dla poprawnego programu, rysunek zapisany także po błędzie wykonania <br>**[-]** brak pliku i zła opcja (kod 2), błąd w programie (kod 1), brak pliku SVG po błędzie składni|
|Akceptacyjne E2E|całość|37 programów z plików; porównanie standardowego wyjścia, wyjścia błędów, kodu wyjścia, a w części przypadków także drzewa i rysunku|**[+]** wybrane przykłady z tej dokumentacji i z pliku `Proste Przykłady.md`, wiele żółwi, wypełnienia, FizzBuzz <br>**[-]** L1-L6, nieznana procedura, pusty argument, zły typ warunku, błąd w środku programu: wcześniejsze wyjście zostaje, komunikat idzie na `stderr`|

## Uruchamianie i pokrycie

- Wszystkie testy: `dotnet test Logomocja.slnx`. Trwają poniżej sekundy.
- Testy akceptacyjne: katalog `Logomocja.Tests/Acceptance/cases` zawiera pliki o wspólnej nazwie: `nazwa.logo` (program), `nazwa.out` (oczekiwane standardowe wyjście), `nazwa.kod` (oczekiwany kod wyjścia) i w razie potrzeby `nazwa.err` (wyjście błędów, brak pliku oznacza puste), `nazwa.drzewo` (wynik `--drzewo`) oraz `nazwa.rysunek` (wynik `--rysunek`, współrzędne z tolerancją 0.001). Nowy przypadek dodaje się przez dołożenie plików, bez pisania kodu. Uruchamia je `dotnet test` razem z pozostałymi.
- Każda produkcja gramatyki i każda jej alternatywa ma co najmniej jeden test.

Liczba testów (stan na 26.12.2026):

|Część|Testy|
|---|---|
|Core|42|
|Lekser|168|
|Parser (z tekstu i z listy tokenów)|275|
|`AstPrinter`|8|
|`SemanticAnalyzer`|35|
|Interpreter (z testami odporności i limitów)|235|
|Cli i SVG|20|
|Akceptacyjne|37|
|**Razem**|**820**|

Pokrycie kodu testami (`dotnet test --collect:"XPlat Code Coverage"`):

|Projekt|Wiersze|Gałęzie|
|---|---|---|
|`Core`|99,3%|97,4%|
|`Language`|99,2%|96,8%|
|`Runtime`|98,8%|96,5%|
|`Cli`|93,9%|92,5%|

Edytor nie ma testów automatycznych, był sprawdzany ręcznie. Cały język działa w nim przez ten sam `ProgramRunner`, który jest przetestowany.

---

# DODATKI

## Produkcje gramatyki w kodzie

Każda produkcja części składniowej ma w `Parser.cs` funkcję, która ją rozpoznaje. Nazwy funkcji są angielskie, dlatego nad każdą jest komentarz z produkcją w EBNF.

|Produkcja|Funkcja parsera|Węzeł drzewa|
|---|---|---|
|`program`, `główny_blok`|`ParseProgram`|`ProgramNode`|
|`definicja_procedury`|`TryParseProcedure`|`ProcedureDefinition`|
|`lista_parametrów`|`TryParseParameters`|lista nazw w `ProcedureDefinition`|
|`blok`|`TryParseBlock`|`Block`|
|`instrukcja`|`TryParseStatement`|jedna z klas `Statement`|
|`instrukcja_id`, `odwołanie`|`TryParseIdentifierStatement`|`AssignmentStatement`, `MemberAssignmentStatement`, `RunStatement`, `CallStatement`|
|`instrukcja_warunkowa`|`TryParseIf`|`IfStatement`|
|`pętla_powtórz`|`TryParseRepeat`|`RepeatStatement`|
|`instrukcja_próby`|`TryParseTry`|`TryStatement`|
|`instrukcja_rzutu`|`TryParseThrow`|`ThrowStatement`|
|`powrót`|`TryParseReturn`|`ReturnStatement`|
|`przerwanie`|`TryParseBreak`|`BreakStatement`|
|`kontynuacja`|`TryParseContinue`|`ContinueStatement`|
|`argumenty`|`TryParseCallArguments`|lista wyrażeń w węźle wywołania|
|`lista_argumentów`|`TryParseArguments`|jak wyżej|
|`wyrażenie`|`TryParseExpression`|jedna z klas `Expression`|
|`alternatywa`|`TryParseOr`|`BinaryExpression`|
|`koniunkcja`|`TryParseAnd`|`BinaryExpression`|
|`negacja`|`TryParseNot`|`UnaryExpression`|
|`porównanie`, `operator_porównania`|`TryParseComparison`|`BinaryExpression`|
|`suma`|`TryParseSum`|`BinaryExpression`|
|`iloczyn`|`TryParseProduct`|`BinaryExpression`|
|`jednoargumentowy`|`TryParseUnary`|`UnaryExpression`|
|`domyślna`|`TryParseDefault`|`BinaryExpression`|
|`czynnik`, `część_metody`|`TryParseFactor`|węzły z `CallOrVar` ułożone w łańcuch|
|`CallOrVar`|`TryParseCallOrVar`|`IdentifierExpression`, `CallExpression`, `NullableCallExpression`, `MemberAccessExpression`|
|`podstawowy`|`TryParsePrimary`|`NumberLiteral`, `StringLiteral`, `BooleanLiteral`, `NullLiteral` i węzły zagnieżdżonych produkcji|
|`tekst_interpolowany`|`TryParseInterpolated`|`InterpolatedString`|

`BinaryExpression` i `UnaryExpression` powstają tylko wtedy, gdy operator naprawdę wystąpił. Samo `5` daje od razu `NumberLiteral`, a nie łańcuch pustych węzłów po kolejnych produkcjach.

`instrukcja_warunkowa` po `inaczej` trafia do gałęzi `Else` jako blok z jedną instrukcją `IfStatement`.
