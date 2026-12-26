# Poprawne przykłady
## Podstawowy program
```
# Zwykła definicja procedury #
oto kwadrat (bok) {
    powtórz(4) {
        np(bok)
        pw(90)
    }
}

# Program właściwy #
start {
    kwadrat(100)
}
```

## Zmienne i operacje 
```
start {
    x <- 10
    y <- x * 2
    wartość <- (x + y) / 4
    pisz($"{x} {y} {wartość}")      # 10 20 7.5 #
}
```


## Pętle
### Największa z trzech liczb
```
oto większa(a, b) {
    jeżeli (a > b) {
        wynik a
    }
    wynik b
}

start {
    pisz($"max = {większa(większa(4, 9), 7)}")      # max = 9 #
}
```

### Tabliczka mnożenia ( pętla w pętli )
```
start {
    i <- 1
    powtórz (4) {
        wiersz <- ""
        j <- 1
        powtórz (4) {
            wiersz <- wiersz + $"{i * j} "
            j <- j + 1
        }
        pisz(wiersz)
        i <- i + 1
    }
}
```

wynik:

```
1 2 3 4 
2 4 6 8 
3 6 9 12 
4 8 12 16 
```

### `przerwij` i `kontynuuj`
```
start {
    i <- 0
    powtórz (100) {
        i <- i + 1
        jeżeli (i % 2 = 0) { kontynuuj }     # tylko nieparzyste #
        jeżeli (i > 7) { przerwij }          # koniec pętli #
        pisz(i)                              # 1, 3, 5, 7 #
    }
}
```

## Funkcje

### Podstawowe formy 

```
start {
    x <- 7

    # bez inaczej #
    jeżeli (x > 5) {
        np(10)
    }

    # z inaczej #
    jeżeli (x % 2 = 0) {
        pisz("parzysta")
    } inaczej {
        pisz("nieparzysta")
    }

    # łańcuch #
    jeżeli (x < 0) {
        pisz("ujemna")
    } inaczej jeżeli (x = 0) {
        pisz("zero")
    } inaczej jeżeli (x < 10) {
        pisz("mała")
    } inaczej {
        pisz("duża")
    }
}
```

### Zagnieżdżone i puste bloki
```
start {
    a <- 3
    b <- 8
    jeżeli (a < b) {
        jeżeli (b > 5) {
            pisz("a < b i b > 5")
        } inaczej {
            pisz("a < b i b <= 5")
        }
    } inaczej {
        jeżeli (a = b) { }
    }
}
```

### Złożone warunki (nie, oraz, lub, nawiasy, ??, brak)
```
start {
    x <- 4
    y <- 10
    ż <- GetŻółw("Ala")

    jeżeli ((x > 1 lub y < 0) oraz nie (x = y)) { pw(90) }
    jeżeli (ż = brak) { pisz("brak żółwia") }
    jeżeli (ż?.nazwa() = "Ala") { pisz("to Ala") }
    
    # Dzięki wyższemu priorytetowi ?? nie wymaga już zewnętrznych nawiasów przed = ani + #
    jeżeli (ż?.pozycja() ?? pos(0, 0) = pos(0, 0)) { pisz("w punkcie startu") }
    dystans <- ż?.poz_x() ?? 0 + 10
    
    jeżeli (nie prawda lub fałsz) { pisz("nigdy") }
}
```
### Złożone zagnieżdżenie wywołań wewnątrz argumentów funkcji
```
oto dodaj(a, b) {
    wynik a + b
}

start {
    x <- dodaj(dodaj(1, 2), dodaj(3, dodaj(4, 5)))
    pisz(x)                                    # 15 #
}
```
### Złożone warunki logiczne z wywołaniem funkcji i negacją
```
oto czy_gotowe(krok) {
    wynik krok = 10
}

start {
    x <- 5
    jeżeli (nie czy_gotowe(x) oraz x >= 0) { np(10) }
}
```


## program: Fraktalne drzewko
```
oto gałąź(długość, poziom) {
    jeżeli (poziom = 0) {
        wynik brak
    }
    np(długość)
    lw(30)
    gałąź(długość * 0.7, poziom - 1)
    pw(60)
    gałąź(długość * 0.7, poziom - 1)
    lw(30)
    np(-długość)
}

start {
    gałąź(80, 6)
}
```

## interpolacja fizzbuzz ( program z początku nauki )
```
oto fib(n) {
    jeżeli (n = 0 lub n = 1) {
        wynik n
    }
    wynik fib(n - 1) + fib(n - 2)
}

oto opis(i) {
    jeżeli (i % 15 = 0) {
        wynik "FizzBuzz"
    } inaczej jeżeli (i % 3 = 0) {
        wynik "Fizz"
    } inaczej jeżeli (i % 5 = 0) {
        wynik "Buzz"
    } inaczej {
        wynik $"{i}"
    }
}

start {
    i <- 1
    powtórz(15) {
        pisz($"{i}: {opis(i)}, fib({i}) = {fib(i)}")
        i <- i + 1
    }
}
```

## Wiele żółwi - Run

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

    wielokąt(ala, 5, 80)
    wielokąt(bartek, 3, 60)

    bartek.Run() {
        powtórz(8) {
            np(40)
            pw(45)
        }
    }
}
```

## Koła i właściwości żółwia

```
oto kwadrat(bok) {
    powtórz (4) {
        np(bok)
        pw(90)
    }
}

start {
    ala <- żółw("Ala", pos(-150, 0), 0, Kolor(0, 90, 200))
    powtórz (3) {
        ala.kolor_wypełnienia(255, 200, 0)
        ala.koło(20)                             # wypełnienie #
        ala.okrąg(20)                            # obwódka #
        ala.podnieś_pisak()
        ala.idź_do(ala.poz_x() + 60, 0)
        ala.opuść_pisak()
    }

    bob <- żółw("Bob")
    bob.podnieś_pisak()
    bob.pos <- pos(60, -20)
    bob.opuść_pisak()
    bob.color <- ala.color                       # ten sam kolor co Ala #
    bob.kwadrat(40)                              # własna procedura jako metoda #

    pisz($"{ala.name} jest w {ala.pos}")         # Ala jest w (30, 0) #
}
```

## Obsługa błędów

### Prosta obsługa błędów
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
        ż <- GetŻółw("Nieistniejący")
        ż.np(10)
    } złap (błąd) {
        pisz(błąd)
    }
}
```
### obsługa błędu
```
start {
    spróbuj {
        ż <- GetŻółw("Nieistniejący")
        ż.np(100)
    } złap (e) {
        pisz($"Nie udało się: {e}")
    }

    felek <- GetŻółw("Felek")
    felek?.np(10)

    cel <- felek?.pozycja() ?? pos(0, 0)
    kolor <- felek?.kolor() ?? Kolor(0, 0, 0)
    pisz($"cel = {cel}, kolor = {kolor}")
}
```
### Obsługa błędu z domyślną pozycją żółwia
```
oto bezpieczna_pozycja(imię) {
    ż <- GetŻółw(imię)
    wynik ż?.pozycja() ?? pos(0, 0)
}

start {
    p <- bezpieczna_pozycja("Ala")
    pisz($"Ala jest w {p}")

    nazwa_obcego <- GetŻółw("Bob")?.nazwa() ?? "nieznany"
    pisz(nazwa_obcego)
}
```

### Zagnieżdżenie spróbuj i minus po ??
```
oto podziel(a, b) {
    jeżeli (b = 0) {
        wynik brak
    }
    wynik a / b
}

start {
    spróbuj {
        spróbuj {
            x <- 10 / 0
        } złap (wewnętrzny) {
            pisz($"wewnętrzny błąd: {wewnętrzny}")
            ż <- GetŻółw("Nieistniejący")
            ż.np(10)
        }
    } złap (zewnętrzny) {
        pisz($"zewnętrzny błąd: {zewnętrzny}")
    }

    iloraz <- podziel(10, 0) ?? -1
    pisz($"iloraz = {iloraz}")
}
```


# Mini przykłady 

Tabela mówi o samej składni. Procedury `f`, `g` i `h` muszą być oczywiście zdefiniowane w programie.

| Przykład                | Oczekiwany wynik           |
| ----------------------- | -------------------------- |
| x <- 1 + 2 * 3          | Poprawny                   |
| x <- -(1 + 2)           | Poprawny                   |
| x <- nie prawda         | Poprawny                   |
| x <- 10 < 20 oraz 5 > 2 | Poprawny                   |
| x <- f(g(h(1)))         | Poprawny                   |
| a.pos <- pos(1, 2)      | Poprawny                   |
| a?.f().g()              | Poprawny                   |
| f()                     | Poprawne wywołanie funkcji |
| f(1,)                   | Błąd                       |
| f(,1)                   | Błąd                       |
| x <-                    | Błąd                       |
| x <- 007                | Błąd                       |
| x <- nie nie prawda     | Błąd                       |
| jeżeli { }              | Błąd                       |
| powtórz { }             | Błąd                       |
| x <- 1 2                | Błąd                       |
| a.pos                   | Błąd                       |

---

# Rzuć
## Walidacja argumentów w procedurze
```
oto bezpieczny_wielokąt(boki, długość) {
    jeżeli (boki < 3) {
        rzuć "Wielokąt musi mieć co najmniej 3 boki!"
    }
    jeżeli (długość <= 0) {
        rzuć $"Niepoprawna długość boku: {długość}"
    }

    powtórz(boki) {
        np(długość)
        pw(360 / boki)
    }
}

start {
    spróbuj {
        bezpieczny_wielokąt(2, 50)
    } złap (błąd) {
        pisz($"Przechwycono: {błąd}")
    }
}
```

## Propagacja błędu i ponowne rzucenie (rzuć wewnątrz złap)

```
oto podziel_równo(długość, części) {
    jeżeli (części < 1) {
        rzuć $"Liczba części musi być dodatnia, a jest {części}"
    }
    wynik długość / części
}

start {
    spróbuj {
        spróbuj {
            x <- podziel_równo(100, 0)
        } złap (e) {
            pisz($"Log wewnętrzny: {e}")
            rzuć $"Nie udało się podzielić odcinka: {e}"
        }
    } złap (główny_błąd) {
        pisz(główny_błąd)
    }
}
```

# Problemy 

Programy z błędami i komunikaty, które wypisuje interpreter.

## Ujemna liczba powtórzeń
```
start {
    powtórz (3 - 5) { np(10) }
}
```

```
Błąd wykonania (linia 2, kol. 16): Liczba powtórzeń musi być nieujemną liczbą całkowitą, otrzymano -2.
```

## Pusty argument w wywołaniu funkcji 
```
start {
    np(10, )
}
```

```
Błąd składni (linia 2, kol. 12): Oczekiwano wyrażenia po ',', a znaleziono ')'.
```

## Pomylenie przypisania z porównaniem
```
start {
    x < - 10
}
```

```
Błąd składni (linia 2, kol. 7): Oczekiwano '<-', '(', '.' lub '?.' po identyfikatorze, a znaleziono '<'.
```

## Metoda na nieistniejącym żółwiu
```
start {
    felek <- GetŻółw("Felek")
    felek.np(10)
}
```

```
Błąd wykonania (linia 3, kol. 11): Metoda 'np' wywołana na wartości 'brak'. Czy chodziło o '?.'?
```

## Brak dobrego korzystania z komentarzy 
```
start {
    # komentarz
    x <- 1
    pisz($"{x}")
}
```

Komentarz trzeba zamknąć drugim `#`, inaczej sięga do końca pliku:

```
Błąd leksykalny (linia 2, kol. 5): Niezamknięty komentarz rozpoczęty tutaj.
```
