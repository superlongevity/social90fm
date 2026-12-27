<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/logo-dark.svg">
  <img src="docs/logo-light.svg" alt="Social90FM logo" width="150">
</picture>

# Social90FM

Le card delle tue partite di Football Manager 27, da condividere.<br>
A fine partita compare nel gioco una card con il risultato, pronta da passare al telefono.

<a href="README.it.md"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/lang-it-on-dark.svg"><img src="docs/lang-it-on-light.svg" alt="Italiano" height="40"></picture></a>
&nbsp;
<a href="README.md"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/lang-en-off-dark.svg"><img src="docs/lang-en-off-light.svg" alt="English" height="40"></picture></a>

</div>

![Card del risultato e card del migliore in campo](docs/cards.png)

## Cosa fa

- **Card del risultato**: squadre, punteggio, marcatori, assist, cartellini e competizione, con il colore della competizione.
- **Card del migliore in campo**: foto, nome, ruolo e voto. I giocatori creati dal gioco hanno il volto che il gioco assegna loro.
- **Nomi cliccabili**: nel gioco, clicca un giocatore o una squadra sulla card per aprire la sua pagina.
- **Condivisione con codice QR**: inquadralo, scegli **Post** (4:5) o **Story** (9:16), scorri per scegliere la card e tieni premuto per condividerla.
- **Funziona anche con il risultato istantaneo**, prima o durante la partita.
- **Avviso di aggiornamento**: un piccolo avviso nel menu principale segnala quando esce una nuova versione.
- **Segue il tuo salvataggio**: se carichi un'altra carriera si riparte da zero. Resta solo l'ultima partita.

La card si chiude da sola dopo 8 secondi, oppure quando clicchi fuori. Il pulsante **90** nell'angolo in basso a destra la riapre.

I testi fissi delle card, come "Full Time", sono in inglese.

![La pagina sul telefono](docs/phone.png)

## Requisiti

- Football Manager 27 su Windows (provato con la versione Steam)
- [BepInEx 6](https://builds.bepinex.dev/projects/bepinex_be) per Unity IL2CPP, win-x64 (provato con la 6.0.0-be.760)
- Facoltativi: pacchetti di loghi e volti nella cartella `graphics` di Football Manager. Senza, le card non mostrano i loghi di squadre e competizioni. I giocatori senza foto hanno il ritratto o la sagoma del gioco.

## Installazione

1. Chiudi Football Manager.
2. Scarica `Social90FM.zip` dalle [Releases](https://github.com/superlongevity/social90fm/releases).
3. Estrai la cartella `Social90FM` in `Football Manager 27\BepInEx\plugins`.
4. Avvia il gioco e gioca una partita.

**Per rimuoverlo**, chiudi il gioco e cancella la cartella `Social90FM`. Non modifica i file del gioco, i salvataggi o le altre mod.

## Condivisione e rete

Il telefono deve essere sullo stesso Wi-Fi del PC. La card passa direttamente dal PC al telefono e non viene mai caricata online.

- Il link è casuale, funziona solo nella tua rete locale e scade dopo 3 minuti.
- La connessione non è cifrata, quindi evita i Wi-Fi pubblici.
- La prima volta Windows può chiedere il permesso di rete per Football Manager. Consenti solo le reti private.
- Il permesso vale per tutto il gioco e resta anche dopo aver rimosso il plugin. Puoi revocarlo in **Sicurezza di Windows > Protezione firewall e rete > Consenti app tramite firewall**.

## Controllo degli aggiornamenti

A ogni avvio il plugin chiede una volta a GitHub il numero dell'ultima versione. Non invia dati su di te o sulla tua partita e non scarica né installa nulla: il pulsante apre solo la pagina delle release nel browser.

Per spegnerlo, crea un file vuoto chiamato `no-update-check.txt` nella cartella `Social90FM`.

## Buono a sapersi

- Dopo un risultato istantaneo mancano i cartellini gialli, perché il gioco non li elenca.
- Rigori e risultato complessivo sono previsti, ma non ancora provati in una vera sfida di coppa.
- Loghi e foto vengono dai pacchetti grafici sul tuo PC, volti generati e sagome dalla tua copia del gioco. Qui non è incluso nulla di tutto questo.
- Un volto generato può richiedere qualche secondo. Se inquadri il QR prima che sia pronto, sul telefono arriva la sagoma.
- La sagoma è la stessa per uomini e donne.

## Compilarlo da soli

Copia questo repository in `BepInEx\plugins\Social90FM` e avvia `COMPILA.bat`. Usa il compilatore C# già presente in Windows, quindi non c'è nulla da installare. I commenti nel codice sono in italiano.

## Licenza

Codice: [MIT](LICENSE) © 2026 Superlongevity.

Il nome e i loghi Social90FM non sono coperti dalla licenza MIT. Se pubblichi una versione modificata, usa un nome e un logo diversi. Vedi [NOTICE](NOTICE.md) (in inglese).

Font: [Barlow e Barlow Condensed](fonts/Barlow/OFL.txt) (SIL Open Font License 1.1). Le cifre del voto sono disegnate con [Permanent Marker](licenses/PermanentMarker-Apache-2.0.txt) (Apache License 2.0).

Questo è un progetto amatoriale non ufficiale, non affiliato a Sports Interactive o SEGA né approvato da loro. Squadre, giocatori e loghi nelle immagini sono inventati.
