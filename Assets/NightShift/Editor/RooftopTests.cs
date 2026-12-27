// Rooftop movement and combat regressions.
using System;

// Runner-independent checks. One Step is one simulation frame at 60 Hz.
public static class RooftopTests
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
        return string.Join(",", b.x, b.z, b.jump, b.side, b.motion, b.hp, b.id, b.f, b.stun, b.air, b.ttl, b.buffer,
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

    static void BufferedActions()
    {
        for(int i=0;i<Duel.moves.Length;i++){
            var d=new Duel();
            d.a.Queue(i);Wait(d,1);
            d.PlayerInput(0,0,8);
            Wait(d,Duel.moves[i].Total-1);
            Check(d.a.id==i,"early cancel "+i);
            Wait(d,1);
            Check(d.a.id==3&&d.a.f==1,"first free tick "+i);
        }
        var w=new Duel();w.b.x=200;
        Input(w,0,0,1);Input(w,0,0,2);Wait(w,21);
        Check(w.a.id==1&&w.a.f==1,"whiff fallback");
        for(int i=0;i<8;i++){
            var d=new Duel();d.a.stun=32;
            int x=i==0||i==1?1:0;
            int y=i==2||i==3?1:i==4||i==5?-1:0;
            for(int t=0;t<32;t++){
                bool press=t==0||i==1&&t==2||t<Duel.Body.HoldTicks&&(i==3||i==4);
                d.Step(press?x:0,t==0&&(i==5||i==6),false,0,false,false,press?y:0);
                if(i==7&&t==1)d.PlayerInput(0,0,5);
            }
            Wait(d,1);
            Check(i==0?d.a.forward==3:i==1?d.a.motion=="DASH":i==2?d.a.side>0:
                i==3?d.a.jump>0:i==4?d.a.duck:i==5?d.a.guard&&d.a.duck:
                i==6?d.a.guard:d.a.id==11,"queued action "+i);
        }
    }

    static void OrderedInputs(){
        var d=new Duel();
        Input(d,0,0,8);
        Input(d,0,0,2);Input(d,0,0,4);Input(d,0,0,8);
        Wait(d,Duel.moves[3].Total-4);
        foreach(int id in new[]{1,2,3}){
            Wait(d,1);Check(d.a.id==id&&d.a.f==1,"FIFO "+id);
            Wait(d,Duel.moves[id].Total-1);
        }
        Wait(d,1);Check(d.a.id<0&&d.a.PendingCount==0,"queue drained");
        d=new Duel();d.a.stun=20;
        Input(d,0,0,1);Input(d,0,0,2);Input(d,0,0,1);
        Wait(d,18);Check(d.a.id==0,"queued jab");
        Wait(d,13);Check(d.a.id==12,"queued one two");
        Wait(d,12);Check(d.a.id==13,"queued hook");
        for(int loss=4;loss<=5;loss++){
            d=new Duel();d.a.stun=loss;d.b.Queue(0);
            Move(d,0,1);Wait(d,9);
            Check(d.a.hp==(loss==4?100:93),"step minus "+loss);
        }
        d=new Duel();Move(d,0,1);Wait(d,1);
        d.Step(0,true,false,0,false,false);Wait(d,40);
        Check(d.a.StepFrame==42&&!d.a.guard,"42 step");
        Wait(d,1);Check(d.a.guard,"queued guard");
        d=new Duel();Move(d,0,1);Wait(d,1);Input(d,0,0,2);Wait(d,7);
        Check(d.a.StepFrame==9&&d.a.id<0,"step lock");
        Wait(d,1);Check(d.a.id==1&&d.a.f==1,"step attack");
    }

    static void LimbInputs(){
        var keys=(UnityEngine.KeyCode[])typeof(Pier).GetField("keys",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).GetValue(null);
        Check(keys[0]==UnityEngine.KeyCode.U&&keys[1]==UnityEngine.KeyCode.J&&keys[2]==UnityEngine.KeyCode.I&&keys[3]==UnityEngine.KeyCode.K,"limb keys");
        foreach(int face in new[]{1,-1}){
            for(int i=0;i<4;i++){
                var d=Facing(face);Input(d,0,0,1<<i);
                Check(d.a.id==i,"neutral limb "+i);
            }
            var k=Facing(face);k.PlayerInput(0,1,2);Move(k,0,1);
            Check(k.a.id==35,"up right punch");
            k=Facing(face);k.a.stun=5;k.PlayerInput(0,-1,8);Move(k,0,-1);Wait(k,5);
            Check(k.a.id==2&&k.a.strikingFoot==-1,"queued right low");
        }
    }

    static void TimedLinks(){
        foreach(int face in new[]{1,-1}){
            for(int age=0;age<=10;age++){
                var d=Facing(face);d.a.timed=true;
                d.Ready();Wait(d,Duel.ReadyTicks-age);
                d.PlayerInput(0,0,1);Wait(d,age+1);
                Check(d.tick==1&&d.a.id==(age<=6?0:-1),"opening age "+age);
                d=Facing(face);d.a.timed=true;
                Input(d,0,0,8);
                Wait(d,Duel.moves[3].Total-1-age);
                d.PlayerInput(0,0,1);Wait(d,age+1);
                Check(d.a.id==(age<=8?0:-1)&&d.a.f==(age<=8?1:0),"recovery age "+age);
                d=Facing(face);d.a.timed=true;
                d.b.Queue(1);
                for(int i=0;i<13;i++)d.Step(0,true,false,0,false,false);
                Check(d.a.blocked&&d.a.stun>=age,"cross blocked");
                Wait(d,d.a.stun-age);
                d.PlayerInput(0,0,1);Wait(d,age+1);
                Check(d.a.id==(age<=8?0:-1),"blockstun age "+age);
            }
            var t=Facing(face);t.a.timed=true;t.a.stun=9;
            Input(t,0,0,8);Input(t,0,0,2);Wait(t,8);
            Check(t.a.id==1&&t.a.f==1&&t.a.Expired==1,"expired head clears");
            t=Facing(face);t.a.timed=true;t.a.stun=9;t.a.hp=25;
            Input(t,0,0,64);Wait(t,9);
            Check(t.a.id<0&&t.a.CanLast,"expired finisher");
            t=Facing(face);t.a.timed=true;t.a.stun=8;
            Input(t,0,0,2);Input(t,0,0,4);Wait(t,7);
            Check(t.a.id==1&&t.a.PendingCount==1,"ordered links");
            Wait(t,9);Check(t.a.PendingCount==0,"stale second link");
            t=Facing(face);t.a.timed=true;
            Input(t,0,0,1);Input(t,0,0,2);Wait(t,12);
            Check(t.a.id==12,"confirmed string retains cancel");
            t=Facing(face);t.a.timed=true;t.a.stun=18;
            Move(t,0,-1,19);Check(t.a.duck,"held crouch");
        }
    }

    static void Kit(){
        foreach(int face in new[]{1,-1}){
            foreach(var c in new[]{new[]{1,-1,1,26},new[]{-1,-1,8,27},new[]{1,0,8,28},
                new[]{0,0,3,29},new[]{-1,0,2,30},new[]{-1,0,4,33},new[]{-1,-1,4,34}}){
                var k=Facing(face);k.PlayerInput(c[0],c[1],c[2]);Move(k,c[0]*face,c[1]);
                Check(k.a.id==c[3],"command "+c[3]);
            }
            var wall=Facing(face);
            wall.a.x=127*face;wall.b.x=215*face;
            wall.a.Queue(15);wall.a.Queue(15);
            Wait(wall,Duel.moves[15].Total+14);
            Check(wall.b.downTicks==20&&wall.b.air==0&&wall.b.Left<wall.a.Left,"no wall relaunch");
            var land=Facing(face);Move(land,face,1);Wait(land,1);
            land.PlayerInput(0,0,8);Wait(land,18);
            Check(land.a.id==4,"WS kick from hop");
            var d=Facing(face);d.a.Queue(7);d.b.Queue(0);Wait(d,12);
            Check(d.a.hp==100&&d.b.hp==92,"body jab slips high");
            d=Facing(face);d.a.Queue(23);d.b.Queue(3);Wait(d,12);
            Check(d.b.air==38,"counter hook");
            d=Facing(face);d.a.Queue(30);d.b.Queue(0);Wait(d,10);
            Check(d.a.hp==93&&d.a.f==10&&d.a.Armor,"armor costs HP");
            Wait(d,10);Check(d.b.hp==82,"shoulder lands");
            d=Facing(face);d.a.Queue(30);d.b.Queue(2);Wait(d,17);
            Check(d.a.id<0&&d.a.hp==88,"low beats armor");
            d=Facing(face);d.b.Queue(29);Wait(d,12);Input(d,0,0,3);
            Check(d.result=="THROW BREAK","collar break");
            d=Facing(face);d.b.Queue(29);Wait(d,12);Input(d,0,0,1);
            Check(d.a.hp==70,"collar needs both");
            d=Facing(face);d.a.Queue(25);Wait(d,15);d.PlayerInput(-1,0,4);Move(d,-face,0);Wait(d,41);
            Check(d.result.Contains("SPIN")&&d.b.spun&&d.combo==2,"WS to spin");
            d.a.Queue(33);Wait(d,37);
            Check(!d.result.Contains("SPIN")&&d.combo==3,"single spin");
            d=Facing(face);Input(d,0,0,32);Input(d,0,0,64);
            Check(d.a.id<0,"finisher gates");
            d.a.hp=25;Input(d,0,0,64);Input(d,0,0,64);
            Check(d.a.id==32&&d.a.PendingCount==0,"one last call");
            d=Facing(face);d.a.Queue(28);Wait(d,20);Check(d.b.downTicks>0,"mid knockdown");
            d=Facing(face);d.a.Queue(27);Wait(d,23);Check(d.b.downTicks>0,"low knockdown");
            foreach(int id in new[]{5,6,9,20,22}){
                d=Facing(face);d.a.Queue(id);Wait(d,Duel.moves[id].start);
                Check(d.a.focus==600,"focus "+id);
                Input(d,0,0,32);Input(d,0,0,32);
                Check(d.a.focus==0&&d.a.PendingCount==1,"single focus");
                Wait(d,Duel.moves[id].Total-Duel.moves[id].start-1);
                Check(d.a.id==31,"queued overdrive");
            }
        }
    }

    static void Defense(){
        foreach(int face in new[]{1,-1}){
            foreach(int move in new[]{0,11,2,7,1}){
                var d=Facing(face);d.b.Queue(move);
                Move(d,-face,-1,Duel.moves[move].start);
                Check(d.a.hp==(move==1?87:100),"down back vs "+move);
                if(move==2||move==7)Check(d.a.blocked,"low guard "+move);
            }
            var p=Facing(face);p.b.Queue(2);Wait(p,16);Move(p,face,-1);
            Check(p.result=="LOW PARRY"&&p.b.air==32&&p.a.hp==100,"parry");
            Input(p,0,0,1);Wait(p,9);
            Check(p.b.hp==96,"parry scaling");
            p=Facing(face);p.b.Queue(2);Wait(p,12);Move(p,face,-1);Wait(p,4);
            Check(p.a.hp==88,"expired parry");
            p=Facing(face);Move(p,face,1);Wait(p,1);
            Check(p.a.jumpTotal==18&&p.a.jump>0,"short hop");
            Wait(p,17);Check(p.a.duck,"FC landing");
            Input(p,0,0,2);Check(p.a.id==25,"WS upper");
            p=Facing(face);p.a.x=-215*face;
            Move(p,-face,0);Wait(p,1);Move(p,-face,0);Move(p,-face,1);
            Check(p.a.wallLeap&&p.a.jump>0&&p.a.side!=0,"wall escape");
            p=Facing(face);p.b.Queue(2);Wait(p,9);
            p.PlayerInput(1,1,8);Move(p,face,1);Wait(p,14);
            Check(p.a.hp==100&&p.a.id==24&&p.b.air>0,"hopkick low crush");
            p=Facing(face);p.b.Queue(0);
            p.Step(0,false,false,0,false,false,1,0,true);
            for(int i=0;i<9;i++)p.Step(0,true,false,0,false,false);
            Check(p.a.air==30&&p.a.hp==93&&!p.a.guard,"air float");
            p=Facing(face);Move(p,-face,-1);Move(p,0,1);Wait(p,1);
            Check(p.a.StepFrame==1,"FC step cancel");
            p=Facing(face);Move(p,-face,-1);Move(p,face,0);Wait(p,1);Move(p,face,0);
            Check(p.a.motion=="DASH","FC dash cancel");
        }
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

    static Duel Facing(int face)
    {
        var d = new Duel();
        if (face < 0) d.Swap();
        Check(d.a.face == face && d.b.face == -face && d.Gap == 88, "spawn orientation");
        return d;
    }

    static void Move(Duel d, int horizontal, int vertical, int frames = 1)
    {
        for (int i = 0; i < frames; ++i)
            d.Step(horizontal, false, false, 0, false, false, vertical);
    }

    static void SideMovement(int face, int y)
    {
        var d = Facing(face);
        string side = y * face > 0 ? " L" : " R";
        Move(d, 0, y);
        Wait(d, 1);
        Check(d.a.motion == "STEP" + side && d.a.z * y > 0, "tap step" + side);
        Move(d, 0, y, 15);
        Check(d.a.motion == "SIDEWALK" + side && d.a.z * y > 30
            && !d.a.duck && d.a.jump == 0, "double tap and hold" + side);
        Check(Math.Abs(d.uz) > .2 && Math.Abs(d.Gap - 88) < 10, "orbit spacing");

        // Identical tap against a jab and a homing sweep.
        foreach (int move in new[] { 0, 6 })
        {
            d = Facing(face);
            d.b.Queue(move);
            Move(d, 0, y);
            Wait(d, Duel.moves[move].start + Duel.moves[move].active - 2);
            Check((d.a.hp == 100) == (move == 0), "tracking " + Duel.Track(move) + side);
        }

        d = Facing(face);
        d.b.Queue(0);
        Wait(d, 6);
        Move(d, 0, y);
        Wait(d, 1);
        Move(d, -face, 0);
        Check(d.a.guard && d.a.side == 0, "step cancel to guard");
        Wait(d, 1);
        Check(d.a.blocked && d.a.hp == 100 && d.contact == 10, "step guard blocks jab");
    }

    static void Movement(int face)
    {
        foreach(int y in new[]{1,-1})
        foreach(int ticks in new[]{1,6,10,12})
        foreach(int delay in new[]{0,20}){
            var test=Facing(face);
            test.a.stun=delay;
            Move(test,0,y,ticks);
            Wait(test,Math.Max(0,delay-ticks)+1);
            Check(test.a.StepFrame==1&&test.a.side*y>0&&!test.a.duck&&test.a.jump==0,"relaxed step "+ticks);
        }
        foreach(int y in new[]{1,-1})
        foreach(int delay in new[]{0,20}){
            var quick=Facing(face);
            quick.a.stun=delay;
            quick.Step(0,false,false,0,false,false,y,0,true);
            Wait(quick,delay);
            Check(quick.a.StepFrame==0&&(y>0?quick.a.jump>0:quick.a.duck),"instant hold");
            Wait(quick,1);
            Check(quick.a.StepFrame==0&&!quick.a.duck,"instant release");
        }
        SideMovement(face, 1);
        SideMovement(face, -1);
        var d = Facing(face);
        d.b.Queue(2);
        Move(d, 0, 1, Duel.Body.HoldTicks-1);
        Check(d.a.jump == 0, "tap threshold");
        Move(d, 0, 1);
        Check(d.a.jump > 0 && d.a.motion == "JUMP", "hold up to jump");
        Wait(d, 12);
        Check(d.a.hp == 100 && d.a.jump > 0, "airborne low evasion");
        Wait(d, 20);
        Check(d.a.jump == 0, "landing");

        d = Facing(face);
        Move(d, 0, -1, Duel.Body.HoldTicks-10);
        d.b.Queue(0);
        Move(d, 0, -1, 9);
        Check(!d.a.duck, "short down input");
        Move(d, 0, -1);
        Check(d.a.duck && d.a.hp == 100, "crouch under jab");
        Wait(d, 1);
        Check(!d.a.duck && d.a.side == 0, "release crouch without step");

        foreach (int sign in new[] { 1, -1 })
        {
            d = Facing(face);
            d.a.x = -145 * face;
            int x = sign * face;
            Move(d, x, 0);
            Wait(d, 1);
            int before = d.Gap;
            Move(d, x, 0);
            Check(d.a.motion == (sign > 0 ? "DASH" : "BACKDASH")
                && (before - d.Gap) * sign > 3, "double tap horizontal");
            if (sign < 0) continue;
            Move(d, x, 0, 8);
            Check(d.a.motion == "RUN" && d.a.forward * face == 7, "hold dash to run");
            Wait(d, 1);
            Check(d.a.forward == 0, "release sustained run");
        }
    }

    public static void Run()
    {
        Movement(1);
        Movement(-1);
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
        BufferedActions();
        OrderedInputs();
        Defense();
        Kit();
        TimedLinks();
        LimbInputs();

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



