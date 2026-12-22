using System.Media;
using BackpackGame.Model;

namespace BackpackGame.View;

internal class GameSounds : IDisposable
{
    private readonly Dictionary<string, SoundPlayer> sounds = [];
    private readonly System.Windows.Media.MediaPlayer music = new() { Volume = 0.26 };

    private readonly System.Windows.Media.MediaPlayer voice = new() { Volume = 0.46 };
    private float voiceDelay;
    private int variant = 1;
    private bool wasPaused;
    private readonly HashSet<string> soundUnavailable = [];
    private Phase lastPhase = Phase.Menu;
    private float cooldown;
    private bool alternate;
    public bool Enabled { get; private set; } = true;

    public GameSounds()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", "dungeon.mp3");
        if (!File.Exists(path)) return;
        music.MediaEnded += (_, _) =>
        {
            music.Position = TimeSpan.Zero;
            music.Play();
        };
        music.Open(new Uri(path));
        music.Play();
    }

    public void Toggle()
    {
        Enabled = !Enabled;
        music.IsMuted = !Enabled;
        if (Enabled) Play("purchase");
        else
        {
            voice.Stop();
            sounds.Values.FirstOrDefault()?.Stop();
        }
    }

    public void Update(GameModel game, CombatEvent[] events, float dt)
    {
        if (game.Paused && !wasPaused) voice.Stop();
        wasPaused = game.Paused;
        if (game.Paused) return;

        var phase = game.Phase;
        bool changed = phase != lastPhase;
        lastPhase = phase;
        cooldown -= dt;
        if (!Enabled)
        {
            voiceDelay = 1;
            return;
        }
        bool death = events.Any(e => e.Kind == Effect.Death);
        if (changed || death) voice.Stop();
        if (phase == Phase.Battle && !game.Enemy.Dead && !game.Hero.Dead)
            UpdateVoice(game, changed, dt);

        if (changed && phase is Phase.Reward or Phase.Victory) Play("win");
        else if (changed && phase == Phase.Defeat) Play("loss");
        else if (death) Play("fall");
        else if (events.Any(e => e.Kind == Effect.Buy)) Play("purchase");
        else if (phase == Phase.Prep && events.Any(e => e.Kind == Effect.Craft)) Play("craft");
        else if (!changed && cooldown <= 0 && events.Length > 0) PlayCombat(events);
    }

    private void UpdateVoice(GameModel game, bool starting, float dt)
    {
        if (starting)
        {
            PlayVoice(game.Wave == EnemyFactory.LastWave ? "start_boss" : "start");
            variant = Random.Shared.Next(1, 3);
            voiceDelay = 1.05f + Random.Shared.NextSingle() * 0.35f;
            return;
        }

        voiceDelay -= dt;
        if (voiceDelay > 0) return;
        PlayVoice($"{game.Enemy.Id}_{variant}");
        variant = variant == 1 ? 2 : 1;
        voiceDelay = 2.6f + Random.Shared.NextSingle() * 1.8f;
    }

    private void PlayVoice(string name)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", name + ".wav");
        if (!File.Exists(path)) return;
        voice.Open(new Uri(path));
        voice.Play();
    }

    private void PlayCombat(CombatEvent[] events)
    {
        if (events.Any(e => e.Kind == Effect.Lightning)) Play("spark");
        else if (events.Any(e => e.Kind == Effect.Damage))
        {
            alternate = !alternate;
            Play(alternate ? "hit" : "strike");
        }
        else if (events.Any(e => e.Kind == Effect.Armor)) Play("guard");
        else if (events.Any(e => e.Kind == Effect.Heal)) Play("heal");
        else Play("poison");
    }

    private void Play(string name)
    {
        if (soundUnavailable.Contains(name)) return;
        try
        {
            if (!sounds.TryGetValue(name, out var sound))
            {
                string path = Path.Combine(AppContext.BaseDirectory, "Assets", name + ".wav");
                if (!File.Exists(path)) return;
                sound = new SoundPlayer(path);
                sounds.Add(name, sound);
                sound.Load();
            }
            sound.Play();
            cooldown = 0.1f;
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or TimeoutException)
        {
            soundUnavailable.Add(name);
        }
    }

    public void Dispose()
    {
        voice.Close();
        music.Close();
        foreach (var sound in sounds.Values) sound.Dispose();
    }
}
