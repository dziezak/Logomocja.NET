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