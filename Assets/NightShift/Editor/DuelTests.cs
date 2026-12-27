using System;

// Runner-independent checks. One Step is one simulation frame at 60 Hz.
public static class DuelTests
{
    static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception("Duel regression: " + what);
    }

    static void Wait(Duel d, int frames)
    {
        for (int i = 0; i < frames; ++i)
            d.Step(0, false, false, 0, false, false);
    }

    static void Timing(int id, bool guard)
    {
        var d = new Duel();
        var m = Duel.moves[id];
        bool defended = guard && m.height != "Throw";
        string label = m.name + (guard ? " blocked" : " connected");
        d.a.Queue(id);
        for (int f = 1; f <= m.Total; ++f)
        {
            d.Step(0, false, false, 0, guard, guard && m.height == "Low");
            string phase = f < m.start ? "START" : f < m.start + m.active ? "ACTIVE" : "RECOVER";
            Check(d.tick == f && d.a.f == f && d.a.Phase == phase, label + " frame " + f);
            Check(d.b.hp == (defended || f < m.start ? 100 : 100 - m.damage), label + " damage");
            Check(d.last == (f < m.start ? -1 : id), label + " contact window");
            if (f != m.start) continue;
            int advantage = defended ? m.block : m.hit;
            Check(d.adv == advantage && d.b.Left - d.a.Left == advantage, label + " advantage");
            Check(d.contact == m.start && d.b.blocked == defended, label + " contact");
        }
        Wait(d, 1);
        Check(d.a.id == -1 && d.a.Phase == "READY", label + " recovery");
    }

    // Isolate the punishment window by beginning on the last frame of blockstun.
    static void Punish(int deficit, int response, bool guaranteed)
    {
        var d = new Duel();
        d.a.id = 3;
        d.a.f = d.a.M.Total - deficit;
        d.a.spent = true;
        d.b.Queue(response);
        for (int f = 0; f < Duel.moves[response].start; ++f)
            d.Step(0, true, false, 0, false, false);
        Check((d.a.hp < 100) == guaranteed && d.a.blocked != guaranteed,
            "punish at -" + deficit + " with " + Duel.moves[response].name);
    }

    static void Buffer(int remaining, bool accepted)
    {
        var d = new Duel();
        d.a.stun = remaining;
        d.a.Queue(0);
        Wait(d, remaining + 1);
        Check(d.a.id == (accepted ? 0 : -1), "buffer at " + remaining);
    }

    static string Snapshot(Duel.Body b)
    {
        return string.Join(",", b.x, b.hp, b.id, b.f, b.stun, b.air, b.ttl, b.buffer,
            b.walk, b.guard, b.duck, b.duckMemory, b.blocked, b.spent);
    }

    static string Replay()
    {
        var d = new Duel();
        var trace = new System.Text.StringBuilder();
        for (int f = 0; f < 360; f++)
        {
            if (f % 37 == 0) d.a.Queue((f / 37) % Duel.moves.Length);
            if (f % 42 == 15) d.b.Queue((f / 42) % Duel.moves.Length);
            d.Step(f % 40 < 8 ? -1 : 1, f % 19 < 5, f % 17 < 4,
                f % 60 < 15 ? 1 : -1, f % 29 < 10, f % 47 < 5);
            trace.AppendLine(string.Join("/", d.tick, d.adv, d.last, d.contact, d.result,
                Snapshot(d.a), Snapshot(d.b)));
        }
        return trace.ToString();
    }

    static void Input(Duel d, int x, int y, int buttons)
    {
        d.PlayerInput(x, y, buttons);
        d.Step(x, false, y < 0, 0, false, false);
    }

    static void Commands()
    {
        Check(Duel.moves.Length == Duel.notation.Length, "move labels");
        var d = new Duel();
        Input(d, 0, -1, 0);
        Input(d, 1, -1, 0);
        Input(d, 1, 0, 2);
        Check(d.a.id == 9, "quarter circle");
        d = new Duel();
        for (int i = 0; i < 30; ++i) Input(d, -1, 0, 0);
        Input(d, 1, 0, 8);
        Check(d.a.id == 10, "charge");
        d = new Duel();
        Input(d, 1, 0, 0);
        Input(d, 0, 0, 0);
        Input(d, 1, 0, 2);
        Check(d.a.id == 20, "dash");
        d = new Duel();
        Input(d, 1, -1, 2);
        Wait(d, 13);
        Check(d.a.id == 15 && d.b.air > 0, "launcher");
        d = new Duel();
        Input(d, 0, 0, 1);
        Input(d, 0, 0, 1);
        Wait(d, 12);
        Check(d.a.id == 18, "jab follow-up");
        Input(d, 0, 0, 2);
        Wait(d, 23);
        Check(d.a.id == 19 && d.combo == 3 && d.comboDamage == 100-d.b.hp, "1,1,2");
        d = new Duel();
        d.b.Queue(11);
        Wait(d, 11);
        Input(d, 0, 0, 1);
        Check(d.result == "THROW BREAK" && d.a.hp == 100, "throw break");
        d = new Duel();
        Input(d, 0, 0, 10);
        for (int i = 0; i < 12; ++i) d.Step(0, false, false, 0, true, true);
        Check(d.b.hp == 100, "duck throw");
    }

    public static void Run()
    {
        Commands();
        Check(Duel.moves[0].start == 10 && Duel.moves[0].active == 1, "10f jab");
        for (int i = 0; i < Duel.moves.Length; ++i)
        {
            Timing(i, false);
            Timing(i, true);
        }
        Punish(9, 0, false);
        Punish(10, 0, true);
        Punish(14, 3, false);
        Punish(15, 3, true);
        Buffer(5, true);
        Buffer(6, true);
        Buffer(60, true);

        var d = new Duel();
        d.a.Queue(2);
        for (int i = 0; i < 17; ++i) d.Step(0, false, false, 0, true, true);
        Check(d.b.blocked && d.adv == -12, "low guard");
        Wait(d, d.b.stun);
        d.b.Queue(2);
        Wait(d, 1);
        Check(d.b.id == 4, "WS kick on release");
        Wait(d, 10);
        Check(d.a.hp == 100 - Duel.moves[4].damage && d.result.Contains("PUNISH"), "WS punish");

        d = new Duel();
        d.a.Queue(0);
        d.b.Queue(0);
        Wait(d, 10);
        Check(d.a.hp == 93 && d.b.hp == 93 && d.adv == 0 && d.result == "TRADE", "jab trade");

        d = new Duel();
        d.a.Queue(1);
        d.b.x = d.a.x + Duel.moves[1].reach + 1;
        Wait(d, 13);
        Check(d.last == -1, "out of range");
        d.Step(0, false, false, -1, false, false);
        Check(d.contact == 14 && d.adv == Duel.moves[1].hit + 1, "late active hit");
        Check(Replay() == Replay(), "replay divergence");
    }
}
