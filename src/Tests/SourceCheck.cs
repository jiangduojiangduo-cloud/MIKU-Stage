using System;

// Offline entry point. No window, audio capture, player, or binary assets required.
static class SourceCheck {
    static void Require(bool ok, string reason) {
        if (!ok) throw new Exception(reason);
    }

    public static int Main() {
        var input = new Song();
        int tick = 0;
        Action<string, bool, float> sample = delegate(string title, bool active, float level) {
            input.Combine(0, "", "", "", -1, -1, -1, title, active, level, tick);
            tick += 105;
        };
        const string outfit = "Miku - Anamanaguchi/初音ミク";
        const string duet = "T氏の話を信じるな - ピノキオピー/初音ミク/重音テト";
        sample(outfit, false, 0);
        sample(outfit, true, 0);
        Require(!input.Title, "A stale title must remain idle");
        sample(outfit, true, .1f);
        Require(!input.Title, "One spike must not trigger an outfit");
        sample(outfit, true, .2f);
        Require(input.Title && input.TitleSong == 2, "Miku outfit");
        sample(duet, true, .3f);
        sample(duet, true, .4f);
        Require(input.Title && input.TitleSong == 4, "Duet detection");
        sample(duet, false, 0);
        Require(input.PausedStage == 4 && !input.Title, "Suspended duet");
        sample("Another Song - 初音ミク", true, .2f);
        sample("Another Song - 初音ミク", true, .2f);
        Require(input.Blocked && !input.Title, "Artist alone must not trigger a show");
        Console.WriteLine("PASS  CloudMusic state transitions");

        for (int ms = 0; ms < 176866; ms++) {
            bool heart = (ms >= 99490 && ms < 113860) || (ms >= 146470 && ms < 159270)
                         || (ms >= 168320 && ms < 169200);
            Require(MonitoringStage.HeartSection(ms / 1000.0) == heart, "Monitoring scene boundary");
        }
        Console.WriteLine("PASS  Monitoring scene boundaries");
        int previous = -1;
        for (int i = 0; i < Shrine.CueCount; i++) {
            int time = Shrine.CueTime(i);
            Require(time > previous && time < Shrine.Duration && Shrine.ShotAt(time) == i, "Duet cue " + i);
            previous = time;
        }
        Require(previous >= 0, "Empty duet schedule");
        Console.WriteLine("PASS  Duet timeline: {0} cues / {1} chapters", Shrine.CueCount, Shrine.Sections.Length);
        return 0;
    }
}
