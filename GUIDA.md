# Guida alla Soundboard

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
3. Profilo di input: **Studio**, che non filtra i suoni. Se non lo trovi, disattiva riduzione del rumore, cancellazione dell'eco e controllo automatico del guadagno.
4. Se l'inizio dei suoni viene tagliato, disattiva la sensibilità automatica e abbassa la soglia.

## Le due prove

### Su Discord

Con un amico in chiamata, oppure da solo con la prova del microfono in **Voce e video**, che ti fa sentire quello che sentirebbero gli altri.

| Cosa fai | Cosa deve succedere |
|---|---|
| Premi **Prova** | Quattro note, in cuffia e su Discord |
| Parli | La voce arriva chiara e senza un ritardo fastidioso |
| Chiudi Soundboard e parli | La voce arriva ancora |

### In Valorant, nel poligono

Apri prima Soundboard, poi il gioco.

| Cosa fai | Cosa deve succedere |
|---|---|
| Premi `Alt+1` | Partono le quattro note |
| Guardi l'arma mentre lo premi | **Non** cambia |
| Tieni premuto `Alt+1` | Il suono parte una volta sola |

Se con `Alt+1` cambia l'arma, prova `Alt+F1`: è il tasto di riserva.

## Per tornare indietro

1. Su Discord rimetti **Microphone (TONOR TC30 Audio Device)** come dispositivo di input.
2. In `mmsys.cpl`, scheda **Registrazione**, togli la spunta da **Ascolta il dispositivo**.
3. Per togliere VB-Cable, riapri `VBCABLE_Setup_x64.exe` come amministratore, premi **Remove Driver** e riavvia.
