
# Zadatak 32:
Kreirati Web server koji vrši brojanje znakova interpunkcije u okviru fajla. Svi zahtevi serveru se
šalju preko browser-a korišćenjem GET metode. U zahtevu se kao parametar navodi naziv fajla.
Server prihvata zahtev, pretražuje root folder i sve njegove podfoldere za zahtevani fajl i vrši
brojanje. Ukoliko traženi fajl ne postoji, vratiti grešku korisniku. Takođe, ukoliko je reč o praznom
fajlu, vratiti odgovarajuću poruku korisniku.
Primer poziva serveru: http://localhost:5050/fajl.txt

Strategija upravljanja keš memorijom: Vremensko isticanje
## Aleksa Zdravković 19126
