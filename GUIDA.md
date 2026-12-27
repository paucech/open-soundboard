# Guida alla Soundboard

## Tutti i giorni

Apri `pubblicato\Soundboard.exe` e lasciala aperta mentre giochi. Per averla sul desktop: clic destro sul file, **Invia a > Desktop (crea collegamento)**.

| Cosa vuoi fare | Come |
|---|---|
| Aggiungere un suono | Trascina il file nella finestra, o fai clic sul riquadro tratteggiato. Vanno bene MP3, WAV, M4A e MP4. Se dura più di 10 secondi scegli subito quale pezzo usare |
| Lanciarlo | Premi il suo tasto, da `Alt+1` a `Alt+5`, o fai clic. Lo stesso tasto lo ferma, un altro suono prende il suo posto |
| Passare al gruppo dopo | `Alt+6`. Il nome del gruppo lo senti solo tu |
| Cambiare nome, colore, emoji o tasto | Clic destro sul suono, **Modifica** |
| Usare un altro pezzo del file | Clic destro sul suono, **Taglia** |
| Spostare o eliminare un suono | Clic destro sul suono |
| Creare un gruppo | **+ gruppo**. Per rinominarlo, spostarlo o eliminarlo: clic destro |
| Regolare il volume | I due cursori in basso: **Io** è quello che senti tu, **Amici** quello che sentono loro |
| Cambiare `Alt+6` | **Dispositivi**, in fondo |

I tasti valgono solo per il gruppo aperto. Dal sesto suono di un gruppo in poi il tasto lo scegli tu, oppure usi il clic.

I suoni sono copie, in `Musica\Soundboard`: i tuoi file non vengono mai toccati. Per una copia di sicurezza basta copiare quella cartella.

## Togliere i rumori dalla tua voce

Ventola, fruscio e tasti spariscono, i suoni della Soundboard restano come sono.

1. Apri **Dispositivi** e premi **Prova** accanto a **Togli i rumori dalla mia voce**.
2. Per 5 secondi parla e scrivi sulla tastiera. Poi riascolti la tua voce, prima com'era e poi ripulita. La senti solo tu. Rifallo anche parlando piano: una voce molto bassa può sparire insieme ai rumori.
3. Se ti piace, spunta la casella e premi **Salva**.

Finché è accesa, la tua voce passa da Soundboard e arriva circa un decimo di secondo dopo. Quando chiudi il programma torna quella normale.

In Gestione attività vedrai due Soundboard: la seconda ridà la voce agli amici se la prima si chiude male. Se chiudi con il microfono staccato, resta lì finché non lo ricolleghi. Per chiudere il programma usa la **X**, non Gestione attività: potrebbe fermarle tutte e due.

## Se qualcosa non va

| Problema | Cosa fare |
|---|---|
| Gli amici sentono te ma non i suoni | Su Discord spegni la riduzione del rumore. Poi, in chiamata, apri **Dispositivi** e premi **Prova** accanto a **Dove sentono gli amici**: devono sentire quattro note |
| L'inizio dei suoni è tagliato | Su Discord disattiva la sensibilità automatica e abbassa la soglia |
| Gli amici non sentono né te né i suoni | Su Discord il dispositivo di input deve essere **CABLE Output** |
| Gli amici sentono i suoni ma non te | In Windows deve essere acceso **Ascolta il dispositivo**: vedi il punto 3 qui sotto. Se hai usato la pulizia della voce, guarda anche la riga dopo |
| Non ti sentono più dopo aver usato la pulizia della voce, per esempio se il PC si è spento di colpo | Collega il microfono e apri Soundboard con la pulizia accesa: dopo qualche secondo ti sentono, e poi anche quando la chiudi. Se hai fretta, su Discord scegli direttamente il microfono TONOR: ti sentono subito, ma senza i suoni |
| Tu non senti i suoni | **Dispositivi**, **Dove senti tu**: scegli le cuffie e premi **Prova** |
| Su un suono c'è scritto «già usato» | Quel tasto lo usa un altro programma. Clic destro, **Modifica**, e scegline un altro |
| Con `Alt+1` cambia anche l'arma | Clic destro sul suono, **Modifica**, e prova `Alt+F1` |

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
3. Scheda **Registrazione**: fai lo stesso con **Microphone (TONOR TC30 Audio Device)**.

### 3. Manda la tua voce nel microfono virtuale

1. Nella stessa finestra, scheda **Registrazione**, doppio clic su **Microphone (TONOR TC30 Audio Device)**.
2. Scheda **Ascolto**: spunta **Ascolta il dispositivo**.
3. In **Riproduzione tramite questo dispositivo** scegli **CABLE Input (VB-Audio Virtual Cable)**. Se lasci quello predefinito, sentirai la tua voce in cuffia.
4. Premi **OK**.

Da qui in poi la tua voce passa sempre, anche a Soundboard chiusa.

### 4. Imposta Discord

In **Impostazioni utente > Voce e video** (i nomi possono cambiare un po' con gli aggiornamenti):

1. Dispositivo di input: **CABLE Output (VB-Audio Virtual Cable)**.
2. Dispositivo di output: le tue cuffie.
3. Profilo di input: **Studio**, che non filtra i suoni. Se non lo trovi, disattiva riduzione del rumore (**Krisp**), cancellazione dell'eco e controllo automatico del guadagno.

Krisp va tenuto spento: scambia i suoni per rumore e li cancella. Al suo posto puoi usare la pulizia della voce di Soundboard, che i suoni non li tocca.

## Per tornare indietro

1. Su Discord rimetti **Microphone (TONOR TC30 Audio Device)** come dispositivo di input.
2. In `mmsys.cpl`, scheda **Registrazione**, togli la spunta da **Ascolta il dispositivo**.
3. Per togliere VB-Cable, riapri `VBCABLE_Setup_x64.exe` come amministratore, premi **Remove Driver** e riavvia.

## Se un giorno modifichi il codice

Dalla cartella `Soundboard`, con il programma chiuso:

```powershell
dotnet test
```

```powershell
dotnet publish src/Soundboard -c Release -o pubblicato
```
