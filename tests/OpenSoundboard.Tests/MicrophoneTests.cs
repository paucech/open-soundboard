using System.IO;
using NAudio.Wave;

namespace OpenSoundboard.Tests;

public sealed class MicrophoneTests : IDisposable
{
    // Il PC finto: la voce che Windows manda sul cavo, il microfono e le uscite.
    string? listened = "tonor";
    readonly HashSet<string> muted = [];
    bool rawVoiceThere = true;
    Exception? broken;
    Action<ReadOnlySpan<float>>? microphoneSays;
    readonly List<FakeOutput> outputs = [];
    int capturesOpen, captures, notices;
    readonly Microphone microphone;

    public MicrophoneTests()
    {
        microphone = new Microphone(_ => listened, Mute, Capture, Open);
        microphone.ProblemChanged += () => notices++;
        microphone.OutputId = "cavo";
    }

    public void Dispose() => microphone.Dispose();

    bool Mute(string output, bool mute)
    {
        if (!rawVoiceThere) return false;
        if (mute) muted.Add(output);
        else muted.Remove(output);
        return true;
    }

    IDisposable Capture(string id, Action<ReadOnlySpan<float>> write)
    {
        Assert.Equal("tonor", id);
        if (broken is not null) throw broken;
        microphoneSays = write;
        capturesOpen++;
        captures++;
        return new Closing(() =>
        {
            capturesOpen--;
            microphoneSays = null;
        });
    }

    IWavePlayer Open(string id)
    {
        if (broken is not null) throw broken;
        outputs.Add(new FakeOutput());
        return outputs[^1];
    }

    sealed class Closing(Action close) : IDisposable
    {
        public void Dispose() => close();
    }

    /// Passa un secondo in cui il microfono manda qualcosa, poi arriva il controllo.
    void Second()
    {
        microphoneSays?.Invoke(new float[NoiseFilter.Rate]);
        microphone.Check();
    }

    void Start()
    {
        microphone.Check();
        Second();
        Assert.Equal(["cavo"], muted);
        Assert.Equal(PlaybackState.Playing, outputs[^1].PlaybackState);
    }

    void AssertWindowsVoiceIsBack()
    {
        Assert.Empty(muted);
        Assert.Equal(0, capturesOpen);
        Assert.All(outputs, o => Assert.Equal(PlaybackState.Stopped, o.PlaybackState));
    }

    [Fact]
    public void Zittisce_Windows_solo_quando_la_voce_arriva_davvero()
    {
        microphone.Check();
        Assert.Equal(1, capturesOpen);
        Assert.Empty(muted);
        Assert.Empty(outputs);

        Second();
        Assert.Equal(["cavo"], muted);
        Assert.Equal(PlaybackState.Playing, Assert.Single(outputs).PlaybackState);
        Second();
        Assert.Single(outputs);
        Assert.Null(microphone.Problem);
        Assert.Equal(0, notices);
    }

    [Fact]
    public void Spenta_non_tocca_niente()
    {
        microphone.OutputId = null;
        muted.Add("cavo"); // zittita dall'utente nel mixer di Windows
        Second();
        Second();
        Assert.Equal(0, captures);
        Assert.Equal(["cavo"], muted);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Spegnendola_o_chiudendo_torna_la_voce_di_Windows(bool closing)
    {
        Start();
        if (closing) microphone.Dispose();
        else microphone.OutputId = null;
        Second();
        AssertWindowsVoiceIsBack();
        Assert.Null(microphone.Problem);
    }

    [Fact]
    public void Se_il_microfono_tace_torna_la_voce_di_Windows_e_riprova()
    {
        Start();
        microphone.Check(); // un secondo senza niente
        AssertWindowsVoiceIsBack();
        Assert.NotNull(microphone.Problem);
        Assert.Equal(1, notices);

        Start();
        Assert.Null(microphone.Problem);
        Assert.Equal(2, notices);
    }

    [Fact]
    public void Se_l_uscita_si_ferma_torna_la_voce_di_Windows()
    {
        Start();
        outputs[0].Finish(new IOException("cavo scollegato"));
        Second();
        AssertWindowsVoiceIsBack();
        Assert.NotNull(microphone.Problem);
    }

    [Fact]
    public void Se_il_microfono_non_si_apre_lo_dice_e_non_zittisce()
    {
        broken = new IOException("in uso");
        Second();
        AssertWindowsVoiceIsBack();
        Assert.Contains("in uso", microphone.Problem);
    }

    [Fact]
    public void Se_l_uscita_non_si_apre_lo_dice_e_non_zittisce()
    {
        microphone.Check();
        broken = new IOException("scollegata");
        Second();
        AssertWindowsVoiceIsBack();
        Assert.Contains("scollegata", microphone.Problem);
    }

    [Fact]
    public void Se_Windows_non_manda_il_microfono_lo_dice()
    {
        listened = null;
        Second();
        Assert.Equal(0, captures);
        Assert.Contains("Ascolta il dispositivo", microphone.Problem);
    }

    [Fact]
    public void Se_la_voce_di_Windows_ricompare_la_zittisce_di_nuovo()
    {
        Start();
        muted.Clear(); // Windows l'ha ricreata
        Second();
        Assert.Equal(["cavo"], muted);
    }

    /// Col microfono staccato la voce di Windows non c'è, ma quando torna sarebbe ancora zittita.
    [Fact]
    public void Se_per_ora_non_puo_ridare_la_voce_ci_riprova()
    {
        Start();
        (rawVoiceThere, listened) = (false, null);
        microphone.Check();
        microphone.OutputId = null;
        microphone.Check();
        Assert.Equal(["cavo"], muted);

        rawVoiceThere = true;
        microphone.Check();
        AssertWindowsVoiceIsBack();
    }

    /// La guardia lavora a programma finito: con il microfono staccato aspetta che torni.
    [Fact]
    public async Task A_programma_finito_la_voce_torna_quando_si_ricollega_il_microfono()
    {
        muted.Add("cavo");
        rawVoiceThere = false;
        var tries = 0;
        var givingBack = Microphone.GiveBack("cavo", (output, mute) => ++tries == 1 ? throw new IOException("uscita staccata") : Mute(output, mute));
        await Task.Delay(1500);
        Assert.False(givingBack.IsCompleted);

        rawVoiceThere = true;
        await givingBack.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Empty(muted);
    }

    /// Per esempio se il PC si è spento di colpo con la pulizia accesa.
    [Fact]
    public void Ridà_la_voce_rimasta_zittita_dalla_volta_prima()
    {
        muted.Add("cavo");
        broken = new IOException("in uso");
        microphone.Check();
        AssertWindowsVoiceIsBack();
    }

    [Fact]
    public void Ricalibrando_riparte_con_la_regolazione_nuova()
    {
        Start();
        microphone.Calibration = new(16, 0.9f);
        microphone.Check();
        Assert.Equal(2, captures);
        Second();
        Assert.Equal(["cavo"], muted);
        Assert.Equal(1, capturesOpen);
        Assert.Null(microphone.Problem);
    }

    [Fact]
    public void Accendendo_la_pulizia_mentre_parlo_riparte_col_motore()
    {
        Start();
        microphone.CleanSpeech = true;
        microphone.Check();
        Assert.Equal(2, captures);
        Second();
        Assert.Equal(["cavo"], muted);
        Assert.Equal(1, capturesOpen);
    }

    [Fact]
    public void Cambiando_uscita_ridà_la_voce_su_quella_di_prima()
    {
        Start();
        microphone.OutputId = "altro cavo";
        microphone.Check();
        Assert.Empty(muted);
        Second();
        Assert.Equal(["altro cavo"], muted);
        Assert.Equal(1, capturesOpen);
    }
}
