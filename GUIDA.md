# Guida a Open Soundboard

## Tutti i giorni

Apri `OpenSoundboard.exe` e gioca. Con la **X** la finestra sparisce ma i tasti continuano a funzionare: resta l'icona gialla vicino all'orologio, magari dentro la freccetta `^`. Un clic la riapre. Per chiuderla davvero: clic destro sull'icona, **Chiudi del tutto**.

La versione portable è un file solo: mettilo dove vuoi, non c'è niente da installare. Per averla sul desktop: clic destro sul file, **Invia a > Desktop (crea collegamento)**.

| Cosa vuoi fare | Come |
|---|---|
| Aggiungere un suono | Trascina il file nella finestra, o fai clic sul riquadro tratteggiato. Vanno bene MP3, WAV, M4A e MP4. Se dura più di 10 secondi scegli subito quale pezzo usare |
| Lanciarlo | Premi il suo tasto, da `Alt+1` in poi, o fai clic. Lo stesso tasto lo ferma, un altro suono prende il suo posto |
| Sentire più suoni insieme | **Impostazioni**, **Suoni sovrapposti**: fino a 8, poi si ferma il più vecchio |
| Rilanciare un suono mentre va | **Impostazioni**, **Ri-attivazione immediata**: riparte da capo. Con i suoni sovrapposti accesi si somma a se stesso |
| Fermare tutto | `Alt+C`, o **Ferma tutto** in basso |
| Cambiare gruppo | `Alt+6` va avanti, `Alt+Z` torna indietro. Il nome del gruppo lo senti solo tu |
| Cambiare nome, colore, emoji o tasto | Clic destro sul suono, **Modifica** |
| Usare un altro pezzo del file | Clic destro sul suono, **Taglia** |
| Spostare un suono | Trascinalo con il mouse: gli altri fanno posto. I tasti restano dove sono, quindi il primo suono ha sempre il primo tasto. `Esc` annulla |
| Portarlo in un altro gruppo | Trascinalo sulla scheda del gruppo, o clic destro, **Sposta in** |
| Eliminare un suono | Passaci sopra col mouse e premi la **X**. Hai 10 secondi per ripensarci: **Annulla**, o `Ctrl+Z` |
| Creare un gruppo | **+**, accanto alle schede. Per rinominarlo, spostarlo o eliminarlo: clic destro |
| Regolare il volume | I due cursori in basso: **Io** è quello che senti tu, **Amici** quello che sentono loro |
| Avere più suoni con un tasto | **Impostazioni**, **Suoni con un tasto in ogni gruppo**: fino a 12. Chi non aveva un tasto lo prende da solo |
| Cambiare la combinazione, per esempio da `Alt` a `Ctrl` | **Impostazioni**, **Tasto del primo suono**: premi quello nuovo. Gli altri suoni seguono sulla tastiera, in tutti i gruppi |
| Cambiare i tasti dei gruppi, di **Ferma tutto** o dell'overlay | **Impostazioni**, **Tasti** |
| Vedere gruppo e suoni sopra il gioco | `F8` mostra e nasconde l'overlay. Per cambiarlo: **Overlay**, in basso |

I tasti valgono solo per il gruppo aperto. Con i numeri si arriva a 9 suoni, perché `Alt+6` serve a cambiare gruppo; per averne 12 parti da `F1` o `Alt+F1`, che salta `Alt+F4`. I suoni in più si lanciano con un clic. I tasti che hai scelto a mano su un singolo suono non cambiano.

I suoni sono copie, in `Musica\Open Soundboard`: i tuoi file non vengono mai toccati. Per una copia di sicurezza basta copiare quella cartella.

## Le scorciatoie

Vanno bene quasi tutte: `Alt+1`, `F5`, un tasto da solo come `K`, o un tasto normale tenuto premuto con un altro, come `V+1`. Clicca sul campo e premi i tasti insieme. Restano fuori solo quelle che servono a Windows, come `Alt+F4` e `Alt+Tab`.

- Per avere `V+1`, `V+2` e così via in tutti i gruppi: **Impostazioni**, **Tasto del primo suono**, tieni `V` e premi `1`.
- Finché tieni `V`, il numero lo prende la soundboard: al gioco non dovrebbe arrivare, quindi non cambi arma. Funziona anche mentre cammini o stai abbassato, con `Maiusc` e `Ctrl`.
- `V` invece al gioco arriva. **In Valorant, di base, `V` apre il microfono della squadra**: cambialo nelle opzioni del gioco, o usa un altro tasto.
- Un tasto da solo fa partire il suono anche mentre scrivi in chat. Quelli funzione no.

Open Soundboard ascolta la tastiera solo se usi scorciatoie di questo tipo, e guarda solo i loro tasti.

## L'overlay

Un riquadro sopra il gioco con il gruppo aperto e i suoi suoni. I clic lo attraversano. Dal pulsante **Overlay** scegli:

- cosa mostrare: solo il gruppo, anche i suoni, anche i loro tasti;
- verticale o orizzontale;
- grandezza, sfondo e posizione. Intanto lo vedi sullo schermo, e puoi trascinarlo. Vicino al bordo si attacca da solo, e a destra si specchia.

Se i suoni hanno tutti lo stesso inizio, come `V+1` e `V+2`, `V+` è scritto una volta sola in cima e accanto ai suoni resta il numero.

È una finestra normale: non entra nel gioco e non ne legge la memoria. Per vederla, il gioco deve essere a schermo intero **in finestra** (Windowed Fullscreen). Resta sullo schermo principale. Se con l'overlay aperto il gioco ti sembra meno fluido, nascondilo con `F8`.

## I suoni sul telefono

Con [PhoneBox](https://github.com/ersinkoc/phonebox) il telefono mostra i gruppi e i suoni, con i loro colori, e li lanci toccandoli. Si collega una volta sola:

1. In Open Soundboard: **Impostazioni**, accendi **Mostra i suoni su PhoneBox**, **Salva**.
2. Nelle impostazioni di PhoneBox, **Scorciatoie**, crea un collegamento. Compila tutto prima di salvare:
   - nome: `Suoni`. Deve essere questo, perché la pagina lo cerca così;
   - comando: il percorso di `OpenSoundboard.exe`, senza virgolette. Lo trovi con clic destro sul file, **Copia come percorso**;
   - argomenti: `--suona`;
   - accendi **Accetta un numero da una pagina HTML personalizzata o da uno script**: minimo `0`, massimo `99999`, passo `1`.
3. Salva. Poi, in **Pagine**, importa [`open-soundboard.json`](phonebox/open-soundboard.json). PhoneBox avvisa che contiene codice: conferma. Se poi chiede se sostituire le pagine, premi **Annulla**: così la aggiunge alle tue. Salva di nuovo.

I suoni e i gruppi nuovi compaiono da soli. Sul telefono puoi sfogliare i gruppi senza cambiare quello aperto sul PC; se lo cambi sul PC, il telefono lo segue. Finché in Open Soundboard è aperta una finestra come **Impostazioni**, i tocchi tacciono, come i tasti.

Il telefono non preme tasti al posto tuo e la finestra non si apre sopra il gioco. Se sposti `OpenSoundboard.exe`, cambia il percorso anche in PhoneBox.

## Togliere i rumori dal microfono

Quando non parli il microfono tace: ventola, fruscio e tasti spariscono. Mentre parli si sentono molto meno, e la voce resta naturale. I suoni restano come sono.

La pulizia va calibrata sul tuo microfono, una volta sola:

1. Apri **Impostazioni** e premi **Calibra**, accanto a **Togli i rumori quando non parlo**.
2. Per 20 secondi **non parlare**: scrivi, clicca e muovi il mouse come in partita, con la ventola accesa.
3. Per altri 10 secondi **parla** come in partita, senza scrivere.
4. Riascolti il risultato, prima com'era e poi ripulito. Lo senti solo tu, poi la registrazione viene cancellata.
5. Se ti piace, premi **Salva**.

Rifallo se cambi microfono, lo sposti o ne cambi il volume in Windows. Se parli molto più piano di quando hai calibrato, qualche parola si può perdere.

Con **Toglili anche mentre parlo** spento, mentre parli passa la voce com'è, tasti compresi. Riaccendilo quando vuoi: non serve calibrare di nuovo.

Per ripulire la voce serve un po' di processore. Se il gioco lo occupa tutto, Open Soundboard lascia passare la voce originale e riprova dopo una decina di secondi: gli amici ti sentono sempre, al massimo tornano i tasti. In quei momenti c'è un avviso nella finestra.

Finché è accesa, la tua voce passa da Open Soundboard e arriva circa un decimo e mezzo di secondo dopo. Quando chiudi del tutto il programma torna quella normale.

In Gestione attività vedrai due Open Soundboard: la seconda ridà la voce agli amici se la prima si chiude male. Se chiudi con il microfono staccato, resta lì finché non lo ricolleghi. Per chiudere il programma usa **Chiudi del tutto**, non Gestione attività: potrebbe fermarle tutte e due.

### Se i tasti si sentono ancora troppo

Prima di tutto avvicina il microfono alla bocca, con la tastiera dietro, e calibra di nuovo: dimezzando la distanza la voce guadagna circa 6 dB sui tasti.

Con una scheda NVIDIA RTX puoi provare **NVIDIA Broadcast**, che lavora sulla scheda video. Questi passi non sono ancora stati provati, e in gioco può costare qualche FPS.

1. Scaricalo da <https://www.nvidia.com/broadcast-app> e installalo. Come microfono scegli il tuo, e come effetto solo la rimozione del rumore.
2. In `mmsys.cpl`, scheda **Registrazione**, apri il tuo microfono e togli la spunta da **Ascolta il dispositivo**.
3. Apri il microfono **NVIDIA Broadcast** e accendi lì **Ascolta il dispositivo**, verso **CABLE Input**.
4. In Open Soundboard lascia spenta la pulizia: ci pensa Broadcast. I suoni non ci passano, quindi restano interi.

Per tornare indietro rimetti la spunta sul tuo microfono e toglila da NVIDIA Broadcast.

## Se qualcosa non va

| Problema | Cosa fare |
|---|---|
| Gli amici sentono te ma non i suoni | Su Discord spegni la riduzione del rumore. Poi, in chiamata, apri **Impostazioni** e premi **Prova** accanto a **Dove sentono gli amici**: devono sentire quattro note |
| L'inizio dei suoni è tagliato | Su Discord disattiva la sensibilità automatica e abbassa la soglia |
| Gli amici non sentono né te né i suoni | Su Discord il dispositivo di input deve essere **CABLE Output** |
| Gli amici sentono i suoni ma non te | In Windows deve essere acceso **Ascolta il dispositivo**: vedi il punto 3 qui sotto. Se hai usato la pulizia della voce, guarda anche la riga dopo |
| Non ti sentono più dopo aver usato la pulizia della voce, per esempio se il PC si è spento di colpo | Collega il microfono e apri Open Soundboard con la pulizia accesa: dopo qualche secondo ti sentono, e poi anche quando la chiudi del tutto. Se hai fretta, su Discord scegli direttamente il tuo microfono: ti sentono subito, ma senza i suoni |
| La voce non ti sembra naturale | **Impostazioni**, spegni **Toglili anche mentre parlo**: tornano i tasti, ma la voce passa com'è |
| La pulizia taglia pezzi della tua voce, o lascia passare i tasti quando non parli | **Impostazioni**, **Calibra** di nuovo, con il microfono più vicino alla bocca e più lontano dalla tastiera |
| Tu non senti i suoni | **Impostazioni**, **Dove senti tu**: scegli le cuffie e premi **Prova** |
| Su un suono c'è scritto «già usato» | Quel tasto lo usa un altro programma. Clic destro, **Modifica**, e scegline un altro |
| Con `Alt+1` cambia anche l'arma | **Impostazioni**, **Tasto del primo suono**, e prova `Alt+F1` |
| L'overlay non si vede in gioco | Nelle opzioni video del gioco scegli lo schermo intero in finestra |
| Sul telefono i suoni si vedono ma non partono | In PhoneBox la scorciatoia deve chiamarsi `Suoni`, con il percorso giusto e il numero acceso. Se l'avevi salvata con un altro nome, eliminala e rifalla: PhoneBox ricorda il primo. PhoneBox e Open Soundboard vanno aperti nello stesso modo: non uno solo come amministratore |
| Il telefono dice che Open Soundboard è chiuso, ma è aperto | Accendi **Mostra i suoni su PhoneBox** e aspetta un minuto. La porta di PhoneBox deve essere quella di partenza, 8765 |
| `V+1` non parte in un programma aperto come amministratore | Windows non fa sentire quei tasti agli altri programmi: lì usa `Alt+1` o un tasto funzione |

## Da fare una volta sola

### 1. Installa VB-Cable, il microfono virtuale

1. Apri <https://vb-audio.com/Cable/> e scarica il pacchetto per Windows: `VBCABLE_Driver_Pack46.zip`, o uno più recente.
2. Clic destro sul file scaricato, **Estrai tutto**. Non avviarlo da dentro lo zip: darebbe errore.
3. Nella cartella estratta, clic destro su `VBCABLE_Setup_x64.exe`, **Esegui come amministratore**, poi **Install Driver**.
4. **Riavvia il PC.**

È gratuito; chi l'ha fatto accetta donazioni.

### 2. Rimetti cuffie e microfono al loro posto

Dopo l'installazione Windows può scegliere VB-Cable da solo, e non sentiresti più niente.

1. Premi `Windows+R`, scrivi `mmsys.cpl` e premi Invio.
2. Scheda **Riproduzione**: clic destro su **Cuffie**, **Imposta come dispositivo predefinito**.
3. Scheda **Registrazione**: fai lo stesso con il tuo microfono.

### 3. Manda la tua voce nel microfono virtuale

1. Nella stessa finestra, scheda **Registrazione**, doppio clic sul tuo microfono.
2. Scheda **Ascolto**: spunta **Ascolta il dispositivo**.
3. In **Riproduzione tramite questo dispositivo** scegli **CABLE Input (VB-Audio Virtual Cable)**. Se lasci quello predefinito, sentirai la tua voce in cuffia.
4. Premi **OK**.

Da qui in poi la tua voce passa sempre, anche a Open Soundboard chiusa.

### 4. Imposta Discord

In **Impostazioni utente > Voce e video** (i nomi possono cambiare un po' con gli aggiornamenti):

1. Dispositivo di input: **CABLE Output (VB-Audio Virtual Cable)**.
2. Dispositivo di output: le tue cuffie.
3. Profilo di input: **Studio**, che non filtra i suoni. Se non lo trovi, disattiva riduzione del rumore (**Krisp**), cancellazione dell'eco e controllo automatico del guadagno.

Krisp va tenuto spento: scambia i suoni per rumore e li cancella. Al suo posto puoi usare la pulizia della voce di Open Soundboard, che i suoni non li tocca.

## Per tornare indietro

1. Su Discord rimetti il tuo microfono come dispositivo di input.
2. In `mmsys.cpl`, scheda **Registrazione**, togli la spunta da **Ascolta il dispositivo**.
3. Per togliere VB-Cable, riapri `VBCABLE_Setup_x64.exe` come amministratore, premi **Remove Driver** e riavvia.

## Se un giorno modifichi il codice

Serve .NET SDK 10. Dalla cartella del progetto, con il programma chiuso:

```powershell
dotnet test
```

La versione portable, un `.exe` solo che gira senza .NET installato:

```powershell
dotnet publish src/OpenSoundboard -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o portable
```

La libreria che ripulisce la voce, `native/voicecleaner.dll`, è già pronta. Si ricompila solo se cambi il codice in `native/src`. Servono [Rust](https://rustup.rs) e un compilatore C: `gcc`, oppure gli strumenti C++ di Visual Studio. Ci vuole circa un quarto d'ora. Dalla cartella `native`:

```powershell
cargo build --release --locked
```

Poi copia `target/release/voicecleaner.dll` in `native`.
