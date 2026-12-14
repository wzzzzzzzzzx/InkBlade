using System;
using System.Collections.Generic;
using System.Numerics;
using InkBlade.Combat;

// Compiled outside Assets against the actual Combat sources, without UnityEngine.
static class Regression
{
    static int checks;

    static void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
        checks++;
    }

    static void Movement()
    {
        var ground = new ArenaMovement(Vector2.Zero, -Vector2.One, Vector2.One, 1);
        ground.Step(Vector2.One, 1);
        Check(Math.Abs(ground.Position.Length() - 1) < .0001f, "diagonal normalization");
        ground.Step(Vector2.One, 2);
        Check(ground.Position == Vector2.One, "upper limits");
        ground.Step(-Vector2.One, 4);
        Check(ground.Position == -Vector2.One && ground.FacesLeft, "lower limits and facing");
        var jump = new ArenaJump(2);
        Check(jump.TryStart() && !jump.TryStart(), "no double jump");
        for (int i = 1; i <= 36; i++)
        {
            Check(jump.Tick() == (i == 36), $"landing tick {i}");
            if (i == 20) Check(jump.Height == 2, "apex");
        }
        Check(jump.Height == 0 && !jump.Tick(), "land once");
        var dodge = new ArenaDodge(11, 7, 1.2f);
        var delta = dodge.Tick(Vector2.Zero, false);
        for (int i = 1; i <= 11; i++)
        {
            if (i > 1) delta += dodge.Tick(null, false);
            Check(dodge.IsInvulnerable == (i <= 7), $"invulnerability tick {i}");
        }
        Check(Math.Abs(delta.X + 1.2f) < .0001f, "backstep");
        for (int i = 0; i < 30; i++) dodge.Tick(null, false);
        Check(dodge.Stamina == 75, "recovery delay");
        for (int i = 0; i < 60; i++) dodge.Tick(null, false);
        Check(dodge.Stamina == 90, "stamina recovery");
    }

    static void Contact()
    {
        var source = new TrainingTarget(100);
        var target = new TrainingTarget(100);
        var strike = new CombatStrike(20);
        var action = source.Actions;
        action.TryStart(FighterAction.GroundNormal, new ActionTiming(1, 2, 1));
        var segment = new ArenaAttackSegment(action, FighterAction.GroundNormal, 2, 3, 1, .35f, strike);
        CombatContact Hit(float x, float y)
        {
            var feet = new Vector2(x, y);
            return segment.Resolve(source, Vector2.Zero, false, 0, target, feet,
                CombatBox.Hurtbox(feet, 0, 0, 0, 1), true);
        }
        Check(Hit(1, 0).Kind == ContactKind.None, "startup");
        action.Advance();
        Check(Hit(-1, 0).Kind == ContactKind.None && Hit(1, .36f).Kind == ContactKind.None, "facing/depth");
        target.IsInvulnerable = true;
        Check(Hit(1, 0).Kind == ContactKind.Evaded && target.Energy == 0, "evade");
        target.IsInvulnerable = false;
        Check(Hit(1, .35f).Damage == 20, "inclusive edge");
        action.Advance();
        Check(!Hit(1, 0).ConsumesStrike && source.Energy == 8 && target.Energy == 5, "one hit per segment");
        for (int i = 0; i < 60; i++) source.AdvanceEnergy();
        Check(source.Energy == 10, "passive energy");
        for (int i = 0; i < 3000; i++) source.AdvanceEnergy();
        var timing = new ActionTiming(1, 1, 1);
        Check(!source.TryStartUltimate(timing) && source.Energy == 100, "blocked ultimate");
        action.Advance();
        action.Advance();
        Check(source.TryStartUltimate(timing) && source.Energy == 0, "ultimate cost");
        target.ResetForNextRound();
        target.Actions.TryBeginCharge();
        target.SyncChargeArmor(1);
        Check(target.Receive(strike, source, false).Kind == ContactKind.Armored, "armor");
        target.SyncChargeArmor(1);
        Check(target.ArmorLayers == 0, "no repeated grant");
        target.Actions.TryStart(FighterAction.ChargeRelease, timing);
        target.SyncChargeArmor(1);
        target.Receive(strike, source, false);
        Check(target.Actions.State == FighterAction.Hitstun, "release retains spent armor");
        target.Receive(new CombatStrike(100), source, false);
        Check(target.Health == 0 && !target.CanReceiveHit, "knockdown");
        target.ResetForNextRound();
        Check(target.Health == 100 && target.Energy == 0 && target.CanReceiveHit, "reset");
    }

    static void SwordQi()
    {
        var feet = new Vector2(2, -2);
        foreach (bool left in new[] { false, true })
        {
            var flight = new LongswordSwordQi();
            flight.Launch(3, feet, left, new CombatStrike(517.5f, StrikeKind.Charged));
            float direction = left ? -1 : 1;
            var expected = feet + new Vector2(1.334715f * direction, 1.3595855f);
            Check(Vector2.Distance(flight.Tip, expected) < .00001f, "world-space launch");
            var target = new TrainingTarget(1000);
            var at = feet + new Vector2(3 * direction, 0);
            var box = CombatBox.Hurtbox(at, 0, .2f, .1f, 1.7f);
            for (int tick = 0; tick < 28; tick++)
            {
                flight.Resolve(null, target, box, .25f, true);
                flight.Advance();
            }
            Check(!flight.IsFlying && flight.HasHit && target.Health == 482.5f, "swept projectile hits once");
        }
    }

    static void Tap(WeaponInput input)
    {
        input.Handle(CombatButton.AttackPressed);
        input.Handle(CombatButton.AttackReleased);
    }

    static void Advance(WeaponInput input, int ticks)
    {
        for (int i = 0; i < ticks; i++) input.Advance();
    }

    static void Weapon(WeaponInputProfile profile)
    {
        var actions = new FighterActions();
        var input = new WeaponInput(actions, profile);
        Tap(input);
        for (int stage = 1; stage <= profile.NormalCount; stage++)
        {
            Check(input.Stage == stage && actions.State == FighterAction.GroundNormal && actions.Frame == 1,
                $"{profile.Kind} buffered stage {stage}");
            Tap(input);
            Tap(input);
            Advance(input, profile.NormalTiming(stage).Total);
        }
        Check(actions.State == FighterAction.Idle, "no buffered finisher");
        for (int extra = 0; extra <= 1; extra++)
        {
            var manual = new WeaponInput(new FighterActions(), profile);
            Tap(manual);
            Advance(manual, profile.NormalTiming(1).Total + profile.ComboWindow - 1 + extra);
            Tap(manual);
            Check(manual.Stage == (extra == 0 ? 2 : 1), $"{profile.Kind} window +{extra}");
        }
        for (int tier = 1; tier <= 3; tier++)
        for (int offset = -1; offset <= 0; offset++)
        {
            var state = new FighterActions();
            var charged = new WeaponInput(state, profile);
            charged.Handle(CombatButton.AttackPressed);
            Advance(charged, profile.ChargeThreshold(tier) + offset);
            charged.Handle(CombatButton.AttackReleased);
            int level = tier + offset;
            Check(charged.ReleasedChargeLevel == level &&
                state.State == (level == 0 ? FighterAction.GroundNormal : FighterAction.ChargeRelease),
                $"{profile.Kind} tier {tier} offset {offset}");
        }
        foreach (var frame in new[] { profile.Parry.Startup, profile.Parry.Startup + 1,
            profile.Parry.LastActiveFrame, profile.Parry.LastActiveFrame + 1 })
        {
            var defender = new TrainingTarget(100, counterTiming: profile.Counter);
            defender.Actions.TryStart(FighterAction.Parry, profile.Parry);
            for (int i = 1; i < frame; i++) defender.Actions.Advance();
            var contact = defender.Receive(new CombatStrike(10, StrikeKind.Charged), null, false);
            bool active = frame > profile.Parry.Startup && frame <= profile.Parry.LastActiveFrame;
            Check(contact.Kind == (active ? ContactKind.Parried : ContactKind.Hit) &&
                defender.Health == (active ? 100 : 90), $"{profile.Kind} parry frame {frame}");
        }
        Console.WriteLine($"PASS P3-01 {profile.Kind}: {profile.NormalCount} stages, window {profile.ComboWindow}, tiers, parry");
    }

    static void Main(string[] args)
    {
        Movement();
        Contact();
        SwordQi();
        Console.WriteLine("PASS P1/P2 movement, jump, dodge, hit, armor, energy, reset");
        // Tools/check.py sends normal timings followed by air, parry, counter and release.
        var values = new Queue<int>(Array.ConvertAll(args, int.Parse));
        ActionTiming Timing() => new ActionTiming(values.Dequeue(), values.Dequeue(), values.Dequeue());
        foreach (WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
        {
            Check(values.Dequeue() == (int)kind, "weapon order");
            int window = values.Dequeue();
            var tiers = new[] { values.Dequeue(), values.Dequeue(), values.Dequeue() };
            var normals = new ActionTiming[values.Dequeue()];
            for (int i = 0; i < normals.Length; i++) normals[i] = Timing();
            var air = Timing();
            var parry = Timing();
            var counter = Timing();
            var release = Timing();
            Weapon(new WeaponInputProfile(kind, window, normals, tiers, air, release, parry, counter));
        }
        Check(values.Count == 0, "unexpected timing data");
        Console.WriteLine($"PASS Combat: {checks} assertions");
    }
}
